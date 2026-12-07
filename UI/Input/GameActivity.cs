using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;

namespace TBS.UI.Input
{
	/// <summary>
	/// <see cref="IGameActivity"/> for the running game.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Reads the running MonoGame Game instance.")]
	internal sealed class GameActivity : IGameActivity
	{
		private readonly Game _game;

		public GameActivity(Game game)
		{
			_game = game;
		}

		public bool IsActive => _game.IsActive;
	}
}
