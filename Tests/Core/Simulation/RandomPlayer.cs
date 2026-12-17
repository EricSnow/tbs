using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Session;
using TBS.Core.Units;

namespace TBS.Tests.Core.Simulation
{
	/// <summary>
	/// A human who picks at random among what the menus offer, through the same calls as the
	/// screen. The same seed plays the same game, so a failure can be replayed (#119).
	/// </summary>
	internal sealed class RandomPlayer
	{
		private readonly Random _random;

		public RandomPlayer(int seed)
		{
			_random = new Random(seed);
		}

		/// <summary>How many times each menu entry was chosen and did something. Every unit bought counts as <see cref="GameSession.ContextBuild"/>.</summary>
		public Dictionary<string, int> Chosen { get; } = new Dictionary<string, int>();

		/// <summary>
		/// Plays a turn: every unit and every building gets one chance to do something, in a
		/// random order, then the turn ends. Returns a description of each action once it is done.
		/// </summary>
		public IEnumerable<string> PlayTurn(GameSession session)
		{
			var player = session.CurrentPlayer;
			var chances = player.Units.Select(u => (Func<string>)(() => PlayUnit(session, u)))
				.Concat(player.Buildings.Select(b => (Func<string>)(() => UseBuilding(session, b.Position))))
				.ToArray();
			_random.Shuffle(chances);
			foreach (var chance in chances)
				if (chance() is string done)
					yield return done;

			var (tile, menu) = AllTiles(session)
				.Where(t => !session.CanSelect(session.UnitAt(t)))
				.Select(t => (Tile: t, Menu: session.MenuForTile(t)))
				.First(m => m.Menu.Actions.Contains(GameSession.ActionEndTurn));
			yield return Choose(session, menu, GameSession.ActionEndTurn, tile);
		}

		/// <summary>
		/// Gives a unit an order: first which action, then on which of the tiles that offer it, so
		/// that rare actions such as boarding get a fair chance. Returns null when it can't act.
		/// </summary>
		private string PlayUnit(GameSession session, Unit unit)
		{
			// Aboard, destroyed or merged away, or dropped this turn.
			if (!session.Units.Contains(unit) || !session.CanSelect(unit))
				return null;

			session.Select(unit);
			var offers = AllTiles(session)
				.Select(t => (Tile: t, Menu: session.MenuForSelectedUnit(t)))
				.Where(o => o.Menu != null)
				.SelectMany(o => o.Menu.Actions.Select(a => (o.Tile, Action: a)))
				.ToLookup(o => o.Action, o => o.Tile);
			var action = Pick(offers.Select(o => o.Key).ToList());
			var tile = Pick(offers[action].ToList());

			// The cursor wanders over a few tiles on its way, which steers the path.
			for (var i = _random.Next(4); i > 0; --i)
				session.UpdateMovePath(Pick(AllTiles(session).ToList()));
			session.UpdateMovePath(tile);

			var who = $"{unit.Type} at ({unit.Position.X}, {unit.Position.Y})";
			var done = Choose(session, session.MenuForSelectedUnit(tile), action, tile, who);
			// Cancelled or refused: the player clicks elsewhere.
			session.ClearSelection();
			return done;
		}

		/// <summary>Opens the menu of a building without a unit on it and buys something, or tries to. Returns null when it makes nothing.</summary>
		private string UseBuilding(GameSession session, Point tile)
		{
			if (session.UnitAt(tile) != null)
				return null;
			var menu = session.MenuForTile(tile);
			return menu.Context == GameSession.ContextBuild
				? Choose(session, menu, Pick(menu.Actions), tile)
				: null;
		}

		/// <summary>Chooses an entry of a menu, counts it, and describes it.</summary>
		private string Choose(GameSession session, ContextMenuRequest menu, string action, Point tile, string unit = null)
		{
			var description = $"player {session.CurrentPlayerNumber}{(unit == null ? "" : "'s " + unit)} chooses {action} for ({tile.X}, {tile.Y})";
			var buying = menu.Context == GameSession.ContextBuild && action != GameSession.ActionCancel;
			var unitsBefore = session.Units.Count;

			var message = session.Execute(menu.Context, action, tile);

			// A message means it was refused; a unit that is too expensive just isn't bought.
			if (message == null && (!buying || session.Units.Count > unitsBefore))
			{
				var entry = buying ? GameSession.ContextBuild : action;
				Chosen[entry] = Chosen.GetValueOrDefault(entry) + 1;
			}
			return description;
		}

		private T Pick<T>(IReadOnlyList<T> choices) => choices[_random.Next(choices.Count)];

		private static IEnumerable<Point> AllTiles(GameSession session) =>
			from y in Enumerable.Range(0, session.Height)
			from x in Enumerable.Range(0, session.Width)
			select new Point(x, y);
	}
}
