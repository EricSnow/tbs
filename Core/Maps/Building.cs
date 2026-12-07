using System;
using Microsoft.Xna.Framework;
using TBS.Core.Localization;
using TBS.Core.Players;
using TBS.Core.Units;

namespace TBS.Core.Maps
{
	/// <summary>A building on the map, owned by a player or neutral.</summary>
	public class Building
	{
		/// <summary>Building type, such as "Headquarter", "City" or "Factory".</summary>
		public string Type { get; set; }
		private int _previousCaptureStatus;
		/// <summary>Capture points left before the building changes owner; 20 when not being captured.</summary>
		public int CaptureStatus { get; private set; }
		/// <summary>Tile position (x, y).</summary>
		public Vector2 Position { get; private set; }
		private Player _player;
		/// <summary>The owner, or null for a neutral building.</summary>
		public Player Player
		{
			get { return _player; }
			set
			{
				if (_player == value)
					return;
				if (_player != null)
				{
					_player.Buildings.Remove(this);
					if (Type == "Headquarter")
					{
						_player.Headquarter = null;
						// Losing the HQ to another player loses the game.
						if (value != null)
							_player.Defeat(string.Format(Strings.Defeat_HqCaptured, value.Number, _player.Number));
					}
				}
				_player = value;
				if (value != null)
					value.Buildings.Add(this);
			}
		}

		internal Building(string type, Player player, Vector2 position)
		{
			Type = type;
			_player = player;
			Position = position;
			if (_player != null)
			{
				_player.Buildings.Add(this);
				if (Type == "Headquarter")
					_player.Headquarter = this;
			}
			_previousCaptureStatus = 20;
			CaptureStatus = 20;
		}

		internal void Capture(Unit capturing)
		{
			_previousCaptureStatus = CaptureStatus;
			CaptureStatus -= (int)Math.Ceiling((double)capturing.Life / 10);

			if (CaptureStatus > 0)
				return;

			Player = capturing.Player;
			_previousCaptureStatus = 20;
			CaptureStatus = 20;
		}
		internal void StopCapture()
		{
			_previousCaptureStatus = 20;
			CaptureStatus = 20;
		}

		internal void NextTurn()
		{
			if (CaptureStatus != _previousCaptureStatus)
				return;

			_previousCaptureStatus = 20;
			CaptureStatus = 20;
		}
	}
}
