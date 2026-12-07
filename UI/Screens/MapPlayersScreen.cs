using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.UI.ScreenManagement;

namespace TBS.UI.Screens
{
	/// <summary>
	/// The map's players: how many (1 to 4) and each one's colour. Enter or Right
	/// moves to the next value, Left to the previous one.
	/// </summary>
	internal class MapPlayersScreen : MenuScreen
	{
		private readonly MapEditorScreen _editor;
		private readonly MenuEntry _count;
		private readonly MenuEntry[] _colours = new MenuEntry[MapDocument.MaxPlayers];

		public MapPlayersScreen(MapEditorScreen editor)
			: base(Strings.Players_Title)
		{
			_editor = editor;

			_count = new MenuEntry(string.Empty);
			_count.Selected += (sender, e) => ChangeCount(1, e.PlayerIndex);
			MenuEntries.Add(_count);
			for (var i = 0; i < _colours.Length; ++i)
			{
				var player = i + 1;
				_colours[i] = new MenuEntry(string.Empty);
				_colours[i].Selected += (sender, e) => ChangeColour(player, 1);
				MenuEntries.Add(_colours[i]);
			}
			var back = new MenuEntry(Strings.Common_Back);
			back.Selected += OnCancel;
			MenuEntries.Add(back);

			SetMenuEntryText();
		}

		private MapDocument Document => _editor.Document;

		protected override void OnChangeEntry(int entryIndex, int step)
		{
			if (entryIndex == 0)
				ChangeCount(step, ControllingPlayer ?? PlayerIndex.One);
			else if (entryIndex <= MapDocument.MaxPlayers)
				ChangeColour(entryIndex, step);
		}

		private void ChangeCount(int step, PlayerIndex playerIndex)
		{
			var count = Cycle.Step(Document.PlayerCount, step, 1, MapDocument.MaxPlayers);
			var (units, buildings) = Document.RemovedWithPlayerCount(count);
			if (units == 0 && buildings == 0)
			{
				SetCount(count);
				return;
			}

			// Removing players removes things: ask first.
			var confirm = new MessageBoxScreen(string.Format(Strings.Players_ConfirmRemove, units, buildings));
			confirm.Accepted += (sender, e) => SetCount(count);
			ScreenManager.AddScreen(confirm, playerIndex);
		}

		private void SetCount(int count)
		{
			if (Document.SetPlayerCount(count))
				_editor.DocumentChanged();
			SetMenuEntryText();
		}

		private void ChangeColour(int player, int step)
		{
			if (player > Document.PlayerCount)
				return;
			var colour = Cycle.Step(Document.PlayerColours[player - 1], step, 1, MapDocument.ColourCount);
			if (Document.SetPlayerColour(player, colour))
				_editor.DocumentChanged();
			SetMenuEntryText();
		}

		private void SetMenuEntryText()
		{
			_count.Text = string.Format(Strings.Players_Count, Document.PlayerCount);
			for (var i = 0; i < _colours.Length; ++i)
				_colours[i].Text = i < Document.PlayerCount
					? string.Format(Strings.Players_Colour, i + 1, ColourName(Document.PlayerColours[i]))
					: string.Format(Strings.Players_Unused, i + 1);
		}

		internal static string ColourName(int colour)
		{
			switch (colour)
			{
				case 1: return Strings.Colour_Red;
				case 2: return Strings.Colour_Blue;
				case 3: return Strings.Colour_Yellow;
				case 4: return Strings.Colour_Green;
				default: return Strings.Colour_Grey;
			}
		}
	}
}
