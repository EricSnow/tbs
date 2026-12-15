namespace TBS.Core.Session.Actions
{
	/// <summary>Joins the damaged unit of the same type on the tile (#49).</summary>
	internal sealed class MergeAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionMerge;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.Menu == GameSession.ContextMerge;
	}
}
