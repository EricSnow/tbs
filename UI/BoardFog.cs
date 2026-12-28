using System;
using Microsoft.Xna.Framework;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.UI
{
	/// <summary>
	/// What the battle map shows under fog of war (#186): the tiles the player who is looking
	/// doesn't see are darker, and the enemy units there aren't drawn. Without fog, everything
	/// is shown as it is.
	/// </summary>
	/// <remarks>
	/// A snapshot of <see cref="GameSession.ViewerSight"/>: make one each frame, so that
	/// what is seen is worked out once per frame rather than once per tile or unit.
	/// </remarks>
	internal sealed class BoardFog
	{
		/// <summary>The colour unseen tiles are drawn with: dark enough to tell, light enough to read the terrain.</summary>
		public static readonly Color Unseen = new Color(.55f, .55f, .55f);

		private readonly Visibility _sight;

		/// <param name="session">The game being played.</param>
		public BoardFog(GameSession session)
		{
			_sight = (session ?? throw new ArgumentNullException(nameof(session))).ViewerSight();
		}

		/// <summary>The colour to draw a tile's terrain and building with: <see cref="Unseen"/>, or white as it is.</summary>
		public Color TintAt(Point tile) => _sight != null && !_sight.Sees(tile) ? Unseen : Color.White;

		/// <summary>Whether to draw a unit: the player sees it.</summary>
		public bool Shows(Unit unit) => _sight == null || _sight.Sees(unit);
	}
}
