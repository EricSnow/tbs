namespace TBS.UI.Input
{
	/// <summary>
	/// The keyboard commands the player can bind to other keys (#194), in the order the
	/// Key bindings screen lists them. Their names are saved in the settings, so don't rename them.
	/// Menu keys (Enter, Escape, the arrows in menus) aren't here: they stay fixed, so
	/// a player can't lock themselves out of the menus.
	/// </summary>
	internal enum KeyCommand
	{
		NextUnit,
		PreviousUnit,
		TakeBack,
		SkipAITurn,
		ScrollLeft,
		ScrollRight,
		ScrollUp,
		ScrollDown,
		ToggleFps,
		ToggleDebugInfo,
	}
}
