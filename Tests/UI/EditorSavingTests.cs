using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.UI;

namespace TBS.Tests.UI
{
	[TestClass]
	public class EditorSavingTests
	{
		private static MapProblem Error(string message) => new MapProblem(MapProblemSeverity.Error, message);

		private static MapProblem Warning(string message) => new MapProblem(MapProblemSeverity.Warning, message);

		[TestMethod]
		public void NoProblems_Saves()
		{
			Assert.AreEqual((EditorSaveOutcome.Save, (string)null), EditorSaving.Check(Array.Empty<MapProblem>()));
		}

		[TestMethod]
		public void Errors_BlockTheSave_AndAreListedInOrder()
		{
			var (outcome, message) = EditorSaving.Check(new[] { Error("No headquarters"), Error("Too small") });

			Assert.AreEqual(EditorSaveOutcome.Blocked, outcome);
			Assert.AreEqual(Strings.Editor_CannotSave + "\nNo headquarters\nToo small", message);
		}

		[TestMethod]
		public void Warnings_AskFirst_AndAreListedInOrder()
		{
			var (outcome, message) = EditorSaving.Check(new[] { Warning("No factory"), Warning("A unit is stuck") });

			Assert.AreEqual(EditorSaveOutcome.Confirm, outcome);
			Assert.AreEqual("No factory\nA unit is stuck\n" + Strings.Editor_SaveAnyway, message);
		}

		[TestMethod]
		public void ErrorsWin_OverWarnings_AndOnlyErrorsAreShown()
		{
			var (outcome, message) = EditorSaving.Check(new[] { Warning("No factory"), Error("No headquarters") });

			Assert.AreEqual(EditorSaveOutcome.Blocked, outcome);
			Assert.AreEqual(Strings.Editor_CannotSave + "\nNo headquarters", message);
		}
	}
}
