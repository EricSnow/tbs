using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>
	/// Resizes the map. Enter or Right raises a size, Left lowers it; Apply resizes,
	/// asking first if buildings or units would be removed.
	/// </summary>
	internal class MapResizeScreen : MenuScreen
	{
		private readonly MapEditorScreen _editor;
		private readonly MenuEntry _width, _height;
		private int _newWidth, _newHeight;

		public MapResizeScreen(MapEditorScreen editor)
			: base(Strings.Resize_Title)
		{
			_editor = editor;
			_newWidth = editor.Document.Width;
			_newHeight = editor.Document.Height;

			_width = new MenuEntry(string.Empty);
			_height = new MenuEntry(string.Empty);
			var apply = new MenuEntry(Strings.Resize_Apply);
			var back = new MenuEntry(Strings.Common_Back);

			_width.Selected += (sender, e) => OnChangeEntry(0, 1);
			_height.Selected += (sender, e) => OnChangeEntry(1, 1);
			apply.Selected += (sender, e) => Apply(e.PlayerIndex);
			back.Selected += OnCancel;

			MenuEntries.Add(_width);
			MenuEntries.Add(_height);
			MenuEntries.Add(apply);
			MenuEntries.Add(back);
			SetMenuEntryText();
		}

		protected override void OnChangeEntry(int entryIndex, int step)
		{
			if (entryIndex == 0)
				_newWidth = Cycle.Step(_newWidth, step, MapDocument.MinSize, MapDocument.MaxWidth);
			else if (entryIndex == 1)
				_newHeight = Cycle.Step(_newHeight, step, MapDocument.MinSize, MapDocument.MaxHeight);
			SetMenuEntryText();
		}

		private void Apply(PlayerIndex playerIndex)
		{
			var (units, buildings) = _editor.Document.RemovedByResize(_newWidth, _newHeight);
			if (units == 0 && buildings == 0)
			{
				Resize();
				return;
			}

			var confirm = new MessageBoxScreen(string.Format(Strings.Resize_ConfirmRemove, units, buildings));
			confirm.Accepted += (sender, e) => Resize();
			ScreenManager.AddScreen(confirm, playerIndex);
		}

		private void Resize()
		{
			if (_editor.Document.Resize(_newWidth, _newHeight))
				_editor.DocumentChanged();
			ExitScreen();
		}

		private void SetMenuEntryText()
		{
			_width.Text = string.Format(Strings.CreateMap_Width, _newWidth);
			_height.Text = string.Format(Strings.CreateMap_Height, _newHeight);
		}
	}
}
