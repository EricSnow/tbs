using Microsoft.Xna.Framework;

namespace TBS.Core.Pathfinding
{
	/// <summary>
	/// A tile's state while <see cref="AStar"/> searches. Every search resets it, so the paths
	/// returned are made of <see cref="PathStep"/>s instead.
	/// </summary>
	internal class Node
	{
		public Point Position;
		public int Weight;
		public Node[] Neighbors;
		public Node Parent;
		public bool InOpenList;
		public bool InClosedList;
		public float DistanceToGoal;
		public float DistanceTraveled;
		public bool Occupied;
		public bool Friendly;
	}
}
