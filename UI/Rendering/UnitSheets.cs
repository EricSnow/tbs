using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// Builds unit textures with every player colour (see <see cref="UnitColours"/>)
	/// and disposes them with the screen that loaded them.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Copies textures on the graphics device.")]
	internal sealed class UnitSheets
	{
		private readonly GraphicsDevice _device;
		private readonly List<Texture2D> _made = new List<Texture2D>();

		public UnitSheets(GraphicsDevice device)
		{
			_device = device;
		}

		/// <summary>
		/// A unit sheet with all player colours: the sheet itself when it already has
		/// them all, otherwise a copy with the missing ones added.
		/// </summary>
		/// <param name="sheet">The sheet: square sprites, <paramref name="frames"/> to a row.</param>
		/// <param name="rowsPerColour">Sprite rows per colour.</param>
		/// <param name="frames">Animation frames per row.</param>
		public Texture2D WithAllColours(Texture2D sheet, int rowsPerColour, int frames = 3)
		{
			var colours = UnitColours.ColoursIn(sheet.Width, sheet.Height, rowsPerColour, frames);
			if (colours == UnitColours.Count)
				return sheet;
			var pixels = new Color[sheet.Width * sheet.Height];
			sheet.GetData(pixels);
			var height = UnitColours.ExtendedHeight(sheet.Height, colours);
			var texture = new Texture2D(_device, sheet.Width, height);
			texture.SetData(UnitColours.ExtendSheet(pixels, sheet.Width, sheet.Height, rowsPerColour, colours));
			_made.Add(texture);
			return texture;
		}

		public void Dispose()
		{
			foreach (var texture in _made)
				texture.Dispose();
			_made.Clear();
		}
	}
}
