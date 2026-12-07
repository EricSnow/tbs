namespace TBS.Core.Maps
{
	/// <summary>A problem found by <see cref="MapChecks"/>, with a message for the map's author.</summary>
	internal readonly record struct MapProblem(MapProblemSeverity Severity, string Message);
}
