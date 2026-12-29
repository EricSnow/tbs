using System;

namespace TBS.UI
{
	/// <summary>The markers drawn on a tile of the battle map (#168).</summary>
	[Flags]
	internal enum TileMarkers
	{
		/// <summary>No marker.</summary>
		None = 0,

		/// <summary>A unit can move to the tile.</summary>
		Move = 1,

		/// <summary>A unit can attack the tile.</summary>
		Attack = 2,
	}
}
