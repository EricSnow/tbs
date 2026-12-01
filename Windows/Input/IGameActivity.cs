using System.Diagnostics.CodeAnalysis;

namespace TBS.Input
{
	/// <summary>
	/// Whether the game window currently has focus. Input is ignored while it doesn't.
	/// </summary>
	interface IGameActivity
	{
		bool IsActive { get; }
	}

	/// <summary>
	/// <see cref="IGameActivity"/> for the running game.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Reads the running MonoGame Game instance.")]
	sealed class GameActivity : IGameActivity
	{
		public bool IsActive => Static.Game.IsActive;
	}
}
