using TBS.Core.Localization;

namespace TBS.Core.Session.Actions
{
	/// <summary>Joins the damaged unit of the same type on the tile (#49).</summary>
	internal sealed class MergeAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionMerge;

		/// <inheritdoc/>
		public string Label => Strings.Action_Merge;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.Menu == GameSession.ContextMerge;

		/// <inheritdoc/>
		public string Execute(UnitActionContext context)
		{
			var other = context.UnitUnder;
			if (other == null || !context.Unit.CanMergeInto(other))
				return null;
			if (context.Session.MoveSelectedUnit(other.Position))
			{
				context.Session.Units.Remove(context.Unit);
				context.Unit.MergeInto(other);
			}
			context.Session.FinishSelectedUnit();
			return null;
		}
	}
}
