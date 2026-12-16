namespace TBS.Core.Saves
{
	/// <summary>A building in a <see cref="SavedGame"/>. Players are numbers (1-based), or 0 for nobody.</summary>
	/// <param name="Type">Building type, one of <see cref="Maps.GameData.BuildingTypes"/>.</param>
	/// <param name="X">Column, starting at 0.</param>
	/// <param name="Y">Row, starting at 0.</param>
	/// <param name="Owner">The player it belongs to, or 0 when neutral.</param>
	/// <param name="HomePlayer">For a headquarters, the player whose headquarters it is, whoever holds it now.</param>
	/// <param name="NeutralizedBy">The player whose capture made it neutral this round.</param>
	internal sealed record SavedBuilding(string Type, int X, int Y, int Owner, int HomePlayer, int NeutralizedBy);
}
