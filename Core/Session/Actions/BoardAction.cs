namespace TBS.Core.Session.Actions
{
	/// <summary>Boards the carrier on the tile, leaving the map (#41).</summary>
	internal sealed class BoardAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionBoard;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.Menu == GameSession.ContextBoard;
	}
}
