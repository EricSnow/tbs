namespace TBS.UI.Rendering
{
	/// <summary>One of the game's pictures, and how its sheet is cut into sprites (#139).</summary>
	/// <param name="Path">Where it is under the content folder, without its extension, such as <c>Terrains/Medium/Sea</c>.</param>
	/// <param name="Extension"><c>png</c> or <c>jpg</c>.</param>
	/// <param name="Width">The whole picture's width in pixels.</param>
	/// <param name="Height">The whole picture's height in pixels.</param>
	/// <param name="Frames">Animation frames side by side.</param>
	/// <param name="Versions">Versions below each other.</param>
	/// <param name="RowsPerColour">For a unit's sheet, how many of its versions each player colour takes up; 0 for any other picture.</param>
	internal sealed record ArtPicture(string Path, string Extension, int Width, int Height, int Frames, int Versions, int RowsPerColour)
	{
		/// <summary>Where the file is under the content folder, such as <c>Terrains/Medium/Sea.png</c>.</summary>
		public string FileName => Path + "." + Extension;
	}
}
