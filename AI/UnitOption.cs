
namespace TBS.AI
{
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

		/// <summary>Whether the unit can capture buildings (#50).</summary>
		public bool CanCapture { get; init; }

		/// <summary>Whether this unit belongs to a priority (Any matches every unit, None none).</summary>
		internal bool Matches(PurchasePriority priority) =>
			priority == PurchasePriority.Any
			|| (priority == PurchasePriority.Land && Category == UnitCategory.Land)
			|| (priority == PurchasePriority.Sea && Category == UnitCategory.Sea)
			|| (priority == PurchasePriority.Air && Category == UnitCategory.Air)
			|| (priority == PurchasePriority.Capture && CanCapture);
	}
}
