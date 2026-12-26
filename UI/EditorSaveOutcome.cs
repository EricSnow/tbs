namespace TBS.UI
{
	/// <summary>What the map editor does when asked to save, after checking the map (<see cref="EditorSaving"/>).</summary>
	internal enum EditorSaveOutcome
	{
		/// <summary>No problems: save straight away.</summary>
		Save,

		/// <summary>Only warnings: ask before saving.</summary>
		Confirm,

		/// <summary>At least one error: say why, and don't save.</summary>
		Blocked,
	}
}
