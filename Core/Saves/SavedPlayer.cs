namespace TBS.Core.Saves
{
	/// <summary>A player in a <see cref="SavedGame"/>.</summary>
	/// <param name="Colour">The player's colour, starting at 1.</param>
	/// <param name="Money">Money to spend on units.</param>
	/// <param name="IsAI">Whether the computer plays it.</param>
	/// <param name="BoughtCaptureUnit">For a computer player, whether it bought a unit that can capture on its last turn.</param>
	/// <param name="DefeatReason">How the player was defeated, or null while they are in the game.</param>
	internal sealed record SavedPlayer(int Colour, int Money, bool IsAI, bool BoughtCaptureUnit, string DefeatReason);
}
