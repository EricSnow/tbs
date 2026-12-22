using System;
using System.IO;
using Microsoft.Extensions.Logging;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.UI.Input;
using TBS.UI.Rendering;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>
	/// Makes a new skin with a copy of every picture of the game (#139): type its name,
	/// then Create.
	/// </summary>
	internal class NewSkinScreen : MenuScreen
	{
		private readonly TbsGame _game;
		private readonly MenuEntry _nameEntry;
		private string _name = Strings.NewSkin_DefaultName;

		/// <param name="game">The game, whose pictures are copied.</param>
		public NewSkinScreen(TbsGame game)
			: base(Strings.NewSkin_Title)
		{
			_game = game;

			_nameEntry = new MenuEntry(string.Empty);
			var create = new MenuEntry(Strings.CreateMap_Create);
			var back = new MenuEntry(Strings.Common_Back);

			_nameEntry.Focus += (sender, e) => StartTyping();
			_nameEntry.Unfocus += (sender, e) => KeyboardTracker.Get().GetText = false;
			create.Selected += (sender, e) => Create(e.PlayerIndex);
			back.Selected += OnCancel;

			AddMenuEntry(_nameEntry);
			AddMenuEntry(create);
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

		private void Create(PlayerIndex playerIndex)
		{
			var name = _name.Trim();
			if (!SkinStore.IsValidName(name))
			{
				ScreenManager.AddScreen(new MessageBoxScreen(Strings.SaveGame_InvalidName, false), playerIndex);
				return;
			}
			if (_game.Skins.Exists(name))
			{
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.NewSkin_AlreadyExists, name), false), playerIndex);
				return;
			}

			try
			{
				_game.Skins.CreateFromDefault(name, _game.Pictures);
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
			{
				Logging.CreateLogger<NewSkinScreen>().LogWarning(ex, "The skin {Skin} couldn't be created", name);
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.Error_CreateSkin, ex.Message), false), playerIndex);
				return;
			}

			KeyboardTracker.Get().GetText = false;
			ExitScreen();
			ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.NewSkin_Created, name), false), playerIndex);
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
