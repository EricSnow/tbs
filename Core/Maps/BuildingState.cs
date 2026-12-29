using TBS.Core.Players;

namespace TBS.Core.Maps
{
	/// <summary>What can change about a building during a turn (#224).</summary>
	internal readonly record struct BuildingState(Building Building, Player Owner, Player NeutralizedBy);
}
