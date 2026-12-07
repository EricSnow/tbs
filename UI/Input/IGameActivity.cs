namespace TBS.UI.Input
{
	/// <summary>
	/// Whether the game window currently has focus. Input is ignored while it doesn't.
	/// </summary>
	internal interface IGameActivity
	{
		bool IsActive { get; }
	}
}
