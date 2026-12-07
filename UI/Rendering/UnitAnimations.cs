using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TBS.Core.Units;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// Units sliding to a new tile on screen. Kept on the drawing side, so
	/// <see cref="Unit"/> holds only game state.
	/// </summary>
	internal sealed class UnitAnimations
	{
		private sealed class Slide
		{
			public Vector2 From;
			public double Elapsed;
			public double Duration;
		}

		private readonly Dictionary<Unit, Slide> _slides = new Dictionary<Unit, Slide>();

		/// <summary>Whether any unit is still sliding.</summary>
		public bool Any => _slides.Count > 0;

		/// <summary>Whether this unit is sliding.</summary>
		public bool Contains(Unit unit) => _slides.ContainsKey(unit);

		/// <summary>Starts sliding a unit from a screen position to wherever it is drawn next.</summary>
		/// <param name="from">Where the slide starts, in the same coordinates as <see cref="DrawPosition"/>'s target.</param>
		/// <param name="milliseconds">How long the slide takes.</param>
		public void Start(Unit unit, Vector2 from, int milliseconds)
		{
			if (unit == null)
				throw new ArgumentNullException(nameof(unit));
			if (milliseconds <= 0)
				throw new ArgumentOutOfRangeException(nameof(milliseconds));
			_slides[unit] = new Slide { From = from, Duration = milliseconds };
		}

		/// <summary>Advances every slide.</summary>
		/// <returns>Whether a slide finished.</returns>
		public bool Update(TimeSpan elapsed)
		{
			var finished = new List<Unit>();
			foreach (var slide in _slides)
			{
				slide.Value.Elapsed += elapsed.TotalMilliseconds;
				if (slide.Value.Elapsed >= slide.Value.Duration)
					finished.Add(slide.Key);
			}
			foreach (var unit in finished)
				_slides.Remove(unit);
			return finished.Count > 0;
		}

		/// <summary>
		/// Where to draw a unit: part way from the slide's start towards
		/// <paramref name="target"/> while sliding, otherwise the target.
		/// </summary>
		public Vector2 DrawPosition(Unit unit, Vector2 target) =>
			_slides.TryGetValue(unit, out var slide)
				? slide.From + (target - slide.From) * (float)(slide.Elapsed / slide.Duration)
				: target;
	}
}
