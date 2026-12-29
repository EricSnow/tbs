using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Players;
using TBS.Core.Session;

namespace TBS.Tests.Core
{
	[TestClass]
	public class TurnHistoryTests
	{
		private BoardSnapshot _first, _second, _third;

		[TestInitialize]
		public void SetUp()
		{
			var session = new Board(3, 3, new Player(1, 1), new Player(2, 2)).Session();
			_first = new BoardSnapshot(session);
			_second = new BoardSnapshot(session);
			_third = new BoardSnapshot(session);
		}

		[TestMethod]
		public void TheLastMove_ComesBackFirst()
		{
			var history = new TurnHistory(3);
			history.Push(_first);
			history.Push(_second);

			Assert.AreSame(_second, history.Pop());
			Assert.AreSame(_first, history.Pop());
			Assert.IsTrue(history.IsEmpty);
		}

		[TestMethod]
		public void TooManyMoves_ForgetTheOldest()
		{
			var history = new TurnHistory(2);
			history.Push(_first);
			history.Push(_second);
			history.Push(_third);

			Assert.AreSame(_third, history.Pop());
			Assert.AreSame(_second, history.Pop());
			Assert.IsTrue(history.IsEmpty);
		}

		[TestMethod]
		public void Clear_ForgetsEverything()
		{
			var history = new TurnHistory(2);
			history.Push(_first);
			Assert.IsFalse(history.IsEmpty);

			history.Clear();

			Assert.IsTrue(history.IsEmpty);
		}

		[TestMethod]
		public void WithoutAnyLevel_IsRefused()
		{
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new TurnHistory(0));
		}
	}
}
