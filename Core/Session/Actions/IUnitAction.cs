namespace TBS.Core.Session.Actions
{
	/// <summary>
	/// Something the selected unit can be told to do from its context menu. To add one,
	/// write its class and list it in <see cref="UnitActions"/>.
	/// </summary>
	internal interface IUnitAction
	{
		/// <summary>The menu entry's ID: one of the GameSession.Action* constants.</summary>
		string Id { get; }

		/// <summary>Whether the menu for a tile has this action.</summary>
		bool IsOffered(UnitActionContext context);
	}
}
