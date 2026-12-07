using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Units;

namespace TBS.Core.Pathfinding
{
	public class Node
	{
		public Point Position;
		internal int Weight;
		internal Node[] Neighbors;
		internal Node Parent;
		internal bool InOpenList;
		internal bool InClosedList;
		internal float DistanceToGoal;
		public float DistanceTraveled;
		public bool Occupied;
		public bool Friendly;
		public int Unit;
	}
}
