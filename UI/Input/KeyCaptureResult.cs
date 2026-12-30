namespace TBS.UI.Input
{
	/// <summary>Where choosing a command's new key stands (#194).</summary>
	internal enum KeyCaptureResult
	{
		/// <summary>No key yet.</summary>
		Waiting,
		/// <summary>The player pressed Escape: the command keeps its key.</summary>
		Cancelled,
		/// <summary>The player pressed the new key.</summary>
		Chosen,
	}
}
