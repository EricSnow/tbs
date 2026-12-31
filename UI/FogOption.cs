using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Session;

namespace TBS.UI
{
	/// <summary>
	/// The "Fog of war" choice when starting a game (#186): off unless the player switches it on.
	/// The AI still sees everything, and the menu line says so.
	/// </summary>
	internal sealed class FogOption
	{
		/// <summary>Whether the game will be played with fog of war.</summary>
		public bool IsOn { get; private set; }

		/// <summary>The menu line: "Fog of war: Off", or on with a word that the AI still sees everything.</summary>
		public string Line => string.Format(Strings.Play_Fog, IsOn ? Strings.Play_FogOn : Strings.Play_FogOff);

		/// <summary>Switches fog of war on, or back off.</summary>
		public void Switch() => IsOn = !IsOn;

		/// <summary>Starts a game on a loaded map with the match rules chosen (#234), and fog of war if it is on.</summary>
		public GameSession StartOn(Map map, MatchRules rules) => new GameSession(map) { IsFoggy = IsOn, Rules = rules };
	}
}
