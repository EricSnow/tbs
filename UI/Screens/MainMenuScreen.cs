using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
    internal class MainMenuScreen : MenuScreen
    {
        public MainMenuScreen()
            : base(Strings.MainMenu_Title)
        {
			// Create our menu entries.
			var playGameMenuEntry = new MenuEntry(Strings.MainMenu_PlayGame);
			var mapEditorMenuEntry = new MenuEntry(Strings.MainMenu_MapEditor);
            var optionsMenuEntry = new MenuEntry(Strings.MainMenu_Options);
            var exitMenuEntry = new MenuEntry(Strings.MainMenu_Exit);

			// Hook up menu event handlers.
			playGameMenuEntry.Selected += PlayGameMenuEntrySelected;
			mapEditorMenuEntry.Selected += MapEditorMenuEntrySelected;
            optionsMenuEntry.Selected += OptionsMenuEntrySelected;
            exitMenuEntry.Selected += OnCancel;

			// Add entries to the menu.
			MenuEntries.Add(playGameMenuEntry);
			MenuEntries.Add(mapEditorMenuEntry);
            MenuEntries.Add(optionsMenuEntry);
            MenuEntries.Add(exitMenuEntry);
        }

		void PlayGameMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			ScreenManager.AddScreen(new GameSelectScreen(Logging), e.PlayerIndex);
		}

		void MapEditorMenuEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			ScreenManager.AddScreen(new MapEditorMenuScreen(), e.PlayerIndex);
		}

        void OptionsMenuEntrySelected(object sender, PlayerIndexEventArgs e)
        {
            ScreenManager.AddScreen(new OptionsMenuScreen((TbsGame)ScreenManager.Game), e.PlayerIndex);
        }

        protected override void OnCancel(PlayerIndex playerIndex)
        {
            var message = Strings.MainMenu_ConfirmExit;

            var confirmExitMessageBox = new MessageBoxScreen(message);

            confirmExitMessageBox.Accepted += ConfirmExitMessageBoxAccepted;

            ScreenManager.AddScreen(confirmExitMessageBox, playerIndex);
        }

        void ConfirmExitMessageBoxAccepted(object sender, PlayerIndexEventArgs e)
        {
            ScreenManager.Game.Exit();
        }
    }
}
