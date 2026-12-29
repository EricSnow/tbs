using System;
using Microsoft.Xna.Framework;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.UI
{
	/// <summary>
	/// Where the unit under the cursor, the player's or an enemy's, can move and attack (#94).
	/// Under fog of war, only a unit the player sees (#186).
	/// </summary>
	/// <remarks>
	/// The ranges are worked out when a unit starts being hovered, not every frame. Nothing is
	/// shown while the board can change (<see cref="Update"/> with <c>enabled</c> false, or an
	/// AI turn), so they are worked out again afterwards.
	/// </remarks>
	internal sealed class HoverRanges
	{
		private readonly GameSession _session;
		private Unit _unit;
		private bool[,] _moves;
		private int[,] _attacks;

		public HoverRanges(GameSession session)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
		}

		/// <summary>
		/// Follows the cursor. Shows nothing while a unit is selected, because the selected
		/// unit's own ranges are shown then.
		/// </summary>
		/// <param name="tile">The tile under the cursor; off the map for none.</param>
		/// <param name="enabled">False to hide the ranges, such as while a menu is open.</param>
		public void Update(Point tile, bool enabled)
		{
			var unit = enabled && _session.SelectedUnit == null && !_session.IsAITurn ? _session.VisibleUnitAt(tile) : null;
			if (unit == _unit)
				return;
			_unit = unit;
			_moves = unit == null ? null : _session.ComputeMoves(unit);
			_attacks = unit == null ? null : _session.ComputeAttacks(unit, false);
		}

		/// <summary>Whether to show a tile as one the unit can move to.</summary>
		public bool ShowsMove(int x, int y) => _unit != null && _moves[y, x];

		/// <summary>
		/// Whether to show a tile as one the unit can attack. A unit that attacks after moving
		/// could attack nearly every tile it can move to, so only the tiles beyond are shown;
		/// for the others, such as Artillery, the two ranges overlap.
		/// </summary>
		public bool ShowsAttack(int x, int y) =>
			_unit != null && _attacks[y, x] != 0 && _unit.Position != new Point(x, y)
			&& (!_moves[y, x] || !_unit.CanMoveAndAttack());
	}
}
