using TBS.Core.Localization;

namespace TBS.Core.Session.Actions
{
	/// <summary>Moves the carrier to the tile and drops the units aboard around it (#41).</summary>
	internal sealed class DropAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionDrop;

		/// <inheritdoc/>
		public string Label => Strings.Action_Drop;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.Unit.Cargo.Count > 0 && (context.UnitUnder == null || context.UnitUnder == context.Unit);

		/// <inheritdoc/>
		public string Execute(UnitActionContext context)
		{
			var session = context.Session;
			var carrier = context.Unit;
			var plan = carrier.PlanDrop(context.Tile, session.Battlefield);
			if (plan.Count == 0)
				return Strings.Drop_NoRoom;

			if (!session.MoveSelectedUnit(context.Tile))
			{
				session.FinishSelectedUnit();
				return null;
			}
			foreach (var (unit, at) in plan)
			{
				unit.DropAt(at);
				session.Units.Add(unit);
			}
			session.FinishSelectedUnit();
			return carrier.Cargo.Count == 0 ? null : string.Format(Strings.Drop_SomeStayAboard, carrier.Cargo.Count);
		}
	}
}
