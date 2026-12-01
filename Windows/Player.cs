using System;
using System.Collections.Generic;

namespace TBS
{
	class Player
	{
		public int Number { get; protected set; }
		public bool IsAI { get; protected set; }
		public int Version { get; protected set; }
		public int Money { get; set; }
		public Building Headquarter { get; set; }
		public List<Building> Buildings { get; protected set; }
		public List<Unit> Units { get; protected set; }

		/// <summary>
		/// Whether the player has lost: their HQ was captured or their last unit was destroyed.
		/// </summary>
		public bool Defeated { get; private set; }

		/// <summary>
		/// Describes how the player was defeated, for the game over message.
		/// </summary>
		public string DefeatReason { get; private set; }

		public Player(int number, int version, int money = 0)
		{
			Number = number;
			IsAI = false;
			Version = version;
			Money = money;
			Buildings = new List<Building>();
			Units = new List<Unit>();
		}

		public void Defeat(string reason)
		{
			if (Defeated)
				return;
			Defeated = true;
			DefeatReason = reason;
		}

		public void NextTurn()
		{
			Money += Math.Min(Buildings.Count * 1000, 99000);
			foreach (var t in Units)
				t.Moved = false;
		}
	}
}
