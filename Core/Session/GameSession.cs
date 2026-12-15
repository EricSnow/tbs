using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Pathfinding;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Core.Session
{
	/// <summary>
	/// The state and rules of one game: the map, the players and their units, whose
	/// turn it is, the selected unit and what it can do, and when the game ends.
	/// The gameplay screen handles input, the camera and drawing, and calls into this.
	/// </summary>
	public class GameSession
	{
		// Context menu entries (internal IDs; the text shown comes from Strings.Action_*).
		/// <summary>Menu entry: move the selected unit here.</summary>
		public const string ActionMove = "Move";
		/// <summary>Menu entry: attack.</summary>
		public const string ActionAttack = "Attack";
		/// <summary>Menu entry: capture the building.</summary>
		public const string ActionCapture = "Capture";
		/// <summary>Menu entry: end the unit's turn where it is, defending (#51).</summary>
		public const string ActionDefend = "Defend";
		/// <summary>Menu entry: move the selected unit here and defend (#51).</summary>
		public const string ActionMoveDefend = "Move and defend";
		/// <summary>Menu entry: merge with the unit of the same type here.</summary>
		public const string ActionMerge = "Merge";
		/// <summary>Menu entry: close the menu.</summary>
		public const string ActionCancel = "Cancel";
		/// <summary>Menu entry: end the turn.</summary>
		public const string ActionEndTurn = "End turn";
		/// <summary>Menu entry: board the friendly carrier here.</summary>
		public const string ActionBoard = "Board";
		/// <summary>Menu entry: drop the units aboard around this tile.</summary>
		public const string ActionDrop = "Drop";

		// What a context menu was opened for.
		internal const string ContextMove = "Move";
		internal const string ContextCapture = "Capture";
		internal const string ContextDirectAttack = "Direct";
		internal const string ContextDistanceAttack = "Distance";
		internal const string ContextWait = "Wait";
		internal const string ContextMerge = "Merge";
		internal const string ContextBoard = "Board";
		/// <summary>The menu was opened on a production building, to buy a unit.</summary>
		public const string ContextBuild = "Build";
		internal const string ContextEndTurn = "End turn";

		private Vector2? _movePathTarget;

		/// <summary>Starts a game on a loaded map, with player 1 to play.</summary>
		public GameSession(Map map)
			: this(map.Players, map.Terrains, map.Buildings, map.Units, map.Catalog)
		{
		}

		/// <summary>
		/// Starts a game on day 1 with player 1 to play (who receives their income),
		/// with the unit types of <paramref name="catalog"/>: what buildings make, and what it costs.
		/// </summary>
		public GameSession(Player[] players, Terrain[,] terrains, Building[,] buildings, List<Unit> units, UnitCatalog catalog)
		{
			Players = players;
			Terrains = terrains;
			Buildings = buildings;
			Units = units;
			Catalog = catalog;
			Height = terrains.GetLength(0);
			Width = terrains.GetLength(1);

			AvailableMoves = new bool[Height, Width];
			AvailableAttacks = new int[Height, Width];
			Turn = 1;
			CurrentPlayerNumber = 1;
			CurrentPlayer.NextTurn();
		}

		/// <summary>Map width in tiles.</summary>
		public int Width { get; }
		/// <summary>Map height in tiles.</summary>
		public int Height { get; }
		/// <summary>The players, in turn order.</summary>
		public Player[] Players { get; }
		/// <summary>Terrain of each tile, indexed [y, x].</summary>
		public Terrain[,] Terrains { get; }
		/// <summary>Building on each tile, or null, indexed [y, x].</summary>
		public Building[,] Buildings { get; }
		/// <summary>Every unit still in the game.</summary>
		public List<Unit> Units { get; }
		/// <summary>The unit types the game is played with.</summary>
		internal UnitCatalog Catalog { get; }

		/// <summary>The day, starting at 1; it goes up when player 1's turn comes round again.</summary>
		public int Turn { get; private set; }

		/// <summary>Number (1-based) of the player whose turn it is.</summary>
		public int CurrentPlayerNumber { get; private set; }

		internal Player CurrentPlayer => Players[CurrentPlayerNumber - 1];

		internal bool IsGameOver { get; private set; }

		/// <summary>Who won, on which day and why; set once <see cref="IsGameOver"/> is true.</summary>
		public string GameOverMessage { get; private set; }

		/// <summary>The unit the current player selected, or null.</summary>
		public Unit SelectedUnit { get; private set; }

		/// <summary>Tiles the selected unit can move to ([y, x]).</summary>
		public bool[,] AvailableMoves { get; private set; }

		/// <summary>
		/// Tiles the selected unit can attack ([y, x]): 0 = out of range, 1 = in range,
		/// 2 = in range and holding an enemy.
		/// </summary>
		public int[,] AvailableAttacks { get; private set; }

		/// <summary>The path previewed from the selected unit to the cursor, or null.</summary>
		public List<Node> MovePath { get; private set; }

		/// <summary>Whether a tile position is on the map.</summary>
		internal bool IsOnMap(Vector2 tile)
		{
			return tile.X >= 0 && tile.Y >= 0 && tile.X < Width && tile.Y < Height;
		}

		/// <summary>The unit on a tile, or null.</summary>
		public Unit UnitAt(Vector2 tile)
		{
			return Units.FirstOrDefault(t =>
				Math.Abs(t.Position.X - tile.X) < 0.1
				&& Math.Abs(t.Position.Y - tile.Y) < 0.1);
		}

		internal Building BuildingAt(Vector2 tile)
		{
			return Buildings[(int)tile.Y, (int)tile.X];
		}

		/// <summary>
		/// Whether clicking a unit selects it: it belongs to the current player, hasn't
		/// moved this turn, and no other unit is selected and waiting for orders.
		/// </summary>
		public bool CanSelect(Unit unit)
		{
			return (SelectedUnit == null || SelectedUnit.Moved)
				&& unit != null && !unit.Moved && unit.Player.Number == CurrentPlayerNumber;
		}

		/// <summary>
		/// Selects a unit and works out where it can move and what it can attack.
		/// </summary>
		public void Select(Unit unit)
		{
			SelectedUnit = unit;
			AvailableAttacks = ComputeAttacks(unit);
			AvailableMoves = ComputeMoves(unit);
		}

		/// <summary>Deselects the selected unit and clears its path.</summary>
		public void ClearSelection()
		{
			SelectedUnit = null;
			MovePath = null;
		}

		/// <summary>
		/// Tiles a unit can move to this turn ([y, x]), including the tile it is on.
		/// </summary>
		public bool[,] ComputeMoves(Unit unit)
		{
			var moves = new bool[Height, Width];
			moves[(int)unit.Position.Y, (int)unit.Position.X] = true;
			var pf = new AStar(Terrains, Units, unit);
			for (var y = (int)Math.Max(unit.Position.Y - unit.MovingDistance, 0); y <= (int)Math.Min(unit.Position.Y + unit.MovingDistance, Height - 1); ++y)
				for (var x = (int)Math.Max(unit.Position.X - unit.MovingDistance, 0); x <= (int)Math.Min(unit.Position.X + unit.MovingDistance, Width - 1); ++x)
				{
					var nodes = pf.FindPath(new Point((int)unit.Position.X, (int)unit.Position.Y), new Point(x, y));
					if (nodes != null && nodes.Any() && nodes.Last().DistanceTraveled <= unit.MovingDistance && !nodes.Last().Occupied)
						moves[y, x] = true;
				}
			return moves;
		}

		/// <summary>
		/// Tiles a unit can attack this turn ([y, x]), moving first if it can move and
		/// attack: 0 = out of range, 1 = in range, 2 = in range and holding an enemy.
		/// </summary>
		/// <param name="unit">The unit.</param>
		/// <param name="real">
		/// True for the unit's actual options (tiles occupied by friendly units that
		/// have already moved can't be moved to); false for the hover and right-click previews.
		/// </param>
		public int[,] ComputeAttacks(Unit unit, bool real = true)
		{
			var attacks = new int[Height, Width];
			var pf = new AStar(Terrains, Units, unit);
			for (var y = (int)Math.Max(unit.Position.Y - unit.MovingDistance, 0); y <= (int)Math.Min(unit.Position.Y + unit.MovingDistance, Height - 1); ++y)
				for (var x = (int)Math.Max(unit.Position.X - unit.MovingDistance, 0); x <= (int)Math.Min(unit.Position.X + unit.MovingDistance, Width - 1); ++x)
				{
					var nodes = pf.FindPath(new Point((int)unit.Position.X, (int)unit.Position.Y), new Point(x, y));
					if ((nodes == null || !nodes.Any()
						 || !(nodes.Last().DistanceTraveled <= unit.MovingDistance)
						 || !unit.CanMoveAndAttack()) && (y != (int)unit.Position.Y || x != (int)unit.Position.X))
						continue;
					if (nodes != null && nodes.Any() && (nodes.Last().Occupied || nodes.Last().Friendly && nodes.Last().Unit == 2 && real))
						continue;
					var ymin = Math.Max(y - unit.RangeMax, 0);
					var ymax = Math.Min(y + unit.RangeMax, Height - 1);
					var xmin = Math.Max(x - unit.RangeMax, 0);
					var xmax = Math.Min(x + unit.RangeMax, Width - 1);
					for (var iy = ymin; iy <= ymax; ++iy)
						for (var ix = xmin; ix <= xmax; ++ix)
						{
							var diff = Math.Abs(y - iy) + Math.Abs(x - ix);
							if (diff >= unit.RangeMin && diff <= unit.RangeMax)
								attacks[iy, ix] = Units.Any(t =>
									t.Player != unit.Player
									&& Math.Abs(t.Position.X - ix) < 0.1
									&& Math.Abs(t.Position.Y - iy) < 0.1)
									? 2
									: 1;
						}
				}
			return attacks;
		}

		/// <summary>Whether the selected unit has an enemy in range.</summary>
		internal bool HasTargetInRange()
		{
			for (var y = 0; y < Height; ++y)
				for (var x = 0; x < Width; ++x)
					if (AvailableAttacks[y, x] == 2)
						return true;
			return false;
		}

		/// <summary>
		/// The menu to show when the current player clicks a tile while a unit is
		/// selected and hasn't moved, or null if that tile offers nothing.
		/// </summary>
		public ContextMenuRequest MenuForSelectedUnit(Vector2 tile)
		{
			var unit = SelectedUnit;
			if (unit == null || unit.Moved)
				return null;
			var x = (int)tile.X;
			var y = (int)tile.Y;
			if (!AvailableMoves[y, x] && AvailableAttacks[y, x] != 2)
				return null;

			var unitUnder = UnitAt(tile);
			var buildingUnder = BuildingAt(tile);
			if (unitUnder == null)
			{
				if (buildingUnder != null && buildingUnder.Player != unit.Player && unit.CanCapture)
					return Menu(ContextCapture, WithDrop(unit, ActionCapture, ActionMove, ActionMoveDefend, ActionCancel));
				return Menu(ContextMove, WithDrop(unit, ActionMove, ActionMoveDefend, ActionCancel));
			}
			if (unitUnder.Player != unit.Player && unit.CanMoveAndAttack())
				return Menu(ContextDirectAttack, ActionAttack, ActionCancel);
			if (unitUnder.Player != unit.Player && AvailableAttacks[y, x] == 2)
				return Menu(ContextDistanceAttack, ActionAttack, ActionCancel);
			if (unitUnder == unit)
			{
				if (buildingUnder != null && buildingUnder.Player != unit.Player && unit.CanCapture)
					return Menu(ContextCapture, WithDrop(unit, ActionCapture, ActionDefend, ActionCancel));
				return HasTargetInRange()
					? Menu(ContextWait, WithDrop(unit, ActionAttack, ActionDefend, ActionCancel))
					: Menu(ContextWait, WithDrop(unit, ActionDefend, ActionCancel));
			}
			if (unitUnder.Player == unit.Player && unitUnder.Definition.CanCarryType(unit.Type))
				return Menu(ContextBoard, ActionBoard, ActionCancel);
			if (unit.CanMergeInto(unitUnder))
				return Menu(ContextMerge, ActionMerge, ActionCancel);
			return null;
		}

		/// <summary>
		/// What the selected unit would do to the enemy on a tile, and what it would take, if it
		/// attacked along the previewed path (#94). Null when it can't attack anything there.
		/// </summary>
		public AttackForecast? ForecastAt(Vector2 tile)
		{
			var unit = SelectedUnit;
			if (unit == null || unit.Moved || !IsOnMap(tile) || AvailableAttacks[(int)tile.Y, (int)tile.X] != 2)
				return null;
			var target = UnitAt(tile);
			if (target == null)
				return null;

			var from = unit.CanMoveAndAttack() ? TileBeforeTarget() ?? unit.Position : unit.Position;
			return unit.Forecast(target, from, Terrains, Buildings);
		}

		/// <summary>
		/// The tile the selected unit moves to before attacking the enemy at the end of its
		/// path, or null when it attacks from where it is.
		/// </summary>
		private Vector2? TileBeforeTarget() =>
			MovePath != null && MovePath.Count > 1 ? MovePath[MovePath.Count - 2].Position.ToVector2() : null;

		/// <summary>
		/// The menu to show when the current player clicks a tile with no unit of
		/// theirs to select: the build menu on one of their production buildings, or
		/// "End turn". If a unit is selected, the click deselects it instead (null).
		/// </summary>
		public ContextMenuRequest MenuForTile(Vector2 tile)
		{
			var unitUnder = UnitAt(tile);
			var buildingUnder = BuildingAt(tile);
			if (SelectedUnit == null && buildingUnder != null && unitUnder == null
				&& buildingUnder.Player != null && buildingUnder.Player.Number == CurrentPlayerNumber)
			{
				var prices = Catalog.GetPrices(buildingUnder.Type);
				if (prices.Count > 0)
					return new ContextMenuRequest(ContextBuild, prices.Keys.Concat(new[] { ActionCancel }).ToList(), prices);
				return Menu(ContextEndTurn, ActionEndTurn);
			}
			if (SelectedUnit != null)
			{
				ClearSelection();
				return null;
			}
			return Menu(ContextEndTurn, ActionEndTurn);
		}

		/// <summary>
		/// Carries out a context menu choice for a tile.
		/// </summary>
		/// <param name="context">The menu's <see cref="ContextMenuRequest.Context"/>.</param>
		/// <param name="action">The chosen entry.</param>
		/// <param name="tile">The tile the menu was opened for.</param>
		/// <returns>
		/// A message to show the player, or null. When boarding or dropping can't be
		/// done, the message says why and nothing changes.
		/// </returns>
		public string Execute(string context, string action, Vector2 tile)
		{
			if (context == ContextBuild)
			{
				if (action != ActionCancel)
				{
					var unit = Catalog.Create(action, CurrentPlayer, tile, true);
					if (unit != null)
					{
						unit.Moved = true;
						Units.Add(unit);
					}
				}
			}
			else if (action == ActionMove)
			{
				SelectedUnit.Move(tile);
				AvailableMoves = new bool[Height, Width];
				ClearSelection();
			}
			else if (action == ActionAttack)
			{
				var target = UnitAt(tile);
				if (context == ContextDirectAttack && TileBeforeTarget() is Vector2 from)
				{
					SelectedUnit.Move(from);
					AvailableMoves = new bool[Height, Width];
				}
				SelectedUnit.Moved = true;
				if (target != null)
				{
					SelectedUnit.Attack(target, Terrains, Buildings);
					if (SelectedUnit.Life <= 0)
						Units.Remove(SelectedUnit);
					if (target.Life <= 0)
						Units.Remove(target);
				}
				ClearSelection();
			}
			else if (action == ActionCapture)
			{
				SelectedUnit.Move(tile);
				AvailableMoves = new bool[Height, Width];
				SelectedUnit.Capture(BuildingAt(tile));
				ClearSelection();
			}
			else if (action == ActionMoveDefend || action == ActionDefend)
			{
				if (action == ActionMoveDefend)
					SelectedUnit.Move(tile);
				SelectedUnit.Defend();
				AvailableMoves = new bool[Height, Width];
				ClearSelection();
			}
			else if (action == ActionMerge)
				Merge(tile);
			else if (action == ActionBoard)
				return Board(tile);
			else if (action == ActionDrop)
				return Drop(tile);
			else if (action == ActionEndTurn)
				PassTurn(); // The screen then plays the AI's turn, if it is one (#22).
			return null;
		}

		/// <summary>The selected unit joins the damaged unit of the same type on a tile (#49).</summary>
		private void Merge(Vector2 tile)
		{
			var unit = SelectedUnit;
			var other = UnitAt(tile);
			if (other == null || !unit.CanMergeInto(other))
				return;
			Units.Remove(unit);
			unit.MergeInto(other);
			AvailableMoves = new bool[Height, Width];
			ClearSelection();
		}

		/// <summary>The selected unit boards the carrier on a tile, leaving the map.</summary>
		private string Board(Vector2 tile)
		{
			var unit = SelectedUnit;
			var carrier = UnitAt(tile);
			switch (carrier == null ? BoardCheck.NotCarried : unit.CanBoard(carrier))
			{
				case BoardCheck.NotEmpty:
					return Strings.Board_NotEmpty;
				case BoardCheck.NoRoom:
					return string.Format(Strings.Board_NoRoom, DisplayNames.Unit(carrier.Type), DisplayNames.Unit(unit.Type));
				case BoardCheck.Allowed:
					Units.Remove(unit);
					unit.Board(carrier);
					AvailableMoves = new bool[Height, Width];
					ClearSelection();
					return null;
				default:
					return null;
			}
		}

		/// <summary>The selected carrier moves to a tile and drops the units aboard around it.</summary>
		private string Drop(Vector2 tile)
		{
			var carrier = SelectedUnit;
			var plan = carrier.PlanDrop(tile, Terrains, Units);
			if (plan.Count == 0)
				return Strings.Drop_NoRoom;

			carrier.Move(tile);
			foreach (var (unit, at) in plan)
			{
				unit.DropAt(at);
				Units.Add(unit);
			}
			AvailableMoves = new bool[Height, Width];
			ClearSelection();
			return carrier.Cargo.Count == 0 ? null : string.Format(Strings.Drop_SomeStayAboard, carrier.Cargo.Count);
		}

		/// <summary>A menu's entries, with "Drop" before "Cancel" when the unit carries units.</summary>
		private static string[] WithDrop(Unit unit, params string[] actions)
		{
			if (unit.Cargo.Count == 0)
				return actions;
			var withDrop = actions.ToList();
			withDrop.Insert(withDrop.IndexOf(ActionCancel), ActionDrop);
			return withDrop.ToArray();
		}

		/// <summary>
		/// Updates the previewed path from the selected unit to the tile under the
		/// cursor, extending the current path where possible so the player can steer
		/// it. Does nothing if no unit is selected or the target hasn't changed.
		/// </summary>
		public void UpdateMovePath(Vector2 target)
		{
			if (SelectedUnit == null || SelectedUnit.Moved || target == _movePathTarget)
				return;
			_movePathTarget = target;

			var unit = SelectedUnit;
			var init = new Point((int)unit.Position.X, (int)unit.Position.Y);
			var goal = new Point((int)target.X, (int)target.Y);
			if (MovePath != null && MovePath.Any())
			{
				var pf = new AStar(Terrains, Units, unit);
				var nodes = pf.FindPath(MovePath.Last().Position, goal, (int)MovePath.Last().DistanceTraveled);
				while (nodes != null && nodes.Any() && MovePath.Any()
					&& (nodes.Last().DistanceTraveled > unit.MovingDistance
					|| nodes.Count > 1 && nodes.Last().Occupied && nodes[nodes.Count - 2].Friendly
					|| MovePath.Count > 0 && nodes.Last().Occupied && MovePath.Last().Friendly))
				{
					MovePath.RemoveAt(MovePath.Count - 1);
					nodes = pf.FindPath(
						MovePath.Any() ? MovePath.Last().Position : init,
						goal,
						MovePath.Any() ? (int)MovePath.Last().DistanceTraveled : 0);
					if (nodes != null && nodes.Count > 1 && nodes.Last().Occupied && nodes[nodes.Count - 2].Friendly)
					{
						var n = pf.FindPath(
							MovePath.Any() ? MovePath.Last().Position : init,
							goal,
							MovePath.Any() ? (int)MovePath.Last().DistanceTraveled : 0,
							false);
						if (n != null)
							nodes = n;
					}
				}
				if (MovePath.Any() && nodes != null)
				{
					var movePathNoNodes = MovePath.Select(u => u.Position).ToList();
					MovePath.AddRange(nodes);

					// Remove duplicates
					foreach (var n in nodes)
					{
						if (n.Position == init)
						{
							MovePath.Clear();
							break;
						}
						var index = movePathNoNodes.IndexOf(n.Position);
						if (index < 0)
							continue;
						MovePath.RemoveRange(index + 1, MovePath.Count - index - 1);
						movePathNoNodes.RemoveRange(index + 1, movePathNoNodes.Count - index - 1);
					}
				}
				else
					MovePath = nodes;
			}
			if (MovePath == null || !MovePath.Any())
			{
				var pf = new AStar(Terrains, Units, unit);
				var nodes = pf.FindPath(init, goal);
				if (nodes != null && nodes.Any() &&
					(nodes.Last().DistanceTraveled <= unit.MovingDistance
					|| nodes.Count > 1 && nodes[nodes.Count - 2].DistanceTraveled <= unit.MovingDistance
					&& AvailableAttacks[nodes.Last().Position.Y, nodes.Last().Position.X] == 2))
					MovePath = nodes;
			}
		}

		/// <summary>
		/// Takes defeated players out of play and decides whether the game is over:
		/// when only one player is left, or no human player is left.
		/// </summary>
		/// <returns>True once the game is over.</returns>
		public bool CheckForGameOver()
		{
			if (IsGameOver)
				return true;

			// Players whose headquarters was taken are already defeated (see Building.Capture).
			// Otherwise a player is out once they have no units and no way to build more.
			foreach (var player in Players.Where(p => !p.Defeated))
			{
				var reason = player.GetEliminationReason(Catalog);
				if (reason != null)
					player.Defeat(reason);
			}

			var defeated = Players.Where(p => p.Defeated).ToList();
			foreach (var player in defeated)
				RemoveFromPlay(player);

			var remaining = Players.Where(p => !p.Defeated).ToList();
			var reasons = string.Join("\n", defeated.Select(p => p.DefeatReason));
			if (remaining.Count == 1)
				GameOverMessage = string.Format(Strings.GameOver_Win, remaining[0].Number, Turn) + "\n" + reasons;
			else if (remaining.Count == 0)
				GameOverMessage = string.Format(Strings.GameOver_Draw, Turn) + "\n" + reasons;
			else if (remaining.All(p => p.IsAI))
				GameOverMessage = string.Format(Strings.GameOver_Defeat, Turn) + "\n" + reasons;
			else
				return false;

			IsGameOver = true;
			ClearSelection();
			return true;
		}

		/// <summary>
		/// Ends the current player's turn and starts the next player's. AI players play
		/// their turn straight away, until it is a human player's turn or the game ends.
		/// </summary>
		internal void EndTurn()
		{
			PassTurn();
			FinishAITurns();
		}

		/// <summary>
		/// Whether an AI player is playing its turn: call <see cref="PlayAIStep"/> or
		/// <see cref="FinishAITurns"/> until it is a human player's turn again.
		/// </summary>
		public bool IsAITurn => !IsGameOver && CurrentPlayer is PlayerAI;

		/// <summary>
		/// Plays the next step of the AI's turn (#22): one of its units, or, once they
		/// have all played, its purchases, after which the turn passes to the next player.
		/// Does nothing unless <see cref="IsAITurn"/>; stops as soon as the game is over.
		/// </summary>
		/// <returns>The unit that played and where it started, or null when no unit played.</returns>
		public AIStep PlayAIStep()
		{
			if (!IsAITurn)
				return null;

			var ai = (PlayerAI)CurrentPlayer;
			var step = ai.PlayNextUnit(Terrains, Buildings, Units);
			if (step != null)
			{
				CheckForGameOver();
				return step;
			}

			ai.FinishTurn(Terrains, Buildings, Units, Catalog);
			if (!CheckForGameOver())
				PassTurn();
			return null;
		}

		/// <summary>
		/// Plays the rest of the AI players' turns at once, until it is a human player's
		/// turn or the game is over.
		/// </summary>
		public void FinishAITurns()
		{
			while (IsAITurn)
				PlayAIStep();
		}

		/// <summary>
		/// Ends the current player's turn and starts the next player's, without playing
		/// it: an AI player's turn is left to <see cref="PlayAIStep"/>.
		/// </summary>
		private void PassTurn()
		{
			if (IsGameOver)
				return;

			// Clean units
			Units.RemoveAll(u => u.Life <= 0);

			// Next player, skipping players who are out of the game
			do
			{
				CurrentPlayerNumber++;
				if (CurrentPlayerNumber > Players.Length)
				{
					CurrentPlayerNumber = 1;
					Turn++;
				}
			} while (CurrentPlayer.Defeated);

			// Neutral marks go once their capturer plays again (#77).
			ClearNeutralMarks(CurrentPlayer);

			// Heal units on friendly buildings
			foreach (var u in Units.Where(u =>
					u.Player.Number == CurrentPlayerNumber
					&& Buildings[(int)u.Position.Y, (int)u.Position.X] != null
					&& Buildings[(int)u.Position.Y, (int)u.Position.X].Player == u.Player
					&& (Buildings[(int)u.Position.Y, (int)u.Position.X].Type == u.Building
					|| u.Building == "Factory")))
				u.Heal();

			// Next turn
			CurrentPlayer.NextTurn();

			(CurrentPlayer as PlayerAI)?.StartTurn();
		}

		/// <summary>
		/// Removes a defeated player's units from the map and makes their buildings neutral.
		/// The buildings they made neutral lose their mark, since their turn never comes again.
		/// </summary>
		private void RemoveFromPlay(Player player)
		{
			Units.RemoveAll(u => u.Player == player);
			player.Units.Clear();
			foreach (var b in player.Buildings.ToList())
				b.Player = null;
			ClearNeutralMarks(player);
		}

		/// <summary>Takes away the neutral marks <paramref name="capturer"/> set (#77).</summary>
		private void ClearNeutralMarks(Player capturer)
		{
			foreach (var building in Buildings)
				building?.ClearNeutralMark(capturer);
		}

		private static ContextMenuRequest Menu(string context, params string[] actions)
		{
			return new ContextMenuRequest(context, actions);
		}
	}
}
