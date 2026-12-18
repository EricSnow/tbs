using System;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.UI.Layout;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>
	/// The units a map allows (#128): every unit with a checkbox. Enter or a click ticks
	/// or unticks one, and Left and Right go to the column beside.
	/// </summary>
	internal class MapUnitsScreen : MenuScreen
	{
		/// <summary>Where the list starts, below the title.</summary>
		private const int Top = 120;

		/// <summary>Space kept free left and right of the list.</summary>
		private const int SideMargin = 16;

		private readonly MapDocument _document;
		private readonly string[] _types;
		private readonly MenuEntry _back;
		private ChecklistLayout _layout;

		public MapUnitsScreen(MapEditorScreen editor)
			: base(Strings.EditorMenu_AllowedUnits)
		{
			_document = editor.Document;
			_types = _document.UnitTypes.ToArray();

			foreach (var type in _types)
			{
				var entry = new MenuEntry(Label(type));
				entry.Selected += (sender, e) =>
				{
					_document.SetAllowed(type, !_document.IsAllowed(type));
					entry.Text = Label(type);
				};
				MenuEntries.Add(entry);
			}
			_back = new MenuEntry(Strings.Common_Back);
			_back.Selected += OnCancel;
			MenuEntries.Add(_back);
		}

		// Two spaces are about as wide as the x, so the name hardly moves.
		private string Label(string type) => (_document.IsAllowed(type) ? "[x] " : "[  ] ") + DisplayNames.Unit(type);

		/// <summary>Leaves the screen, whether by "Back" or by Escape, once at least one unit is allowed.</summary>
		protected override void OnCancel(PlayerIndex playerIndex)
		{
			if (_document.AllowsAnyUnit)
				base.OnCancel(playerIndex);
			else
				ScreenManager.AddScreen(new MessageBoxScreen(Strings.MapCheck_NoUnitAllowed, false), playerIndex);
		}

		protected override void OnChangeEntry(int entryIndex, int step)
		{
			if (_layout != null && entryIndex < _types.Length)
				SelectEntry(_layout.Beside(entryIndex, step));
		}

		/// <summary>Puts the units in columns, and "Back" below them.</summary>
		protected override void UpdateMenuEntryLocations()
		{
			var viewport = ScreenManager.GraphicsDevice.Viewport;
			var font = ScreenManager.Font;
			var area = new Rectangle(SideMargin, Top, viewport.Width - 2 * SideMargin, viewport.Height - Top - 2 * font.LineSpacing);
			var units = MenuEntries.Take(_types.Length).ToList();
			_layout = new ChecklistLayout(area, units.Max(e => font.MeasureString(e.Text).X), font.LineSpacing, units.Count);

			// Slides in and out like the other menus.
			var transitionOffset = (float)Math.Pow(TransitionPosition, 2);
			var slide = new Vector2(ScreenState == ScreenState.TransitionOn ? -transitionOffset * 256 : transitionOffset * 512, 0);
			for (var i = 0; i < units.Count; ++i)
			{
				units[i].Scale = _layout.Scale;
				units[i].Position = _layout.Positions[i] + slide;
			}
			_back.Position = new Vector2((viewport.Width - _back.GetWidth(this)) / 2, viewport.Height - font.LineSpacing) + slide;
		}
	}
}
