namespace TBS.AI
{
	/// <summary>
	/// What must be true for a <see cref="PurchaseRule"/> to apply. Every part that
	/// is set must hold; parts left null are ignored, so an empty condition
	/// (<see cref="Always"/>) always holds.
	/// </summary>
	internal sealed record PurchaseCondition
	{
		/// <summary>A condition with no parts, which always holds.</summary>
		public static readonly PurchaseCondition Always = new PurchaseCondition();

		/// <summary>
		/// Whether the AI can afford the most expensive unit its free buildings make.
		/// False also holds when those buildings make nothing.
		/// </summary>
		public bool? CanAffordMostExpensive { get; init; }

		/// <summary>Whether the AI has no units at all.</summary>
		public bool? HasNoUnits { get; init; }

		/// <summary>Whether an enemy unit can capture buildings.</summary>
		public bool? EnemyCanCapture { get; init; }

		/// <summary>A category in which the enemies (all together) have at least one unit.</summary>
		public UnitCategory? EnemiesHave { get; init; }

		/// <summary>A category in which the enemies (all together) have more units than the AI.</summary>
		public UnitCategory? OutnumberedIn { get; init; }

		/// <summary>Whether every part that is set holds for a request.</summary>
		public bool Holds(PurchaseRequest request) =>
			Matches(CanAffordMostExpensive, request.CanAffordMostExpensive)
			&& Matches(HasNoUnits, request.Own.Total == 0)
			&& Matches(EnemyCanCapture, request.EnemyCanCapture)
			&& (EnemiesHave == null || request.Enemies.In(EnemiesHave.Value) > 0)
			&& (OutnumberedIn == null || request.Enemies.In(OutnumberedIn.Value) > request.Own.In(OutnumberedIn.Value));

		private static bool Matches(bool? wanted, bool actual) => wanted == null || wanted.Value == actual;
	}
}
