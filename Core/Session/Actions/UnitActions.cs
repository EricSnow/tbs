using System.Collections.Generic;
using System.Linq;

namespace TBS.Core.Session.Actions
{
	/// <summary>Every <see cref="IUnitAction"/>, in the order menus show them.</summary>
	internal static class UnitActions
	{
		internal static IReadOnlyList<IUnitAction> All { get; } = new IUnitAction[]
		{
			new AttackAction(),
			new CaptureAction(),
			new MoveAction(),
			new DefendAction(),
			new MoveDefendAction(),
			new BoardAction(),
			new MergeAction(),
			new DropAction(),
		};

		/// <summary>The IDs of the actions a menu has.</summary>
		internal static IEnumerable<string> OfferedIn(UnitActionContext context) =>
			All.Where(a => a.IsOffered(context)).Select(a => a.Id);

		/// <summary>The action with an ID, or null.</summary>
		internal static IUnitAction Find(string id) => All.FirstOrDefault(a => a.Id == id);
	}
}
