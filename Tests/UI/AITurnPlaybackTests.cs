using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Settings;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class AITurnPlaybackTests
	{
		private Player _human;
		private PlayerAI _ai;
		private Board _board;
		private readonly List<(UnitSlide Slide, int Milliseconds)> _slides = new List<(UnitSlide, int)>();

		[TestInitialize]
		public void SetUp()
		{
			_human = new Player(1, 1);
			_ai = new PlayerAI(2, 2);
			_board = new Board(9, 9, _human, _ai);
			_board.AddUnit("Infantry", _human, 0, 0);
			_slides.Clear();
		}

		/// <summary>A session where the human has just ended their turn.</summary>
		private GameSession AITurn(bool foggy = false)
		{
			var session = new GameSession(_board.Players, _board.Terrains, _board.Buildings, _board.Units, _board.Catalog) { IsFoggy = foggy };
			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);
			Assert.IsTrue(session.IsAITurn);
			return session;
		}

		private AITurnPlayback Playback(GameSession session, AISpeed speed) =>
			new AITurnPlayback(session, speed, (slide, ms) => _slides.Add((slide, ms)));

		private static void Wait(AITurnPlayback playback, int milliseconds) =>
			playback.Update(TimeSpan.FromMilliseconds(milliseconds));

		[TestMethod]
		public void Timings_GetShorterWithSpeed()
		{
			Assert.AreEqual(600, AITurnPlayback.SlideMillisecondsFor(AISpeed.Normal));
			Assert.AreEqual(300, AITurnPlayback.PauseMillisecondsFor(AISpeed.Normal));
			Assert.AreEqual(250, AITurnPlayback.SlideMillisecondsFor(AISpeed.Fast));
			Assert.AreEqual(100, AITurnPlayback.PauseMillisecondsFor(AISpeed.Fast));
			Assert.AreEqual(0, AITurnPlayback.SlideMillisecondsFor(AISpeed.Instant));
			Assert.AreEqual(0, AITurnPlayback.PauseMillisecondsFor(AISpeed.Instant));

			var playback = Playback(_board.Session(), AISpeed.Fast);
			Assert.AreEqual(AISpeed.Fast, playback.Speed);
			Assert.AreEqual(250, playback.SlideMilliseconds);
			Assert.AreEqual(100, playback.PauseMilliseconds);
		}

		[TestMethod]
		public void Constructor_NeedsASessionAndASlide()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => new AITurnPlayback(null, AISpeed.Normal, (s, ms) => { }));
			Assert.ThrowsExactly<ArgumentNullException>(() => new AITurnPlayback(_board.Session(), AISpeed.Normal, null));
		}

		[TestMethod]
		public void OnTheHumansTurn_NothingPlays()
		{
			var aiUnit = _board.AddUnit("Infantry", _ai, 8, 8);
			var playback = Playback(_board.Session(), AISpeed.Normal);

			Wait(playback, 5000);

			Assert.IsFalse(playback.IsPlaying);
			Assert.IsFalse(aiUnit.Moved);
			Assert.AreEqual(0, _slides.Count);
		}

		[TestMethod]
		public void Normal_SlidesEachUnitThenPausesBeforeTheNext()
		{
			// Two infantry that each move to capture a city.
			var first = _board.AddUnit("Infantry", _ai, 8, 0);
			var second = _board.AddUnit("Infantry", _ai, 8, 8);
			_board.AddBuilding(BuildingType.City, null, 6, 0);
			_board.AddBuilding(BuildingType.City, null, 6, 8);
			var session = AITurn();
			var playback = Playback(session, AISpeed.Normal);
			Assert.IsTrue(playback.IsPlaying);

			Wait(playback, 16);
			Assert.AreEqual(1, _slides.Count);
			Assert.AreSame(first, _slides[0].Slide.Unit);
			CollectionAssert.AreEqual(new[] { new Point(8, 0), new Point(7, 0), new Point(6, 0) }, _slides[0].Slide.Path.ToArray());
			Assert.AreEqual(600, _slides[0].Milliseconds);
			Assert.IsFalse(second.Moved);

			Wait(playback, 899);
			Assert.IsFalse(second.Moved, "the slide and the pause take 900 ms");

			Wait(playback, 1);
			Assert.IsTrue(second.Moved);
			Assert.AreEqual(2, _slides.Count);
			Assert.AreSame(second, _slides[1].Slide.Unit);
		}

		[TestMethod]
		public void WithFog_AUnitTheHumanDoesntSee_IsntSlid()
		{
			// The human's Infantry at (0, 0) sees 2 tiles; the city is 6 tiles away.
			var unseen = _board.AddUnit("Infantry", _ai, 8, 0);
			var next = _board.AddUnit("Infantry", _ai, 8, 8);
			_board.AddBuilding(BuildingType.City, null, 6, 0);
			var playback = Playback(AITurn(foggy: true), AISpeed.Normal);

			Wait(playback, 16);
			Assert.IsTrue(unseen.Moved);
			Assert.AreEqual(0, _slides.Count, "nothing the human sees");

			Wait(playback, 299);
			Assert.IsFalse(next.Moved);
			Wait(playback, 1);
			Assert.IsTrue(next.Moved, "after the pause alone");
		}

		[TestMethod]
		public void AUnitThatStaysPut_OnlyPauses()
		{
			var staying = _board.AddUnit("Tank", _ai, 8, 0);
			var next = _board.AddUnit("Tank", _ai, 8, 8);
			var playback = Playback(AITurn(), AISpeed.Fast);

			Wait(playback, 16);
			Assert.IsTrue(staying.Moved);
			Assert.AreEqual(0, _slides.Count, "nothing to slide");

			Wait(playback, 99);
			Assert.IsFalse(next.Moved);
			Wait(playback, 1);
			Assert.IsTrue(next.Moved, "after the 100 ms pause");
		}

		[TestMethod]
		public void AfterTheLastUnit_TheTurnPassesBackToTheHuman()
		{
			_board.AddUnit("Tank", _ai, 8, 8);
			var session = AITurn();
			var playback = Playback(session, AISpeed.Fast);

			Wait(playback, 16);  // the tank
			Wait(playback, 100); // the purchases, and passing the turn
			Assert.IsFalse(playback.IsPlaying);
			Assert.AreEqual(1, session.CurrentPlayerNumber);
			Assert.AreEqual(2, session.Turn);

			Wait(playback, 16);
			Assert.AreEqual(1, session.CurrentPlayerNumber, "nothing more to play");
		}

		[TestMethod]
		public void Instant_PlaysEveryAITurnAtOnce()
		{
			var aiUnit = _board.AddUnit("Infantry", _ai, 8, 0);
			_board.AddBuilding(BuildingType.City, null, 6, 0);
			var session = AITurn();
			var playback = Playback(session, AISpeed.Instant);

			Wait(playback, 16);

			Assert.IsFalse(playback.IsPlaying);
			Assert.AreEqual(new Point(6, 0), aiUnit.Position);
			Assert.AreEqual(1, session.CurrentPlayerNumber);
			Assert.AreEqual(0, _slides.Count, "nothing is animated");
		}

		[TestMethod]
		public void Skip_PlaysTheRestAtOnce_AndTheNextTurnStartsWithoutWaiting()
		{
			var first = _board.AddUnit("Infantry", _ai, 8, 0);
			var second = _board.AddUnit("Infantry", _ai, 8, 8);
			_board.AddBuilding(BuildingType.City, null, 6, 0);
			_board.AddBuilding(BuildingType.City, null, 6, 8);
			var session = AITurn();
			var playback = Playback(session, AISpeed.Normal);
			Wait(playback, 16);

			playback.Skip();

			Assert.IsTrue(second.Moved);
			Assert.AreEqual(new Point(6, 8), second.Position);
			Assert.IsFalse(playback.IsPlaying);
			Assert.AreEqual(1, session.CurrentPlayerNumber);
			Assert.AreEqual(1, _slides.Count, "only the unit played before skipping slid");

			// The next AI turn starts straight away, not after the old pause.
			session.Execute(GameSession.ContextEndTurn, GameSession.ActionEndTurn, Point.Zero);
			first.Moved = false;
			Wait(playback, 1);
			Assert.IsTrue(first.Moved);
		}

		[TestMethod]
		public void AUnitThatLeavesTheMap_DoesntSlide()
		{
			// A Cruise Missile moves next to its target and is used up by attacking.
			var missile = _board.AddUnit("Cruise Missile", _ai, 6, 4);
			_board.AddUnit("War Tank", _human, 3, 4);
			var playback = Playback(AITurn(), AISpeed.Normal);

			Wait(playback, 16);

			CollectionAssert.DoesNotContain(_board.Units, missile);
			Assert.AreEqual(0, _slides.Count);
		}

		[TestMethod]
		public void WhenTheGameEnds_PlaybackStops()
		{
			var victim = _board.Units.Single(u => u.Player == _human);
			victim.Life = 10;
			_board.AddUnit("Artillery", _ai, 2, 0);
			var waiting = _board.AddUnit("Tank", _ai, 8, 8);
			var session = AITurn();
			var playback = Playback(session, AISpeed.Fast);

			Wait(playback, 16);
			Wait(playback, 5000);

			Assert.IsTrue(session.CheckForGameOver());
			Assert.IsFalse(playback.IsPlaying);
			Assert.IsFalse(waiting.Moved);
		}
	}
}
