using System.Collections.Generic;
using System.Linq;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core.Saves
{
	/// <summary>
	/// Describes the whole state of a game as text, to compare two games. It reads the game
	/// itself rather than its saved form, so it notices anything a save leaves out.
	/// </summary>
	internal static class GameDescription
	{
		public static string Of(GameSession session)
		{
			var lines = new List<string> { $"{session.MapName}, day {session.Turn}, player {session.CurrentPlayerNumber}, over: {session.IsGameOver} {session.GameOverMessage}, fog: {session.IsFoggy}, {session.Rules}" };
			lines.Add("allowed units: " + string.Join(", ", session.Catalog.AllowedTypes));
			foreach (var p in session.Players)
			{
				lines.Add($"player {p.Number}: {p.GetType().Name}, colour {p.Version}, team {p.Team}, money {p.Money}, AI {p.IsAI}, defeated {p.Defeated} {p.DefeatReason}, HQ {At(p.Headquarter)}, bought {(p as PlayerAI)?.BoughtCaptureUnitThisTurn}");
				lines.Add("  buildings: " + string.Join(" ", p.Buildings.Select(At)));
				lines.AddRange(p.Units.Select(u => "  " + Of(u)));
			}
			lines.AddRange(session.Buildings.Cast<Building>().Where(b => b != null)
				.Select(b => $"{At(b)}: owner {b.Player?.Number}, home {b.HomePlayer?.Number}, neutralized by {b.NeutralizedBy?.Number}"));
			lines.AddRange(session.Units.Select(u => "on the map: " + Of(u)));
			for (var y = 0; y < session.Height; ++y)
				lines.Add(string.Join(" ", Enumerable.Range(0, session.Width).Select(x => session.Terrains[y, x].Type)));
			return string.Join("\n", lines);
		}

		private static string Of(Unit u) =>
			$"{u.Type} of {u.Player.Number} at {u.Position.X},{u.Position.Y}: life {u.Life}, ammo {u.Ammo}, gas {u.Gas}, moved {u.Moved}, defending {u.Defending}, rank {u.Rank}, "
			+ $"carried by {u.Carrier?.Type}, carrying [{string.Join("; ", u.Cargo.Select(Of))}]";

		private static string At(Building b) => b == null ? "none" : $"{b.Type} {b.Position.X},{b.Position.Y}";
	}
}
