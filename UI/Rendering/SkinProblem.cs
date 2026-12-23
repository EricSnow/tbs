using Microsoft.Xna.Framework;

namespace TBS.UI.Rendering
{
	/// <summary>A file of a skin that can't be used, so the original is shown instead.</summary>
	/// <param name="Picture">The picture it should have replaced.</param>
	/// <param name="Kind">What is wrong.</param>
	/// <param name="Size">The file's size in pixels, for <see cref="SkinProblemKind.WrongSize"/>.</param>
	internal sealed record SkinProblem(ArtPicture Picture, SkinProblemKind Kind, Point? Size = null);
}
