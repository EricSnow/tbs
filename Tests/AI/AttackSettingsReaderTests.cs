using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	/// <summary>Reading <c>Content/AI/Attack.json</c> (#176).</summary>
	[TestClass]
	public class AttackSettingsReaderTests
	{
		private static AttackSettings Parse(string json) => AttackSettingsReader.Parse(json);

		private static string ErrorIn(string json) => Assert.ThrowsExactly<InvalidDataException>(() => Parse(json)).Message;

		[TestMethod]
		public void TheShippedFile_HoldsTheBuiltInSettings()
		{
			Assert.AreEqual(AttackSettings.BuiltIn, Parse(File.ReadAllText(Path.Combine(TestData.AIDirectory, "Attack.json"))));
		}

		[TestMethod]
		public void AnEmptyObject_KeepsEveryBuiltInValue()
		{
			Assert.AreEqual(AttackSettings.BuiltIn, Parse("{ }"));
		}

		[TestMethod]
		public void ReadsEverySetting()
		{
			var settings = Parse(@"{
				// comments and trailing commas are fine
				""destroyBonus"": 0,
				""minimumGain"": -500,
			}");

			Assert.AreEqual(0, settings.DestroyBonus);
			Assert.AreEqual(-500, settings.MinimumGain);
		}

		[TestMethod]
		public void TheLimits_AreAllowed()
		{
			Assert.AreEqual(100, Parse("{ \"destroyBonus\": 100 }").DestroyBonus);
			Assert.AreEqual(100000, Parse("{ \"minimumGain\": 100000 }").MinimumGain);
			Assert.AreEqual(-100000, Parse("{ \"minimumGain\": -100000 }").MinimumGain);
		}

		[TestMethod]
		public void Mistakes_AreReported()
		{
			Assert.AreEqual("\"destroyBonus\" must be a whole number from 0 to 100, not -1.", ErrorIn("{ \"destroyBonus\": -1 }"));
			Assert.AreEqual("\"destroyBonus\" must be a whole number from 0 to 100, not 2.5.", ErrorIn("{ \"destroyBonus\": 2.5 }"));
			Assert.AreEqual("\"minimumGain\" must be a whole number from -100000 to 100000, not 100001.", ErrorIn("{ \"minimumGain\": 100001 }"));
			Assert.AreEqual("\"minimumGain\" must be a whole number from -100000 to 100000, not \"0\".", ErrorIn("{ \"minimumGain\": \"0\" }"));
			Assert.AreEqual("The file has an unknown setting \"DestroyBonus\". Use destroyBonus or minimumGain.", ErrorIn("{ \"DestroyBonus\": 1 }"));
			Assert.AreEqual("The file must be an object, such as { \"destroyBonus\": 20 }.", ErrorIn("[ 20 ]"));
			StringAssert.StartsWith(ErrorIn("{ \"destroyBonus\": "), "This isn't valid JSON: ");
		}

		[TestMethod]
		public void Parse_NeedsText()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => Parse(null));
		}
	}
}
