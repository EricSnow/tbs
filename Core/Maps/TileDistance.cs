using System;
using Microsoft.Xna.Framework;

namespace TBS.Core.Maps
{
	/// <summary>The two ways the rules measure how far apart two tiles are.</summary>
	internal static class TileDistance
	{
		/// <summary>Distance for moves and attacks: a diagonal counts as two tiles.</summary>
		internal static int Steps(Point a, Point b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

		/// <summary>Distance for dropping units from a carrier: a diagonal counts as one tile.</summary>
		internal static int Around(Point a, Point b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
	}
}
