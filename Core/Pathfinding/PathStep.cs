using Microsoft.Xna.Framework;

namespace TBS.Core.Pathfinding
{
	/// <summary>
	/// A tile of a path that was found; <see cref="TBS.Core.Session.GameSession.MovePath"/> is a
	/// list of these. Read-only, so a later search can't change it (#132).
	/// </summary>
	/// <param name="Position">Tile position (x, y).</param>
	/// <param name="DistanceTraveled">Movement cost from the start of the path to this tile.</param>
	/// <param name="Occupied">Whether an enemy unit is on this tile.</param>
	/// <param name="Friendly">Whether another unit of the moving player or of an ally is on this tile.</param>
	public sealed record PathStep(Point Position, float DistanceTraveled, bool Occupied, bool Friendly);
}
