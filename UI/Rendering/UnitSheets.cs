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

		/// <summary>A copy of a two-colour unit sheet with all player colours.</summary>
		public Texture2D WithAllColours(Texture2D sheet, int rowsPerColour)
		{
			var pixels = new Color[sheet.Width * sheet.Height];
			sheet.GetData(pixels);
			var height = UnitColours.ExtendedHeight(sheet.Height);
			var texture = new Texture2D(_device, sheet.Width, height);
			texture.SetData(UnitColours.ExtendSheet(pixels, sheet.Width, sheet.Height, rowsPerColour));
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
