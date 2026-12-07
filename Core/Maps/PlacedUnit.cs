namespace TBS.Core.Maps
{
	/// <summary>A unit placed on a map in the editor.</summary>
	/// <param name="Type">Unit type, as named in Units.xml.</param>
	/// <param name="Owner">Player number (1-based).</param>
	/// <param name="Life">Starting health from 1 to 10, as stored in map files.</param>
	internal readonly record struct PlacedUnit(string Type, int Owner, int Life);
}
