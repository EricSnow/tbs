using System;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.UI
{
	/// <summary>
	/// What the player's clicks on the battle map do (#120): select a unit, open its menu, the
	/// build menu or the "End turn" menu, choose an entry, deselect, or show a unit's attack
	/// range. The screen reads the mouse, calls this, and draws the result. Under fog of war,
	/// a unit the player doesn't see is as if it weren't there (#186).
	/// </summary>
	internal sealed class BoardInteraction
	{
		private readonly GameSession _session;
		private Point _menuTile;
		private int[,] _range;

		/// <param name="session">The game being played.</param>
		public BoardInteraction(GameSession session)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
		}

		/// <summary>The open context menu, or null.</summary>
		public ContextMenuRequest Menu { get; private set; }

		/// <summary>The unit whose attack range is shown while the right button is held, or null.</summary>
		public Unit RangeUnit { get; private set; }

		/// <summary>
		/// A left click on the map. With a menu open, it only closes the menu: choosing one of
		/// its entries is <see cref="Choose"/>.
		/// </summary>
		/// <param name="tile">The tile under the cursor; off the map for none.</param>
		public void LeftClick(Point tile)
		{
			if (Menu != null)
			{
				CloseMenu();
				return;
			}
			if (!_session.IsOnMap(tile))
				return;

			var unitUnder = _session.VisibleUnitAt(tile);
			if (_session.CanSelect(unitUnder))
				_session.Select(unitUnder);
			else if (SelectedUnitReaches(tile))
				OpenMenu(_session.MenuForSelectedUnit(tile), tile);
			// Not on another of the player's units that can still play: that click does nothing.
			else if (unitUnder == null || unitUnder.Moved || unitUnder.Player.Number != _session.CurrentPlayerNumber)
				OpenMenu(_session.MenuForTile(tile), tile);
		}

		/// <summary>
		/// A right click on the map: closes the menu, or shows the range of the unit on the
		/// tile, or deselects the selected unit.
		/// </summary>
		/// <param name="tile">The tile under the cursor; off the map for none.</param>
		public void RightClick(Point tile)
		{
			if (Menu != null)
			{
				CloseMenu();
				return;
			}

			var unitUnder = _session.VisibleUnitAt(tile);
			if (unitUnder == null)
			{
				_session.ClearSelection();
				return;
			}
			RangeUnit = unitUnder;
			_range = _session.ComputeAttacks(unitUnder, false);
		}

		/// <summary>The right button isn't held any more: hides the range it showed.</summary>
		public void RightRelease() => RangeUnit = null;

		/// <summary>
		/// Whether to show a tile as one <see cref="RangeUnit"/> can attack. The selected unit's
		/// own moves stay visible, so its range leaves those tiles out.
		/// </summary>
		public bool ShowsRange(int x, int y) =>
			RangeUnit != null && _range[y, x] != 0
			&& (RangeUnit != _session.SelectedUnit || RangeUnit.Moved || !_session.AvailableMoves[y, x]);

		/// <summary>Closes the menu without choosing anything.</summary>
		public void CloseMenu() => Menu = null;

		/// <summary>Carries out an entry of the open menu, and closes it.</summary>
		/// <param name="entry">The entry's index in <see cref="Menu"/>.</param>
		/// <returns>
		/// A message for the player, or null; and the slide to show, or null when no unit moved
		/// or the one that did has left the map.
		/// </returns>
		public (string Message, UnitSlide? Slide) Choose(int entry)
		{
			var menu = Menu;
			CloseMenu();

			// The unit isn't selected any more once it has carried out its orders, and its path is gone.
			var unit = _session.SelectedUnit;
			var path = unit == null ? null : _session.PathFor(menu, _menuTile);
			var message = _session.Execute(menu.Context, menu.Actions[entry], _menuTile);
			if (unit == null)
				return (message, null);

			var slide = new UnitSlide(unit, path);
			return (message, slide.IsVisible(_session) ? slide : null);
		}

		/// <summary>
		/// Takes back the player's last move (#224), and closes the menu and hides the range,
		/// which may not be right any more. Does nothing when there is no move to take back.
		/// </summary>
		/// <returns>Whether a move was taken back.</returns>
		public bool TakeBack()
		{
			if (!_session.CanTakeBack)
				return false;
			CloseMenu();
			RightRelease();
			_session.TakeBack();
			return true;
		}

		/// <summary>
		/// Selects the next unit that can still act (#152), as if it had been clicked: the first of
		/// <see cref="GameSession.ReadyUnits"/> after the selected unit in <see cref="GameSession.Units"/>,
		/// wrapping round, or before it when going backwards. Does nothing with a menu open.
		/// </summary>
		/// <param name="backwards">Whether to go to the previous unit instead.</param>
		/// <returns>The unit now selected, or null when there is none to select.</returns>
		public Unit SelectNextUnit(bool backwards)
		{
			if (Menu != null)
				return null;
			var ready = _session.ReadyUnits;
			if (ready.Count == 0)
				return null;

			var units = _session.Units.ToList();
			var step = backwards ? -1 : 1;
			// A selected unit that has left the map (destroyed or aboard) counts as none: start from an end.
			var current = _session.SelectedUnit == null ? -1 : units.IndexOf(_session.SelectedUnit);
			if (current == -1 && backwards)
				current = units.Count;
			// Every ready unit is in Units, so going once round finds one.
			var unit = Enumerable.Range(1, units.Count)
				.Select(i => units[((current + step * i) % units.Count + units.Count) % units.Count])
				.First(ready.Contains);
			// CanSelect refuses another unit while one is selected; this also drops its path.
			_session.ClearSelection();
			_session.Select(unit);
			return unit;
		}

		private bool SelectedUnitReaches(Point tile) =>
			_session.SelectedUnit != null && !_session.SelectedUnit.Moved
			&& (_session.AvailableMoves[tile.Y, tile.X] || _session.AvailableAttacks[tile.Y, tile.X] == 2);

		/// <summary>Opens a menu for a tile, if it offers one.</summary>
		private void OpenMenu(ContextMenuRequest menu, Point tile)
		{
			Menu = menu;
			_menuTile = tile;
		}
	}
}
