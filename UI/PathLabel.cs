using Microsoft.Xna.Framework;

namespace TBS.UI
{
	/// <summary>A step of the previewed path, labelled with how far the unit has gone by then (#168).</summary>
	/// <param name="Position">The step's tile.</param>
	/// <param name="Distance">The movement spent to get there.</param>
	/// <param name="Kind">What is on the tile.</param>
	internal sealed record PathLabel(Point Position, float Distance, PathLabelKind Kind);
}
