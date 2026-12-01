using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Diagnostics.CodeAnalysis;

namespace TBS
{
	abstract class Drawable
	{
		private bool _animating;
		private Vector2 _animatingFrom;
		private double _animationStatus;
		private double _animationDuration;

		public void Animate(Vector2 position, int duration)
		{
			_animating = true;
			_animatingFrom = position;
			_animationStatus = 0;
			_animationDuration = duration;
		}

		public bool UpdateAnimation(GameTime gameTime)
		{
			if (!_animating)
				return false;
			_animationStatus += gameTime.ElapsedGameTime.TotalMilliseconds;
			if (_animationStatus < _animationDuration)
				return false;
			_animating = false;
			return true;
		}

		/// <summary>
		/// Where to draw: part way from the animation's start towards the target
		/// position while animating, otherwise the target position.
		/// </summary>
		internal Vector2 DrawPosition(Vector2 position)
		{
			return _animating
				? _animatingFrom + (position - _animatingFrom) * (float)(_animationStatus / _animationDuration)
				: position;
		}

		[ExcludeFromCodeCoverage(Justification = "Forwards to SpriteBatch, which needs a graphics device.")]
		public void Draw(Sprite texture, SpriteBatch spriteBatch, Vector2 position, float layer, int version = -1, Color? color = null, SpriteEffects? effects = null)
		{
			texture.Draw(
				spriteBatch,
				layer,
				DrawPosition(position),
				version,
				color,
				effects);
		}
	}
}
