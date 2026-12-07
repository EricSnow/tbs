namespace TBS.Core.Maps
{
	/// <summary>A building placed on a map in the editor.</summary>
	/// <param name="Type">Index into <see cref="GameData.BuildingTypes"/>.</param>
	/// <param name="Owner">Player number (1-based), or 0 for neutral.</param>
	internal readonly record struct PlacedBuilding(int Type, int Owner);
}
