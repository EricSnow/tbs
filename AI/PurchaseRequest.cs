using System;
using System.Collections.Generic;
using System.Linq;
using TBS.Core.Maps;

namespace TBS.AI
{
	/// <summary>
	/// Everything <see cref="PurchaseDecision"/> needs to choose a unit to buy at
	/// one of the AI's free production buildings.
	/// </summary>
	public sealed class PurchaseRequest
	{
		/// <param name="money">The AI's money.</param>
		/// <param name="building">The free building to buy at (Factory, Port, Airport...).</param>
		/// <param name="freeBuildings">Types of all the AI's free production buildings this turn, for "the most expensive unit available".</param>
		/// <param name="options">The units the game has, with the building that makes each.</param>
		/// <param name="own">The AI's units.</param>
		/// <param name="enemies">All its enemies' units together.</param>
		/// <param name="enemyCanCapture">Whether any enemy unit can capture buildings (and so the AI's headquarters).</param>
		public PurchaseRequest(int money, string building, IEnumerable<string> freeBuildings, IEnumerable<UnitOption> options,
			UnitCounts own, UnitCounts enemies, bool enemyCanCapture)
		{
			if (money < 0)
				throw new ArgumentOutOfRangeException(nameof(money));
			Money = money;
			Building = building ?? throw new ArgumentNullException(nameof(building));
			FreeBuildings = (freeBuildings ?? throw new ArgumentNullException(nameof(freeBuildings))).Distinct().ToList();
			Options = (options ?? throw new ArgumentNullException(nameof(options))).ToList();
			Own = own ?? throw new ArgumentNullException(nameof(own));
			Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
			EnemyCanCapture = enemyCanCapture;
		}

		public int Money { get; }
		public string Building { get; }
		public IReadOnlyList<string> FreeBuildings { get; }
		public IReadOnlyList<UnitOption> Options { get; }
		public UnitCounts Own { get; }
		public UnitCounts Enemies { get; }
		public bool EnemyCanCapture { get; }

		/// <summary>Units that <see cref="Building"/> makes and the AI can afford.</summary>
		public IEnumerable<UnitOption> Affordable => Options.Where(o => o.Building == Building && o.Price <= Money);

		/// <summary>
		/// The price of the most expensive unit any of the AI's free buildings can
		/// make, or null when they make nothing.
		/// </summary>
		public int? MostExpensiveAvailable
		{
			get
			{
				var prices = Options.Where(o => FreeBuildings.Contains(o.Building)).Select(o => o.Price).ToList();
				return prices.Count == 0 ? (int?)null : prices.Max();
			}
		}
	}
}
