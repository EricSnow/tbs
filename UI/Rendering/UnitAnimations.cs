using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TBS.Core.Units;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// Units sliding to a new tile on screen, along the tiles they go through (#148). Kept on the drawing side, so
	/// <see cref="Unit"/> holds only game state.
	/// </summary>
	internal sealed class UnitAnimations
	{
		private sealed class Slide
		{
			public IReadOnlyList<Vector2> Waypoints;
			public double Elapsed;
			public double Duration;
		}

		private readonly Dictionary<Unit, Slide> _slides = new Dictionary<Unit, Slide>();

		/// <summary>Whether any unit is still sliding.</summary>
		public bool Any => _slides.Count > 0;

		/// <summary>Whether this unit is sliding.</summary>
		public bool Contains(Unit unit) => _slides.ContainsKey(unit);

		/// <summary>Starts sliding a unit along screen positions, in straight lines from one to the next.</summary>
		/// <param name="unit">The unit.</param>
		/// <param name="waypoints">
		/// The positions of the tiles it goes through, from where it was to where it is now, in
		/// the same coordinates as <see cref="DrawPosition"/>'s target.
		/// </param>
		/// <param name="milliseconds">How long the whole slide takes, shared equally between the tiles.</param>
		public void Start(Unit unit, IReadOnlyList<Vector2> waypoints, int milliseconds)
		{
			if (unit == null)
				throw new ArgumentNullException(nameof(unit));
			if (waypoints == null)
				throw new ArgumentNullException(nameof(waypoints));
			if (waypoints.Count < 2)
				throw new ArgumentException("A slide needs a start and an end.", nameof(waypoints));
			if (milliseconds <= 0)
				throw new ArgumentOutOfRangeException(nameof(milliseconds));
			_slides[unit] = new Slide { Waypoints = waypoints, Duration = milliseconds };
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
		/// Where to draw a unit: part way along its waypoints while sliding, otherwise
		/// <paramref name="target"/>.
		/// </summary>
		public Vector2 DrawPosition(Unit unit, Vector2 target)
		{
			if (!_slides.TryGetValue(unit, out var slide))
				return target;

			// Update removes a slide once its time is up, so there is always a next waypoint.
			var progress = slide.Elapsed / slide.Duration * (slide.Waypoints.Count - 1);
			var passed = (int)progress;
			return Vector2.Lerp(slide.Waypoints[passed], slide.Waypoints[passed + 1], (float)(progress - passed));
		}
	}
}
