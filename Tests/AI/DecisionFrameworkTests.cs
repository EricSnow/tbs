using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	[TestClass]
	public class DecisionFrameworkTests
	{
		private sealed class Answer : DecisionResponse
		{
			public Answer(bool hasAction, string reason, int value) : base(hasAction, reason) => Value = value;
			public int Value { get; }
		}

		private sealed class Doubler : IDecision<int, Answer>
		{
			public string Name => "Double";
			public Answer Decide(int request) => new Answer(request != 0, "doubled", request * 2);
		}

		private sealed class Recorder : DecisionHandler<Answer>
		{
			public bool Allowed { get; set; } = true;
			public List<string> Calls { get; } = new List<string>();
			protected override bool CanApply(Answer response) => Allowed;
			protected override void Apply(Answer response) => Calls.Add("apply " + response.Value);
			protected override void OnApplied(Answer response) => Calls.Add("applied");
			protected override void OnSkipped(Answer response) => Calls.Add("skipped");
			protected override void OnNothingToDo(Answer response) => Calls.Add("nothing");
		}

		/// <summary>A handler that only implements what it must, to check the default hooks.</summary>
		private sealed class Minimal : DecisionHandler<Answer>
		{
			public bool Allowed { get; set; } = true;
			public int Applied { get; private set; }
			protected override bool CanApply(Answer response) => Allowed;
			protected override void Apply(Answer response) => Applied++;
		}

		[TestMethod]
		public void Response_KeepsItsFields()
		{
			var answer = new Answer(true, null, 4);

			Assert.IsTrue(answer.HasAction);
			Assert.AreEqual(string.Empty, answer.Reason);
			Assert.AreEqual("doubled", new Doubler().Decide(1).Reason);
		}

		[TestMethod]
		public void Factory_CreatesRegisteredDecisions()
		{
			var factory = new DecisionFactory();
			factory.Register<int, Answer>("Double", () => new Doubler());

			Assert.IsTrue(factory.Contains("Double"));
			var decision = factory.Create<int, Answer>("Double");
			Assert.AreEqual("Double", decision.Name);
			Assert.AreEqual(6, decision.Decide(3).Value);
			Assert.AreNotSame(decision, factory.Create<int, Answer>("Double"), "a new decision each time");
		}

		[TestMethod]
		public void Factory_ReportsUnknownNamesAndWrongTypes()
		{
			var factory = new DecisionFactory();
			factory.Register<int, Answer>("Double", () => new Doubler());

			Assert.IsFalse(factory.Contains("Triple"));
			Assert.IsFalse(factory.Contains(null));
			Assert.ThrowsExactly<KeyNotFoundException>(() => factory.Create<int, Answer>("Triple"));
			Assert.ThrowsExactly<InvalidOperationException>(() => factory.Create<string, Answer>("Double"));
		}

		[TestMethod]
		public void Factory_RejectsBadRegistrations()
		{
			var factory = new DecisionFactory();

			Assert.ThrowsExactly<ArgumentException>(() => factory.Register<int, Answer>("", () => new Doubler()));
			Assert.ThrowsExactly<ArgumentException>(() => factory.Register<int, Answer>(null, () => new Doubler()));
			Assert.ThrowsExactly<ArgumentNullException>(() => factory.Register<int, Answer>("Double", null));
		}

		[TestMethod]
		public void Factory_LaterRegistrationsReplaceEarlierOnes()
		{
			var factory = new DecisionFactory();
			factory.Register<int, Answer>("Double", () => new Doubler());
			factory.Register<int, Answer>("Double", () => null);

			Assert.ThrowsExactly<InvalidOperationException>(() => factory.Create<int, Answer>("Double"));
		}

		[TestMethod]
		public void Handler_AppliesResponsesWithAnAction()
		{
			var handler = new Recorder();

			Assert.IsTrue(handler.Handle(new Answer(true, "", 4)));

			CollectionAssert.AreEqual(new[] { "apply 4", "applied" }, handler.Calls);
		}

		[TestMethod]
		public void Handler_ReportsResponsesWithNothingToDo()
		{
			var handler = new Recorder();

			Assert.IsFalse(handler.Handle(new Answer(false, "", 4)));
			Assert.IsFalse(handler.Handle(null));

			CollectionAssert.AreEqual(new[] { "nothing", "nothing" }, handler.Calls);
		}

		[TestMethod]
		public void Handler_SkipsResponsesThatCantBeAppliedAnyMore()
		{
			var handler = new Recorder { Allowed = false };

			Assert.IsFalse(handler.Handle(new Answer(true, "", 4)));

			CollectionAssert.AreEqual(new[] { "skipped" }, handler.Calls);
		}

		[TestMethod]
		public void Handler_HooksAreOptional()
		{
			var handler = new Minimal();

			Assert.IsTrue(handler.Handle(new Answer(true, "", 1)));
			Assert.IsFalse(handler.Handle(new Answer(false, "", 1)));
			handler.Allowed = false;
			Assert.IsFalse(handler.Handle(new Answer(true, "", 1)));

			Assert.AreEqual(1, handler.Applied);
		}
	}
}
