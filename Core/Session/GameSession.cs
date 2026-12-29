using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Pathfinding;
using TBS.Core.Players;
using TBS.Core.Session.Actions;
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
		// Context menu entries (internal IDs; DisplayNames.Action gives the text shown).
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

		private Point? _movePathTarget;

		/// <summary>One move for now; raising it lets the player take back several, one after the other (#226).</summary>
		private const int MovesToTakeBack = 1;

		private readonly TurnHistory _history = new TurnHistory(MovesToTakeBack);

		/// <summary>Starts a game on a loaded map, with player 1 to play.</summary>
		public GameSession(Map map)
			: this(map.Players, map.Terrains, map.Buildings, map.Units, map.Catalog)
		{
			MapName = map.Name;
		}

		/// <summary>
		/// Starts a game on day 1 with player 1 to play (who receives their income),
		/// with the unit types of <paramref name="catalog"/>: what buildings make, and what it costs.
		/// </summary>
		public GameSession(Player[] players, Terrain[,] terrains, Building[,] buildings, List<Unit> units, UnitCatalog catalog)
			: this(players, terrains, buildings, units, catalog, 1, 1)
		{
			CurrentPlayer.NextTurn();
		}

		/// <summary>
		/// Resumes a game (#95) in the middle of a player's turn: unlike when a turn starts,
		/// the player gets no income and their units stay as they are.
		/// </summary>
		internal GameSession(Player[] players, Terrain[,] terrains, Building[,] buildings, List<Unit> units, UnitCatalog catalog,
			int turn, int currentPlayerNumber)
		{
			Players = players;
			Terrains = terrains;
			Buildings = buildings;
			Units = units;
			Catalog = catalog;
			Battlefield = new Battlefield(terrains, buildings, units);

			AvailableMoves = new bool[Height, Width];
			AvailableAttacks = new int[Height, Width];
			Turn = turn;
			CurrentPlayerNumber = currentPlayerNumber;
		}

		/// <summary>The title of the map the game is played on; empty when the game wasn't started from one.</summary>
		internal string MapName { get; init; } = string.Empty;

		/// <summary>Map width in tiles.</summary>
		public int Width => Battlefield.Width;
		/// <summary>Map height in tiles.</summary>
		public int Height => Battlefield.Height;
		/// <summary>The players, in turn order.</summary>
		public Player[] Players { get; }
		/// <summary>Terrain of each tile, indexed [y, x].</summary>
		public Terrain[,] Terrains { get; }
		/// <summary>Building on each tile, or null, indexed [y, x].</summary>
		public Building[,] Buildings { get; }
		/// <summary>Every unit still in the game.</summary>
		public List<Unit> Units { get; }
		/// <summary><see cref="Terrains"/>, <see cref="Buildings"/> and <see cref="Units"/> together, as the units and the AI take them.</summary>
		internal Battlefield Battlefield { get; }
		/// <summary>The unit types the game is played with.</summary>
		internal UnitCatalog Catalog { get; }

		/// <summary>
		/// Whether the game is played with fog of war (#185): a human player sees only the
		/// enemy units that their side's units see (see <see cref="Visibility"/>). The AI sees everything.
		/// </summary>
		public bool IsFoggy { get; init; }

		/// <summary>
		/// The human player whose view of the map is shown: the current player, or during an
		/// AI's turn the last human before it in turn order who is still playing. Null when
		/// no one still playing is human.
		/// </summary>
		internal Player Viewer
		{
			get
			{
				for (var back = 0; back < Players.Length; ++back)
				{
					var player = Players[(CurrentPlayerNumber - 1 - back + Players.Length) % Players.Length];
					if (player is not PlayerAI && !player.Defeated)
						return player;
				}
				return null;
			}
		}

		/// <summary>The unit on a tile if the <see cref="Viewer"/> sees it, otherwise null. Without fog, any unit.</summary>
		public Unit VisibleUnitAt(Point tile) => SeenBy(Viewer).UnitAt(tile);

		/// <summary>
		/// What the <see cref="Viewer"/> sees now (#186), for the screen to draw only that; null when
		/// everything is seen: without fog, or when no one still playing is human. A snapshot: ask
		/// again after anything moves.
		/// </summary>
		public Visibility ViewerSight() => IsFoggy && Viewer is Player viewer ? new Visibility(Battlefield, viewer) : null;

		/// <summary>
		/// The map with only the units the current player sees (#185), which everything that
		/// tells them something uses, so that a hidden enemy gives nothing away: not even a gap
		/// in a move range. During an AI's turn, and without fog, it is the whole <see cref="Battlefield"/>.
		/// A snapshot: ask again after anything moves.
		/// </summary>
		internal Battlefield SeenBattlefield => IsAITurn ? Battlefield : SeenBy(CurrentPlayer);

		private Battlefield SeenBy(Player viewer)
		{
			if (!IsFoggy || viewer == null)
				return Battlefield;
			var sight = new Visibility(Battlefield, viewer);
			return new Battlefield(Terrains, Buildings, Units.Where(sight.Sees).ToList());
		}

		/// <summary>The day, starting at 1; it goes up when player 1's turn comes round again.</summary>
		public int Turn { get; private set; }

		/// <summary>Number (1-based) of the player whose turn it is.</summary>
		public int CurrentPlayerNumber { get; private set; }

		internal Player CurrentPlayer => Players[CurrentPlayerNumber - 1];

		internal bool IsGameOver { get; private set; }

		/// <summary>
		/// Whether the game can be saved now (#95): during a human player's turn. An AI's
		/// half-played turn has no place in a save, and a finished game has nothing left to play.
		/// </summary>
		public bool CanSave => !IsGameOver && !IsAITurn;

		/// <summary>Who won, on which day and why; set once <see cref="IsGameOver"/> is true.</summary>
		public string GameOverMessage { get; private set; }

		/// <summary>The unit the current player selected, or null.</summary>
		public Unit SelectedUnit { get; private set; }

		/// <summary>Tiles the selected unit can move to ([y, x]).</summary>
		public bool[,] AvailableMoves { get; private set; }

		/// <summary>
		/// Tiles the selected unit can attack ([y, x]): 0 = out of range, 1 = in range,
		/// 2 = in range and holding an enemy it can hurt.
		/// </summary>
		public int[,] AvailableAttacks { get; private set; }

		/// <summary>The path previewed from the selected unit to the cursor, or null.</summary>
		public List<PathStep> MovePath { get; private set; }

		/// <summary>Whether a tile position is on the map.</summary>
		public bool IsOnMap(Point tile)
		{
			return Battlefield.Contains(tile);
		}

		/// <summary>The unit on a tile, or null.</summary>
		public Unit UnitAt(Point tile)
		{
			return Battlefield.UnitAt(tile);
		}

		internal Building BuildingAt(Point tile)
		{
			return Battlefield.BuildingAt(tile);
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
		/// The current player's units on the map that haven't moved yet (#152), in the order of
		/// <see cref="Units"/>. Empty during an AI's turn and once the game is over, when the
		/// player has nothing left to order.
		/// </summary>
		public IReadOnlyList<Unit> ReadyUnits =>
			IsGameOver || IsAITurn
				? Array.Empty<Unit>()
				: Units.Where(unit => !unit.Moved && unit.Player.Number == CurrentPlayerNumber).ToList();

		/// <summary>
		/// Selects a unit and works out where it can move and what it can attack.
		/// </summary>
		public void Select(Unit unit)
		{
			SelectedUnit = unit;
			var reach = ReachOf(unit);
			AvailableAttacks = ComputeAttacks(unit, reach, true);
			AvailableMoves = ComputeMoves(reach);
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
			return ComputeMoves(ReachOf(unit));
		}

		private bool[,] ComputeMoves(MovementRange reach)
		{
			var moves = new bool[Height, Width];
			foreach (var tile in reach.Tiles)
				if (!reach.IsEnemy(tile))
					moves[tile.Y, tile.X] = true;
			return moves;
		}

		/// <summary>
		/// What a unit can reach this turn, worked out once per selection rather than
		/// with one path search per tile (#93).
		/// </summary>
		private MovementRange ReachOf(Unit unit)
		{
			return new MovementRange(SeenBattlefield, unit, unit.MoveBudget);
		}

		/// <summary>
		/// Tiles a unit can attack this turn ([y, x]), moving first if it can move and
		/// attack: 0 = out of range, 1 = in range, 2 = in range and holding an enemy it can hurt.
		/// </summary>
		/// <param name="unit">The unit.</param>
		/// <param name="real">
		/// True for the unit's actual options (it can't stop on a friendly unit's tile);
		/// false for the hover and right-click previews, where friends may still move away.
		/// </param>
		public int[,] ComputeAttacks(Unit unit, bool real = true)
		{
			return ComputeAttacks(unit, ReachOf(unit), real);
		}

		private int[,] ComputeAttacks(Unit unit, MovementRange reach, bool real)
		{
			var attacks = new int[Height, Width];
			MarkAttacksFrom(reach.Start, unit, reach, attacks);
			if (unit.CanMoveAndAttack())
				foreach (var tile in reach.Tiles)
					if (real ? reach.CanStopOn(tile) : !reach.IsEnemy(tile))
						MarkAttacksFrom(tile, unit, reach, attacks);
			return attacks;
		}

		/// <summary>Marks the tiles a unit can fire at from a tile, as in <see cref="AvailableAttacks"/>.</summary>
		private void MarkAttacksFrom(Point from, Unit unit, MovementRange reach, int[,] attacks)
		{
			for (var y = Math.Max(from.Y - unit.RangeMax, 0); y <= Math.Min(from.Y + unit.RangeMax, Height - 1); ++y)
				for (var x = Math.Max(from.X - unit.RangeMax, 0); x <= Math.Min(from.X + unit.RangeMax, Width - 1); ++x)
				{
					var tile = new Point(x, y);
					var distance = TileDistance.Steps(from, tile);
					if (distance >= unit.RangeMin && distance <= unit.RangeMax)
						attacks[y, x] = reach.IsEnemy(tile) && unit.CanHurt(reach.UnitAt(tile)) ? 2 : 1;
				}
		}

		/// <summary>
		/// The menu to show when the current player clicks a tile while a unit is
		/// selected and hasn't moved, or null if that tile offers nothing.
		/// </summary>
		public ContextMenuRequest MenuForSelectedUnit(Point tile)
		{
			var unit = SelectedUnit;
			if (unit == null || unit.Moved)
				return null;
			if (!AvailableMoves[tile.Y, tile.X] && AvailableAttacks[tile.Y, tile.X] != 2)
				return null;

			var context = new UnitActionContext(this, tile);
			return context.Menu == null
				? null
				: Menu(context.Menu, UnitActions.OfferedIn(context).Append(ActionCancel).ToArray());
		}

		/// <summary>
		/// What the selected unit would do to the enemy on a tile, and what it would take, if it
		/// attacked along the previewed path (#94). Null when it can't attack anything there.
		/// </summary>
		public AttackForecast? ForecastAt(Point tile)
		{
			var unit = SelectedUnit;
			if (unit == null || unit.Moved || !IsOnMap(tile) || AvailableAttacks[tile.Y, tile.X] != 2)
				return null;
			var seen = SeenBattlefield;
			var target = seen.UnitAt(tile);
			if (target == null)
				return null;

			return unit.Forecast(target, TileToAttackFrom(tile), seen);
		}

		/// <summary>
		/// The tile the selected unit attacks an enemy from: where it is, or, if it can move
		/// and attack, the free tile its path leads to (#110). Without a usable path, it is the
		/// cheapest free tile next to the enemy.
		/// </summary>
		internal Point TileToAttackFrom(Point target)
		{
			if (!SelectedUnit.CanMoveAndAttack())
				return SelectedUnit.Position;
			return TileBeforeTarget(target) ?? CheapestTileToAttackFrom(target) ?? SelectedUnit.Position;
		}

		/// <summary>
		/// The last tile of the path before the enemy it ends on, or null if the path doesn't
		/// end there or the selected unit can't stop on that tile.
		/// </summary>
		private Point? TileBeforeTarget(Point target)
		{
			if (MovePath == null || !MovePath.Any() || MovePath.Last().Position != target)
				return null;
			if (MovePath.Count == 1)
				return SelectedUnit.Position;
			var before = MovePath[MovePath.Count - 2];
			return before.DistanceTraveled <= SelectedUnit.MoveBudget && SeenBattlefield.UnitAt(before.Position) == null
				? before.Position
				: null;
		}

		/// <summary>
		/// The tile next to an enemy that costs the selected unit the least to stop on (the
		/// first one row by row if several do), or null if there is none.
		/// </summary>
		private Point? CheapestTileToAttackFrom(Point target)
		{
			var reach = ReachOf(SelectedUnit);
			Point? cheapest = null;
			var lowest = int.MaxValue;
			foreach (var step in new[] { new Point(0, -1), new Point(-1, 0), new Point(1, 0), new Point(0, 1) })
			{
				var tile = target + step;
				if (!reach.CanStopOn(tile) || !reach.TryGetCost(tile, out var cost) || cost >= lowest)
					continue;
				cheapest = tile;
				lowest = cost;
			}
			return cheapest;
		}

		/// <summary>
		/// The menu to show when the current player clicks a tile with no unit of
		/// theirs to select: the build menu on one of their production buildings, or
		/// "End turn". If a unit is selected, the click deselects it instead (null).
		/// </summary>
		public ContextMenuRequest MenuForTile(Point tile)
		{
			var unitUnder = SeenBattlefield.UnitAt(tile);
			var buildingUnder = BuildingAt(tile);
			if (SelectedUnit == null && buildingUnder != null && unitUnder == null
				&& buildingUnder.Player != null && buildingUnder.Player.Number == CurrentPlayerNumber)
			{
				var prices = Catalog.GetPrices(buildingUnder.Type, Battlefield.TerrainAt(tile));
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
		/// The tiles the selected unit goes through, its own first, when it carries out a choice
		/// of its context menu that moves it (#148): along <see cref="MovePath"/>, which the player
		/// steered, if that leads there, as far as an ambush lets it (see <see cref="MoveSelectedUnit"/>).
		/// Ask before <see cref="Execute"/>, which clears the path.
		/// </summary>
		/// <param name="menu">The menu opened for the selected unit.</param>
		/// <param name="tile">The tile the menu was opened for.</param>
		public IReadOnlyList<Point> PathFor(ContextMenuRequest menu, Point tile)
		{
			var isAttack = menu.Context is ContextDirectAttack or ContextDistanceAttack;
			return UntilAmbush(PlannedRoute(isAttack ? TileToAttackFrom(tile) : tile));
		}

		/// <summary>
		/// The route the player means the selected unit to take to a tile, its own tile first:
		/// <see cref="MovePath"/> if that leads there, otherwise the cheapest route they see.
		/// </summary>
		private IReadOnlyList<Point> PlannedRoute(Point destination)
		{
			var last = MovePath?.FindIndex(s => s.Position == destination) ?? -1;
			return last < 0
				? new MoveRoute(SeenBattlefield, SelectedUnit).To(destination)
				: MovePath.Take(last + 1).Select(s => s.Position).Prepend(SelectedUnit.Position).ToArray();
		}

		/// <summary>
		/// A route cut short before the first enemy on it, which only a hidden one can be (#185).
		/// The tile before it is always free: it is never the unit's own tile, nor a friendly
		/// unit's, since a unit next to an enemy sees it.
		/// </summary>
		private IReadOnlyList<Point> UntilAmbush(IReadOnlyList<Point> route)
		{
			var player = SelectedUnit.Player;
			for (var i = 1; i < route.Count; ++i)
				if (Battlefield.UnitAt(route[i]) is Unit unit && !player.IsFriendOf(unit.Player))
					return route.Take(i).ToArray();
			return route;
		}

		/// <summary>
		/// Moves the selected unit to a tile along the route the player sees, the way
		/// <see cref="PathFor"/> shows it. A hidden enemy on the way ambushes it (#185): it
		/// stops on the last tile before that enemy, its turn ends, and the rest of its orders
		/// are off.
		/// </summary>
		/// <returns>Whether it got there; false after an ambush.</returns>
		internal bool MoveSelectedUnit(Point destination)
		{
			var route = UntilAmbush(PlannedRoute(destination));
			var stop = route[route.Count - 1];
			SelectedUnit.MoveTo(stop, Battlefield);
			return stop == destination;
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
		public string Execute(string context, string action, Point tile)
		{
			if (context != ContextBuild && action == ActionEndTurn)
			{
				PassTurn(); // The screen then plays the AI's turn, if it is one (#22).
				return null;
			}

			var before = new BoardSnapshot(this);
			var seen = SeenBattlefield.Units.ToHashSet();
			string message = null;
			if (context == ContextBuild)
				Build(action, tile);
			else
				message = UnitActions.Find(action)?.Execute(new UnitActionContext(this, tile, context));
			Remember(before, seen);
			return message;
		}

		/// <summary>
		/// Whether the current player can take back their last move (#224): anything they did
		/// this turn, such as moving, attacking, capturing or buying a unit.
		/// </summary>
		public bool CanTakeBack => !IsGameOver && !IsAITurn && !_history.IsEmpty;

		/// <summary>
		/// Takes back the current player's last move (#224): the board is as it was before it,
		/// with no unit selected. Does nothing unless <see cref="CanTakeBack"/>.
		/// </summary>
		public void TakeBack()
		{
			if (!CanTakeBack)
				return;
			_history.Pop().Restore();
			FinishSelectedUnit();
			_movePathTarget = null;
		}

		/// <summary>
		/// Remembers a move so that it can be taken back, if it changed anything: cancelling, or
		/// an order that was refused, isn't a move. In fog of war, a move that uncovered an enemy
		/// is final, and so are the ones before it: taking it back would be scouting for free.
		/// </summary>
		/// <param name="before">The board before the move.</param>
		/// <param name="seen">The units the player saw before it.</param>
		private void Remember(BoardSnapshot before, HashSet<Unit> seen)
		{
			if (before.Matches(new BoardSnapshot(this)))
				return;
			if (SeenBattlefield.Units.Any(u => !u.Player.IsFriendOf(CurrentPlayer) && !seen.Contains(u)))
				_history.Clear();
			else
				_history.Push(before);
		}

		/// <summary>Buys a unit on one of the current player's buildings, if they can afford it.</summary>
		private void Build(string type, Point tile)
		{
			if (type == ActionCancel)
				return;
			var unit = Catalog.Create(type, CurrentPlayer, tile, true);
			if (unit == null)
				return;
			unit.Moved = true;
			Units.Add(unit);
		}

		/// <summary>Deselects the selected unit, which has carried out its orders for this turn.</summary>
		internal void FinishSelectedUnit()
		{
			AvailableMoves = new bool[Height, Width];
			ClearSelection();
		}

		/// <summary>
		/// Updates the previewed path from the selected unit to the tile under the
		/// cursor, extending the current path where possible so the player can steer
		/// it. Does nothing if no unit is selected or the target hasn't changed.
		/// </summary>
		public void UpdateMovePath(Point target)
		{
			if (SelectedUnit == null || SelectedUnit.Moved || target == _movePathTarget)
				return;
			_movePathTarget = target;

			var unit = SelectedUnit;
			var init = unit.Position;
			var seen = SeenBattlefield;

			// No path goes on past an enemy, so start again from the unit.
			if (MovePath != null && MovePath.Any() && MovePath.Last().Occupied)
				MovePath = null;

			if (MovePath != null && MovePath.Any())
			{
				var pf = new AStar(seen, unit);
				var nodes = pf.FindPath(MovePath.Last().Position, target, (int)MovePath.Last().DistanceTraveled);
				while (nodes != null && nodes.Any() && MovePath.Any()
					&& (nodes.Last().DistanceTraveled > unit.MoveBudget
					|| nodes.Count > 1 && nodes.Last().Occupied && nodes[nodes.Count - 2].Friendly
					|| MovePath.Count > 0 && nodes.Last().Occupied && MovePath.Last().Friendly))
				{
					MovePath.RemoveAt(MovePath.Count - 1);
					nodes = pf.FindPath(
						MovePath.Any() ? MovePath.Last().Position : init,
						target,
						MovePath.Any() ? (int)MovePath.Last().DistanceTraveled : 0);
					if (nodes != null && nodes.Count > 1 && nodes.Last().Occupied && nodes[nodes.Count - 2].Friendly)
					{
						var n = pf.FindPath(
							MovePath.Any() ? MovePath.Last().Position : init,
							target,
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
				var pf = new AStar(seen, unit);
				var nodes = pf.FindPath(init, target);
				if (nodes != null && nodes.Any() &&
					(nodes.Last().DistanceTraveled <= unit.MoveBudget
					|| nodes.Count > 1 && nodes[nodes.Count - 2].DistanceTraveled <= unit.MoveBudget
					&& AvailableAttacks[nodes.Last().Position.Y, nodes.Last().Position.X] == 2))
					MovePath = nodes;
			}

			if (unit.CanMoveAndAttack() && AvailableAttacks[target.Y, target.X] == 2 && TileBeforeTarget(target) == null)
				MovePath = CheapestPathToAttack(target);
		}

		/// <summary>The path to the cheapest tile to attack an enemy from, then onto the enemy's tile.</summary>
		private List<PathStep> CheapestPathToAttack(Point target)
		{
			var unit = SelectedUnit;
			var path = new List<PathStep>();
			if (CheapestTileToAttackFrom(target) is Point from && from != unit.Position)
				path = new AStar(SeenBattlefield, unit).FindPath(unit.Position, from);

			// Made by hand, because the enemy may be on terrain this unit can't enter, such as a
			// copter over the sea; a path search leaves that out.
			var cost = (path.LastOrDefault()?.DistanceTraveled ?? 0)
				+ Math.Max(0, unit.WeightFromType(Terrains[target.Y, target.X]));
			path.Add(new PathStep(target, cost, Occupied: true, Friendly: false));
			return path;
		}

		/// <summary>
		/// Takes defeated players out of play and decides whether the game is over:
		/// when only one side is left (a player, or a team: #127), or no human player is left.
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
			if (remaining.Count == 0)
				GameOverMessage = string.Format(Strings.GameOver_Draw, Turn) + "\n" + reasons;
			else if (remaining.All(remaining[0].IsFriendOf))
				GameOverMessage = WinMessage(remaining[0]) + "\n" + reasons;
			else if (remaining.All(p => p.IsAI))
				GameOverMessage = string.Format(Strings.GameOver_Defeat, Turn) + "\n" + reasons;
			else
				return false;

			IsGameOver = true;
			ClearSelection();
			return true;
		}

		/// <summary>Says that a player has won, or their team when they are on one (#127).</summary>
		private string WinMessage(Player winner)
		{
			return winner.Team == Team.None
				? string.Format(Strings.GameOver_Win, winner.Number, Turn)
				: string.Format(Strings.GameOver_TeamWin, DisplayNames.Team(winner.Team), Turn);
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
		/// <returns>The unit that played and the way it went, or null when no unit played.</returns>
		public AIStep PlayAIStep()
		{
			if (!IsAITurn)
				return null;

			var ai = (PlayerAI)CurrentPlayer;
			var step = ai.PlayNextUnit(Battlefield);
			if (step != null)
			{
				CheckForGameOver();
				return step;
			}

			ai.FinishTurn(Battlefield, Catalog);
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

			// No one takes back another player's moves, nor their own from an earlier turn (#224).
			_history.Clear();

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

			var units = Units.Where(u => u.Player == CurrentPlayer).ToList();

			// Aircraft use gas every day but the first (#151). All of them before anyone is
			// resupplied, so a Rig saves the plane next to it wherever the two are in the list.
			if (Turn > 1)
				foreach (var u in units)
					u.UseDailyGas();

			// Heal and resupply units on friendly buildings, and let units resupply others (#109)
			foreach (var u in units)
			{
				if (u.IsServicedBy(BuildingAt(u.Position)))
				{
					u.Heal();
					u.Resupply();
				}
				u.ResupplyOthers(Units);
			}

			if (CrashPlanes(units))
				return;

			// Next turn
			CurrentPlayer.NextTurn();

			(CurrentPlayer as PlayerAI)?.StartTurn();
		}

		/// <summary>
		/// Planes left with no gas crash, with anything aboard (#151). When that costs the
		/// player the game, the turn goes on to the next player, unless the game is over.
		/// </summary>
		/// <param name="units">The current player's units on the map.</param>
		/// <returns>Whether the current player is out of the game, and so doesn't play.</returns>
		private bool CrashPlanes(IEnumerable<Unit> units)
		{
			var crashed = units.Where(u => u.Crashes).ToList();
			foreach (var u in crashed)
			{
				u.Die();
				Units.Remove(u);
			}
			if (crashed.Count == 0 || !CheckForGameOver() && !CurrentPlayer.Defeated)
				return false;
			PassTurn();
			return true;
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
