using TBS.Core.Localization;

namespace TBS.Core.Session.Actions
{
	/// <summary>Ends the unit's turn where it is, defending (#51).</summary>
	internal sealed class DefendAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionDefend;

		/// <inheritdoc/>
		public string Label => Strings.Action_Defend;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.UnitUnder == context.Unit;

		/// <inheritdoc/>
		public string Execute(UnitActionContext context)
		{
			context.Unit.Defend();
			context.Session.FinishSelectedUnit();
			return null;
		}
	}
}
