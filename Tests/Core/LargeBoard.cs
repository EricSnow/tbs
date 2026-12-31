using TBS.Core.Maps;
using TBS.Core.Players;

namespace TBS.Tests.Core
{
	/// <summary>A large board full of units, for the performance tests.</summary>
	internal static class LargeBoard
	{
		public const int Size = 60;

		/// <summary>
		/// Mixed terrain with a river, neutral cities to capture, both headquarters, and
		/// 10 rows of units a side facing each other across the middle.
		/// </summary>
		public static Board Create(Player human, Player ai, int unitsPerRow, string[] unitTypes)
		{
			var board = new Board(Size, Size, human, ai);
			for (var y = 0; y < Size; ++y)
				for (var x = 0; x < Size; ++x)
				{
					if (x == Size / 2)
						board.Set(x, y, y % 10 == 0 ? "BridgeRiver" : "River");
					else if ((x * 7 + y * 13) % 11 == 0)
						board.Set(x, y, "Wood");
					else if ((x * 5 + y * 3) % 17 == 0)
						board.Set(x, y, "Mountain");
				}

			board.AddBuilding(BuildingType.Headquarter, human, 2, Size / 2);
			board.AddBuilding(BuildingType.Headquarter, ai, Size - 3, Size / 2);
			for (var y = 5; y < Size; y += 10)
				for (var x = 10; x < Size; x += 10)
					board.AddBuilding(BuildingType.City, null, x, y);

			var n = 0;
			for (var y = 3; y < Size - 2; y += 6)
				for (var i = 0; i < unitsPerRow; ++i, ++n)
				{
					AddUnit(board, unitTypes[n % unitTypes.Length], human, Size / 2 - 6 + i, y);
					AddUnit(board, unitTypes[(n + 2) % unitTypes.Length], ai, Size / 2 + 2 + i, y);
				}
			return board;
		}

		private static void AddUnit(Board board, string type, Player player, int x, int y)
		{
			board.Set(x, y, "Plains");
			board.AddUnit(type, player, x, y);
		}
	}
}
