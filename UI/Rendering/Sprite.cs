using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace TBS.UI.Rendering
{
	internal class Sprite
	{
		public Texture2D Texture { get; private set; }
		public int Width { get; private set; }
		public int Height { get; private set; }

		public int Versions { get; set; }
		public int Version { get; set; }
		public int Animations { get; set; }
		public int Speed { get; set; }
		private double _timeCounter;
		private int _currentAnimation;

		/// <summary>
		/// A sprite sheet: each row is a version (e.g. a player colour), each column an
		/// animation frame.
		/// </summary>
		public Sprite(Texture2D texture, int versions = 1, int animations = 1, int speed = 500, int version = 0)
			: this(texture, texture.Width, texture.Height, versions, animations, speed, version)
		{
		}

		/// <summary>
		/// A sprite sheet of the given size; tests use it without a texture.
		/// </summary>
		internal Sprite(Texture2D texture, int textureWidth, int textureHeight, int versions, int animations, int speed, int version)
		{
			Texture = texture;
			Width = textureWidth / animations;
			Height = textureHeight / versions;

			Versions = versions;
			Version = version % versions;
			Animations = animations;
			Speed = speed;
			_timeCounter = 0;
			_currentAnimation = 0;
		}

		public void Update(GameTime gameTime)
		{
			if (Animations == 0)
				return;
			_timeCounter += gameTime.ElapsedGameTime.TotalMilliseconds;
			if (_timeCounter < Speed)
				return;
			_currentAnimation = (_currentAnimation + 1) % Animations;
			_timeCounter -= Speed;
		}

		/// <summary>
		/// The part of the sheet to draw: the current animation frame of a version
		/// (or of <see cref="Version"/> if negative).
		/// </summary>
		internal Rectangle SourceRectangle(int version = -1)
		{
			if (version < 0)
				version = Version;
			return new Rectangle(
				Width * _currentAnimation,
				Height * version,
				Width,
				Height);
		}

		[ExcludeFromCodeCoverage(Justification = "Forwards to SpriteBatch, which needs a graphics device.")]
		public void Draw(SpriteBatch spriteBatch, float layer, Vector2 position, int version = -1, Color? color = null, SpriteEffects? effect = null)
		{
			spriteBatch.Draw(
				Texture,
				position,
				SourceRectangle(version),
				color.HasValue ? color.Value : Color.White,
				0.0f,
				Vector2.Zero,
				1.0f,
				effect.HasValue ? effect.Value : SpriteEffects.None,
				layer);
		}
	}
}
