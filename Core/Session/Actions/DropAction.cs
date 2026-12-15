namespace TBS.Core.Session.Actions
{
	/// <summary>Moves the carrier to the tile and drops the units aboard around it (#41).</summary>
	internal sealed class DropAction : IUnitAction
	{
		/// <inheritdoc/>
		public string Id => GameSession.ActionDrop;

		/// <inheritdoc/>
		public bool IsOffered(UnitActionContext context) =>
			context.Unit.Cargo.Count > 0 && (context.UnitUnder == null || context.UnitUnder == context.Unit);
	}
}
