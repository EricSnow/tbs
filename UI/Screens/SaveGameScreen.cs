using System;
using System.IO;
using Microsoft.Extensions.Logging;
using Microsoft.Xna.Framework;
using TBS.Core;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Saves;
using TBS.Core.Session;
using TBS.UI.Input;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>
	/// Saves the game being played (#95): change the suggested name if wanted, then Save.
	/// </summary>
	internal class SaveGameScreen : MenuScreen
	{
		private readonly GameSession _session;
		private readonly Terrain[] _terrainTypes;
		private readonly MenuEntry _nameEntry;
		private string _name;

		/// <param name="session">The game, which must allow saving (see <see cref="GameSession.CanSave"/>).</param>
		/// <param name="terrainTypes">The terrain table the game uses.</param>
		public SaveGameScreen(GameSession session, Terrain[] terrainTypes)
			: base(Strings.SaveGame_Title)
		{
			_session = session;
			_terrainTypes = terrainTypes;
			_name = SaveStore.SuggestName(session);

			_nameEntry = new MenuEntry(string.Empty);
			var save = new MenuEntry(Strings.SaveGame_Save);
			var back = new MenuEntry(Strings.Common_Back);

			_nameEntry.Focus += (sender, e) => StartTyping();
			_nameEntry.Unfocus += (sender, e) => KeyboardTracker.Get().GetText = false;
			save.Selected += SaveEntrySelected;
			back.Selected += OnCancel;

			AddMenuEntry(_nameEntry);
			AddMenuEntry(save);
			AddMenuEntry(back);
			SetMenuEntryText();
		}

		private void StartTyping()
		{
			var keyboard = KeyboardTracker.Get();
			keyboard.GetText = true;
			keyboard.Text = _name;
			keyboard.TextEntered = (sender, e) => SetMenuEntryText();
		}

		private void SaveEntrySelected(object sender, PlayerIndexEventArgs e)
		{
			var name = _name.Trim();
			if (!GamePaths.IsValidMapName(name))
			{
				ScreenManager.AddScreen(new MessageBoxScreen(Strings.SaveGame_InvalidName, false), e.PlayerIndex);
				return;
			}
			if (Autosave.IsReservedName(name))
			{
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.SaveGame_ReservedName, Autosave.Name), false), e.PlayerIndex);
				return;
			}

			var store = new SaveStore(Logging.CreateLogger<SaveStore>());
			if (!store.Exists(name))
			{
				Save(store, name, e.PlayerIndex);
				return;
			}
			var confirm = new MessageBoxScreen(string.Format(Strings.SaveGame_ConfirmReplace, name));
			confirm.Accepted += (box, accepted) => Save(store, name, accepted.PlayerIndex);
			ScreenManager.AddScreen(confirm, e.PlayerIndex);
		}

		private void Save(SaveStore store, string name, PlayerIndex playerIndex)
		{
			try
			{
				store.Save(name, _session, _terrainTypes);
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
			{
				Logging.CreateLogger<SaveGameScreen>().LogWarning(ex, "The game couldn't be saved as {Name}", name);
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Error_SaveGame, ex.Message), false), playerIndex);
				return;
			}

			KeyboardTracker.Get().GetText = false;
			ExitScreen();
			ScreenManager.AddScreen(new MessageBoxScreen(Strings.SaveGame_Saved, false), playerIndex);
		}

		protected override void OnCancel(PlayerIndex playerIndex)
		{
			KeyboardTracker.Get().GetText = false;
			base.OnCancel(playerIndex);
		}

		private void SetMenuEntryText()
		{
			if (KeyboardTracker.Get().GetText)
				_name = KeyboardTracker.Get().Text;
			_nameEntry.Text = string.Format(Strings.CreateMap_Name, _name);
		}
	}
}
