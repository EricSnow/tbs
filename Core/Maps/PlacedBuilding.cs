namespace TBS.Core.Maps
{
	/// <summary>A building placed on a map in the editor.</summary>
	/// <param name="Type">The type of building.</param>
	/// <param name="Owner">Player number (1-based), or 0 for neutral.</param>
	public readonly record struct PlacedBuilding(BuildingType Type, int Owner);
}
