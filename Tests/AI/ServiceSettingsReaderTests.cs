using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.AI;

namespace TBS.Tests.AI
{
	/// <summary>Reading <c>Content/AI/Service.json</c> (#201).</summary>
	[TestClass]
	public class ServiceSettingsReaderTests
	{
		private static ServiceSettings Parse(string json) => ServiceSettingsReader.Parse(json);

		private static string ErrorIn(string json) => Assert.ThrowsExactly<InvalidDataException>(() => Parse(json)).Message;

		[TestMethod]
		public void TheShippedFile_HoldsTheBuiltInSettings()
		{
			Assert.AreEqual(ServiceSettings.BuiltIn, Parse(File.ReadAllText(Path.Combine(TestData.AIDirectory, "Service.json"))));
		}

		[TestMethod]
		public void AnEmptyObject_KeepsEveryBuiltInValue()
		{
			Assert.AreEqual(ServiceSettings.BuiltIn, Parse("{ }"));
		}

		[TestMethod]
		public void ReadsTheSetting_AndItsLimits()
		{
			Assert.AreEqual(45, Parse("{ /* a comment */ \"goBackAtLife\": 45, }").GoBackAtLife);
			Assert.AreEqual(0, Parse("{ \"goBackAtLife\": 0 }").GoBackAtLife);
			Assert.AreEqual(100, Parse("{ \"goBackAtLife\": 100 }").GoBackAtLife);
		}

		[TestMethod]
		public void Mistakes_AreReported()
		{
			Assert.AreEqual("\"goBackAtLife\" must be a whole number from 0 to 100, not 101.", ErrorIn("{ \"goBackAtLife\": 101 }"));
			Assert.AreEqual("\"goBackAtLife\" must be a whole number from 0 to 100, not -1.", ErrorIn("{ \"goBackAtLife\": -1 }"));
			Assert.AreEqual("The file has an unknown setting \"GoBackAtLife\". Use goBackAtLife.", ErrorIn("{ \"GoBackAtLife\": 30 }"));
			Assert.AreEqual("The file must be an object, such as { \"goBackAtLife\": 30 }.", ErrorIn("30"));
		}
	}
}
