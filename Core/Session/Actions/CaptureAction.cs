using TBS.Core.Localization;

namespace TBS.Core.Session.Actions
{
	/// <summary>Moves to the tile and captures the building there (#77).</summary>
	internal sealed class CaptureAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionCapture;

		/// <inheritdoc/>
		public string Label => Strings.Action_Capture;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.Menu == GameSession.ContextCapture;

		/// <inheritdoc/>
		public string Execute(UnitActionContext context)
		{
			context.Unit.MoveTo(context.Tile, context.Session.Battlefield);
			context.Unit.Capture(context.BuildingUnder);
			context.Session.FinishSelectedUnit();
			return null;
		}
	}
}
