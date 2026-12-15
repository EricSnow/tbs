using Microsoft.Extensions.Logging;
using Microsoft.Xna.Framework;
using TBS.Core;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.UI.Input;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>
	/// Renames the map: type the new name, then Rename. The name is both the title
	/// and the file name; the file is renamed when the map is saved.
	/// </summary>
	internal class MapRenameScreen : MenuScreen
	{
		private readonly MapEditorScreen _editor;
		private readonly MenuEntry _name;
		private string _newName;

		public MapRenameScreen(MapEditorScreen editor)
			: base(Strings.Rename_Title)
		{
			_editor = editor;
			_newName = editor.Document.Name;

			_name = new MenuEntry(string.Empty);
			var apply = new MenuEntry(Strings.Rename_Apply);
			var back = new MenuEntry(Strings.Common_Back);

			_name.Focus += (sender, e) => StartTyping();
			_name.Unfocus += (sender, e) => KeyboardTracker.Get().GetText = false;
			apply.Selected += (sender, e) => Apply(e.PlayerIndex);
			back.Selected += OnCancel;

			AddMenuEntry(_name);
			AddMenuEntry(apply);
			AddMenuEntry(back);
			SetMenuEntryText();
		}

		private void StartTyping()
		{
			var keyboard = KeyboardTracker.Get();
			keyboard.GetText = true;
			keyboard.Text = _newName;
			keyboard.TextEntered = (sender, e) => SetMenuEntryText();
		}

		private void Apply(PlayerIndex playerIndex)
		{
			var name = _newName.Trim();
			if (!GamePaths.IsValidMapName(name))
			{
				ScreenManager.AddScreen(new MessageBoxScreen(Strings.CreateMap_InvalidName, false), playerIndex);
				return;
			}
			if (new MapStore(Logging.CreateLogger<MapStore>()).IsTakenByAnotherMap(name, _editor.SavedName))
			{
				ScreenManager.AddScreen(new MessageBoxScreen(string.Format(Strings.CreateMap_AlreadyExists, name), false), playerIndex);
				return;
			}

			_editor.Document.Rename(name);
			KeyboardTracker.Get().GetText = false;
			ExitScreen();
		}

		protected override void OnCancel(PlayerIndex playerIndex)
		{
			KeyboardTracker.Get().GetText = false;
			base.OnCancel(playerIndex);
		}

		private void SetMenuEntryText()
		{
			if (KeyboardTracker.Get().GetText)
				_newName = KeyboardTracker.Get().Text;
			_name.Text = string.Format(Strings.CreateMap_Name, _newName);
		}
	}
}
