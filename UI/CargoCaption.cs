using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Maps;

namespace TBS.UI
{
	/// <summary>
	/// The map editor's caption while the mouse is over a loaded carrier (#48): the
	/// carrier and the units aboard in boarding order, each with its life when it
	/// isn't full, e.g. "Lander: Tank, Infantry (8)".
	/// </summary>
	internal static class CargoCaption
	{
		/// <summary>The caption for the unit on a tile, or null when nothing is aboard it.</summary>
		public static string For(MapDocument document, Point tile)
		{
			var cargo = document.CargoAt(tile);
			if (cargo.Count == 0)
				return null;
			var aboard = cargo.Select(u => u.Life < MapDocument.MaxLife
				? string.Format(Strings.Editor_CargoUnit, DisplayNames.Unit(u.Type), u.Life)
				: DisplayNames.Unit(u.Type));
			return string.Format(Strings.Editor_Cargo,
				DisplayNames.Unit(document.UnitAt(tile).Value.Type),
				string.Join(Strings.Editor_CargoSeparator, aboard));
		}
	}
}
