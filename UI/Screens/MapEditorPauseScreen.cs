using TBS.Core.Localization;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>The map editor's menu (Esc): resume, save, rename, players, allowed units, resize, quit.</summary>
	internal class MapEditorPauseScreen : MenuScreen
	{
		private readonly MapEditorScreen _editor;

		public MapEditorPauseScreen(MapEditorScreen editor)
			: base(Strings.EditorMenu_Title)
		{
			_editor = editor;

			var resume = new MenuEntry(Strings.EditorMenu_Resume);
			var save = new MenuEntry(Strings.EditorMenu_Save);
			var rename = new MenuEntry(Strings.EditorMenu_Rename);
			var players = new MenuEntry(Strings.EditorMenu_Players);
			var units = new MenuEntry(Strings.EditorMenu_AllowedUnits);
			var resize = new MenuEntry(Strings.EditorMenu_Resize);
			var quit = new MenuEntry(Strings.EditorMenu_Quit);

			resume.Selected += OnCancel;
			save.Selected += (sender, e) => _editor.Save(e.PlayerIndex);
			rename.Selected += (sender, e) => ScreenManager.AddScreen(new MapRenameScreen(_editor), e.PlayerIndex);
			players.Selected += (sender, e) => ScreenManager.AddScreen(new MapPlayersScreen(_editor), e.PlayerIndex);
			units.Selected += (sender, e) => ScreenManager.AddScreen(new MapUnitsScreen(_editor), e.PlayerIndex);
			resize.Selected += (sender, e) => ScreenManager.AddScreen(new MapResizeScreen(_editor), e.PlayerIndex);
			quit.Selected += (sender, e) => _editor.Quit(e.PlayerIndex);

			MenuEntries.Add(resume);
			MenuEntries.Add(save);
			MenuEntries.Add(rename);
			MenuEntries.Add(players);
			MenuEntries.Add(units);
			MenuEntries.Add(resize);
			MenuEntries.Add(quit);
		}
	}
}
