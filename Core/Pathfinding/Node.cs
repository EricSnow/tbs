using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Core.Pathfinding
{
	/// <summary>A tile in a path search; <see cref="TBS.Core.Session.GameSession.MovePath"/> is a list of these.</summary>
	public class Node
	{
		/// <summary>Tile position (x, y).</summary>
		public Point Position;
		internal int Weight;
		internal Node[] Neighbors;
		internal Node Parent;
		internal bool InOpenList;
		internal bool InClosedList;
		internal float DistanceToGoal;
		/// <summary>Movement cost from the start of the path to this tile.</summary>
		public float DistanceTraveled;
		/// <summary>Whether an enemy unit is on this tile.</summary>
		public bool Occupied;
		/// <summary>Whether another unit of the moving player or of an ally is on this tile.</summary>
		public bool Friendly;
		/// <summary>Unit on this tile: 0 none, 1 one that can still move, 2 one that has moved.</summary>
		public int Unit;
	}
}
