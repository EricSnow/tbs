using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Core.Editor
{
	/// <summary>What a click on the map does in the map editor.</summary>
	public enum EditorTool
	{
		/// <summary>Paints the chosen terrain.</summary>
		Terrain,
		/// <summary>Places the chosen building for the chosen owner.</summary>
		Building,
		/// <summary>Places the chosen unit for the chosen player, or puts it aboard their carrier on the tile.</summary>
		Unit,
		/// <summary>Removes the last unit aboard the unit on the tile, or else the unit, or else the building.</summary>
		Erase,
	}
}
