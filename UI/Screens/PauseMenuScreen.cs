using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Session;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
    /// <summary>
    /// The pause menu comes up over the top of the game,
    /// giving the player options to resume, save or quit.
    /// </summary>
    internal class PauseMenuScreen : MenuScreen
    {
        private readonly GameSession _session;
        private readonly Terrain[] _terrainTypes;

        #region Initialization


        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="session">The paused game, to save it.</param>
        /// <param name="terrainTypes">The terrain table the game uses.</param>
        public PauseMenuScreen(GameSession session, Terrain[] terrainTypes)
            : base(Strings.Pause_Title)
        {
            _session = session;
            _terrainTypes = terrainTypes;

            // Create our menu entries.
            var resumeGameMenuEntry = new MenuEntry(Strings.Pause_Resume);
            var quitGameMenuEntry = new MenuEntry(Strings.Pause_Quit);
            
            // Hook up menu event handlers.
            resumeGameMenuEntry.Selected += OnCancel;
            quitGameMenuEntry.Selected += QuitGameMenuEntrySelected;

            // Add entries to the menu.
            MenuEntries.Add(resumeGameMenuEntry);
            // Not offered while an AI plays or once the game is over (#95).
            if (session.CanSave)
            {
                var saveGameMenuEntry = new MenuEntry(Strings.SaveGame_Title);
                saveGameMenuEntry.Selected += SaveGameMenuEntrySelected;
                MenuEntries.Add(saveGameMenuEntry);
            }
            MenuEntries.Add(quitGameMenuEntry);
        }


        #endregion

        #region Handle Input


        void SaveGameMenuEntrySelected(object sender, PlayerIndexEventArgs e)
        {
            ScreenManager.AddScreen(new SaveGameScreen(_session, _terrainTypes), ControllingPlayer);
        }


        /// <summary>
        /// Event handler for when the Quit Game menu entry is selected.
        /// </summary>
        void QuitGameMenuEntrySelected(object sender, PlayerIndexEventArgs e)
        {
            var message = Strings.Pause_ConfirmQuit;

            var confirmQuitMessageBox = new MessageBoxScreen(message);

            confirmQuitMessageBox.Accepted += ConfirmQuitMessageBoxAccepted;

            ScreenManager.AddScreen(confirmQuitMessageBox, ControllingPlayer);
        }


        /// <summary>
        /// Event handler for when the user selects ok on the "are you sure
        /// you want to quit" message box. This uses the loading screen to
        /// transition from the game back to the main menu screen.
        /// </summary>
        void ConfirmQuitMessageBoxAccepted(object sender, PlayerIndexEventArgs e)
        {
            LoadingScreen.Load(ScreenManager, false, null, new BackgroundScreen(),
                                                           new MainMenuScreen());
        }


        #endregion
    }
}
