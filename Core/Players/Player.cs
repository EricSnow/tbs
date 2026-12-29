using System;
using System.Collections.Generic;
using System.Linq;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Core.Players
{
	/// <summary>A player controlled by a person. See also <see cref="PlayerAI"/>.</summary>
	public class Player
	{
		/// <summary>Player number, starting at 1, in turn order.</summary>
		public int Number { get; private protected set; }
		internal bool IsAI { get; private protected set; }
		/// <summary>Colour, starting at 1, which picks the unit and building sprites.</summary>
		public int Version { get; private protected set; }
		/// <summary>The team the player is on (#127); <see cref="Team.None"/> unless one was chosen.</summary>
		public Team Team { get; set; }
		/// <summary>Money to spend on units.</summary>
		public int Money { get; set; }
		internal Building Headquarter { get; set; }
		/// <summary>Buildings the player owns.</summary>
		public List<Building> Buildings { get; private protected set; }
		/// <summary>Units the player has.</summary>
		public List<Unit> Units { get; private protected set; }

		/// <summary>
		/// Whether the player has lost: their HQ was captured, or they have no units
		/// and no way to build more (see <see cref="GetEliminationReason"/>).
		/// </summary>
		internal bool Defeated { get; private set; }

		/// <summary>
		/// Describes how the player was defeated, for the game over message.
		/// </summary>
		internal string DefeatReason { get; private set; }

		/// <summary>Creates a player with a number, a colour and starting money.</summary>
		public Player(int number, int version, int money = 0)
		{
			Number = number;
			IsAI = false;
			Version = version;
			Money = money;
			Buildings = new List<Building>();
			Units = new List<Unit>();
		}

		/// <summary>
		/// Whether another player is on this player's side (#127): the player themselves, or
		/// one on the same team. Everyone else is an enemy. Nobody (null, the owner of a
		/// neutral building) is on no side.
		/// </summary>
		internal bool IsFriendOf(Player other) =>
			other == this || other != null && Team != Team.None && other.Team == Team;

		/// <summary>
		/// Money earned at the start of each of the player's turns.
		/// </summary>
		internal int Income
		{
			get { return Math.Min(Buildings.Count * 1000, 99000); }
		}

		/// <summary>
		/// Why the player is out of the game, or null if they can still fight.
		/// A player with no units stays in the game while they own a building that
		/// produces units (Factory, Port or Airport) and either can afford one of its
		/// units now or has an income to save up for one.
		/// </summary>
		/// <param name="catalog">The unit types of the game, for what the buildings make and what it costs.</param>
		internal string GetEliminationReason(UnitCatalog catalog)
		{
			if (Units.Count > 0)
				return null;

			var prices = Buildings.SelectMany(b => catalog.GetPrices(b.Type).Values).ToList();
			if (prices.Count == 0)
				return string.Format(Strings.Defeat_NoFactory, Number);
			if (Money < prices.Min() && Income <= 0)
				return string.Format(Strings.Defeat_CannotAfford, Number);
			return null;
		}

		internal void Defeat(string reason)
		{
			if (Defeated)
				return;
			Defeated = true;
			DefeatReason = reason;
		}

		/// <summary>
		/// Puts the player back as they were earlier in the turn (#224), with nothing to their
		/// name: their buildings and units come back with their own Restore.
		/// </summary>
		internal void Restore(int money, bool defeated, string defeatReason)
		{
			Money = money;
			Defeated = defeated;
			DefeatReason = defeatReason;
			Buildings.Clear();
			Units.Clear();
		}

		internal void NextTurn()
		{
			Money += Income;
			foreach (var t in Units)
			{
				t.Moved = false;
				t.Defending = false;
			}
		}
	}
}
