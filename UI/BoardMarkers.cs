using System;
using System.Collections.Generic;
using System.Linq;
using TBS.Core.Pathfinding;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.UI
{
	/// <summary>
	/// What the battle map shows on each tile (#168): the selected unit's moves and the enemies
	/// it can attack, the range shown by a right click, and the ranges of the unit under the
	/// cursor, the path previewed to the cursor, and how each unit is drawn. The screen draws
	/// what this says.
	/// </summary>
	internal sealed class BoardMarkers
	{
		private readonly GameSession _session;
		private readonly BoardInteraction _board;
		private readonly HoverRanges _hover;

		/// <param name="session">The game being played.</param>
		/// <param name="board">What clicks have shown, such as a right-click range.</param>
		/// <param name="hover">The ranges of the unit under the cursor.</param>
		public BoardMarkers(GameSession session, BoardInteraction board, HoverRanges hover)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_board = board ?? throw new ArgumentNullException(nameof(board));
			_hover = hover ?? throw new ArgumentNullException(nameof(hover));
		}

		/// <summary>
		/// The markers on a tile. A tile gets at most one of each, even where several ranges
		/// overlap.
		/// </summary>
		public TileMarkers MarkersAt(int x, int y)
		{
			var markers = TileMarkers.None;
			if (SelectedUnitMovesTo(x, y) || _hover.ShowsMove(x, y))
				markers |= TileMarkers.Move;
			if (SelectedUnitCanHit(x, y) || _board.ShowsRange(x, y) || _hover.ShowsAttack(x, y))
				markers |= TileMarkers.Attack;
			return markers;
		}

		/// <summary>
		/// The steps of the previewed path to label, in order; none when no path is shown. A path
		/// onto an enemy is shown only for a unit that attacks after moving: the others fire from
		/// where they stand. Steps the unit can neither move to nor attack are left out.
		/// </summary>
		public IReadOnlyList<PathLabel> PathLabels()
		{
			var path = _session.MovePath;
			var unit = _session.SelectedUnit;
			if (path == null || unit == null || !(path.Any() && !path.Last().Occupied || unit.CanMoveAndAttack()))
				return [];
			return path
				.Where(s => _session.AvailableMoves[s.Position.Y, s.Position.X] || _session.AvailableAttacks[s.Position.Y, s.Position.X] == 2)
				.Select(s => new PathLabel(s.Position, s.DistanceTraveled, KindOf(s)))
				.ToList();
		}

		/// <summary>Whether a unit is drawn greyed: one of the current player's that has played this turn.</summary>
		public bool IsGreyed(Unit unit) => unit.Moved && unit.Player.Number == _session.CurrentPlayerNumber;

		/// <summary>Whether a unit's sprite is drawn mirrored, so that player 1's units face the others.</summary>
		public static bool IsMirrored(Unit unit) => unit.Player.Number == 1;

		private static PathLabelKind KindOf(PathStep step) =>
			step.Friendly ? PathLabelKind.Friend : step.Occupied ? PathLabelKind.Enemy : PathLabelKind.Free;

		/// <summary>A unit that has moved has no moves left to show.</summary>
		private bool SelectedUnitMovesTo(int x, int y) =>
			_session.SelectedUnit != null && !_session.SelectedUnit.Moved && _session.AvailableMoves[y, x];

		/// <summary>Only tiles holding an enemy it can hurt (2), not every tile in range (1).</summary>
		private bool SelectedUnitCanHit(int x, int y) =>
			_session.SelectedUnit != null && _session.AvailableAttacks[y, x] == 2;
	}
}
