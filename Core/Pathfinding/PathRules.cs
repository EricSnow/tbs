namespace TBS.Core.Pathfinding
{
	/// <summary>
	/// Which units an <see cref="AStar"/> path may go through. A path may always end on any
	/// tile it reaches, an enemy's included.
	/// </summary>
	internal sealed record PathRules
	{
		/// <summary>Through friends, not through enemies: the way a unit moves.</summary>
		public static PathRules Default { get; } = new();

		/// <summary>Whether the path may go through tiles held by the player's or an ally's other units.</summary>
		public bool ThroughFriends { get; init; } = true;

		/// <summary>Whether the path may go through tiles held by enemies.</summary>
		public bool ThroughEnemies { get; init; }

		/// <summary>Whether the search may go on from a tile.</summary>
		internal bool CanGoThrough(Node node) =>
			(!node.Occupied || ThroughEnemies) && (!node.Friendly || ThroughFriends);
	}
}
