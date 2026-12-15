using TBS.Core.Localization;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	internal class MapEditorMenuScreen : MenuScreen
	{
		public MapEditorMenuScreen()
			: base(Strings.MapEditor_Title)
		{
			// Create our menu entries.
			var load = new MenuEntry(Strings.MapEditor_LoadMap);
			var create = new MenuEntry(Strings.MapEditor_NewMap);
			var back = new MenuEntry(Strings.Common_Back);

			// Hook up menu event handlers.
			load.Selected += LoadMenuEntrySelected;
			create.Selected += CreateMenuEntrySelected;
			back.Selected += OnCancel;

			// Add entries to the menu.
			MenuEntries.Add(load);
			MenuEntries.Add(create);
			MenuEntries.Add(back);
		}

		private void LoadMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			ScreenManager.AddScreen(new MapEditorLoadScreen(Logging), e.PlayerIndex);
		}
		private void CreateMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			ScreenManager.AddScreen(new MapEditorCreateScreen(), e.PlayerIndex);
		}
	}
}
