namespace TBS.Core.Session.Actions
{
	/// <summary>Moves to the tile and captures the building there (#77).</summary>
	internal sealed class CaptureAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionCapture;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.Menu == GameSession.ContextCapture;
	}
}
