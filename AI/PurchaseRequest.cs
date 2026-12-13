using System;
using System.Collections.Generic;
using System.Linq;

namespace TBS.AI
{
	/// <summary>
	/// Everything <see cref="PurchaseDecision"/> needs to choose the AI's next
	/// purchase this turn, and the building type to make it at.
	/// </summary>
	public sealed class PurchaseRequest
	{
		/// <param name="money">The AI's money.</param>
		/// <param name="freeBuildings">Types of the AI's free production buildings, one entry per building (two free factories are "Factory" twice).</param>
		/// <param name="options">The units the game has, with the building that makes each.</param>
		/// <param name="own">The AI's units.</param>
		/// <param name="enemyPlayers">Each enemy player's units, one entry per player.</param>
		/// <param name="enemyCanCapture">Whether any enemy unit can capture buildings (and so the AI's headquarters).</param>
		/// <param name="captureUnits">How many units the AI has that can capture, those aboard carriers included.</param>
		/// <param name="capturableBuildings">How many buildings on the map aren't the AI's (neutral or other players').</param>
		/// <param name="boughtCaptureUnitRecently">Whether the AI bought a unit that can capture this turn or on its previous turn.</param>
		/// <param name="boughtThisTurn">The units the AI already bought this turn (they are in <paramref name="own"/> too).</param>
		public PurchaseRequest(int money, IEnumerable<string> freeBuildings, IEnumerable<UnitOption> options,
			UnitCounts own, IEnumerable<UnitCounts> enemyPlayers, bool enemyCanCapture,
			int captureUnits = 0, int capturableBuildings = 0, bool boughtCaptureUnitRecently = false,
			UnitCounts boughtThisTurn = null)
		{
			if (money < 0)
				throw new ArgumentOutOfRangeException(nameof(money));
			if (captureUnits < 0)
				throw new ArgumentOutOfRangeException(nameof(captureUnits));
			if (capturableBuildings < 0)
				throw new ArgumentOutOfRangeException(nameof(capturableBuildings));
			Money = money;
			FreeBuildings = (freeBuildings ?? throw new ArgumentNullException(nameof(freeBuildings))).ToList();
			Options = (options ?? throw new ArgumentNullException(nameof(options))).ToList();
			Own = own ?? throw new ArgumentNullException(nameof(own));
			Enemies = UnitCounts.MostOfEach(enemyPlayers ?? throw new ArgumentNullException(nameof(enemyPlayers)));
			EnemyCanCapture = enemyCanCapture;
			CaptureUnits = captureUnits;
			CapturableBuildings = capturableBuildings;
			BoughtCaptureUnitRecently = boughtCaptureUnitRecently;
			BoughtThisTurn = boughtThisTurn ?? UnitCounts.None;
		}

		/// <summary>Money the player can spend.</summary>
		public int Money { get; }
		internal IReadOnlyList<string> FreeBuildings { get; }
		/// <summary>Every unit type the player could buy, at any building.</summary>
		public IReadOnlyList<UnitOption> Options { get; }
		internal UnitCounts Own { get; }
		/// <summary>
		/// The strongest enemy in each grouping: the most land, sea and air units any
		/// one enemy player has (#97), not all enemies added up.
		/// </summary>
		internal UnitCounts Enemies { get; }
		internal bool EnemyCanCapture { get; }
		internal int CaptureUnits { get; }
		internal int CapturableBuildings { get; }
		internal bool BoughtCaptureUnitRecently { get; }
		internal UnitCounts BoughtThisTurn { get; }

		/// <summary>Units a free building makes that the AI can afford.</summary>
		internal IEnumerable<UnitOption> Affordable => Options.Where(o => FreeBuildings.Contains(o.Building) && o.Price <= Money);

		/// <summary>How many free buildings make at least one unit of <paramref name="category"/>.</summary>
		internal int FreeBuildingsFor(UnitCategory category) =>
			FreeBuildings.Count(building => Options.Any(o => o.Building == building && o.Category == category));

		/// <summary>The price of the most expensive unit the AI's free buildings make, or null when they make none.</summary>
		internal int? MostExpensiveAvailable
		{
			get
			{
				var prices = Options.Where(o => FreeBuildings.Contains(o.Building)).Select(o => o.Price).ToList();
				return prices.Count == 0 ? (int?)null : prices.Max();
			}
		}
	}
}
