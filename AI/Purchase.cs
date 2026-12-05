using System;
using System.Collections.Generic;
using System.Linq;

namespace TBS.AI
{
	/// <summary>Where a unit fights, which decides the building that makes it.</summary>
	public enum UnitCategory
	{
		/// <summary>Made at a factory.</summary>
		Land,

		/// <summary>Made at a port.</summary>
		Sea,

		/// <summary>Made at an airport.</summary>
		Air,
	}

	/// <summary>What kind of unit the AI wants to buy.</summary>
	public enum PurchasePriority
	{
		None,
		Any,
		Land,
		Sea,
		Air,
	}

	/// <summary>A unit the AI could buy.</summary>
	/// <param name="Type">Unit type, as named in the game's unit data.</param>
	/// <param name="Category">Land, sea or air.</param>
	/// <param name="Price">What it costs.</param>
	/// <param name="Building">The building type that makes it.</param>
	/// <remarks>
	/// <see cref="Attack"/>, <see cref="Toughness"/> and <see cref="Movement"/> only
	/// break ties between units of the same price; they default to 0.
	/// </remarks>
	public sealed record UnitOption(string Type, UnitCategory Category, int Price, string Building)
	{
		/// <summary>How hard the unit hits, on average (higher is stronger).</summary>
		public double Attack { get; init; }

		/// <summary>How many hits the unit can take, on average (higher is tougher).</summary>
		public double Toughness { get; init; }

		/// <summary>How far the unit moves each turn.</summary>
		public int Movement { get; init; }

		/// <summary>Whether this unit belongs to a priority (Any matches every unit, None none).</summary>
		public bool Matches(PurchasePriority priority) =>
			priority == PurchasePriority.Any
			|| (priority == PurchasePriority.Land && Category == UnitCategory.Land)
			|| (priority == PurchasePriority.Sea && Category == UnitCategory.Sea)
			|| (priority == PurchasePriority.Air && Category == UnitCategory.Air);
	}

	/// <summary>How many units someone has, by category.</summary>
	public sealed record UnitCounts(int Land, int Sea, int Air)
	{
		public static readonly UnitCounts None = new UnitCounts(0, 0, 0);

		public int Total => Land + Sea + Air;

		/// <summary>Counts units by their category.</summary>
		public static UnitCounts Of(IEnumerable<UnitCategory> units)
		{
			var list = units.ToList();
			return new UnitCounts(
				list.Count(c => c == UnitCategory.Land),
				list.Count(c => c == UnitCategory.Sea),
				list.Count(c => c == UnitCategory.Air));
		}
	}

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

	/// <summary>What <see cref="PurchaseDecision"/> decided: a unit to buy, or nothing.</summary>
	public sealed class PurchaseResponse : DecisionResponse
	{
		private PurchaseResponse(bool hasAction, string reason, PurchasePriority priority, UnitOption unit)
			: base(hasAction, reason)
		{
			Priority = priority;
			Unit = unit;
		}

		/// <summary>The priority the rules chose (before any fallback).</summary>
		public PurchasePriority Priority { get; }

		/// <summary>The unit to buy, or null.</summary>
		public UnitOption Unit { get; }

		public static PurchaseResponse Buy(UnitOption unit, PurchasePriority priority, string reason) =>
			new PurchaseResponse(true, reason, priority, unit ?? throw new ArgumentNullException(nameof(unit)));

		public static PurchaseResponse Nothing(PurchasePriority priority, string reason) =>
			new PurchaseResponse(false, reason, priority, null);
	}
}
