using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Localization;
using TBS.Core.Maps;
using TBS.Core.Players;
using TBS.Core.Session;
using TBS.Core.Settings;

namespace TBS.Tests.Core
{
	[TestClass]
	public class LocalizationTests
	{
		[TestCleanup]
		public void BackToEnglish()
		{
			Languages.Apply("en");
			TestData.UseEnglish();
		}

		private static Dictionary<string, string> ReadResx(string file) =>
			XDocument.Load(Path.Combine(TestData.LocalizationDirectory, file)).Root
				.Elements("data")
				.ToDictionary(d => d.Attribute("name").Value, d => d.Element("value").Value);

		private static string[] Placeholders(string text) =>
			Regex.Matches(text, @"\{\d+\}").Select(m => m.Value).Distinct().OrderBy(p => p).ToArray();

		[TestMethod]
		public void EveryTranslation_HasTheSameKeysAndPlaceholdersAsEnglish()
		{
			var english = ReadResx("Strings.resx");
			var translations = Directory.GetFiles(TestData.LocalizationDirectory, "Strings.*.resx");
			Assert.IsTrue(translations.Length > 0);

			foreach (var file in translations)
			{
				var translation = ReadResx(Path.GetFileName(file));
				CollectionAssert.AreEquivalent(english.Keys.ToList(), translation.Keys.ToList(), file);
				foreach (var key in english.Keys)
					CollectionAssert.AreEqual(Placeholders(english[key]), Placeholders(translation[key]), file + ": " + key);
			}
		}

		[TestMethod]
		public void EveryLanguageOffered_HasATranslation()
		{
			foreach (var language in Languages.Available.Where(l => l.CultureName.Length > 0 && l.CultureName != "en"))
				Assert.IsTrue(File.Exists(Path.Combine(TestData.LocalizationDirectory, "Strings." + language.CultureName + ".resx")), language.CultureName);
		}

		[TestMethod]
		public void EveryUnitTerrainAndBuilding_HasADisplayName()
		{
			var english = ReadResx("Strings.resx");
			string Key(string prefix, string id) => prefix + new string(id.Where(char.IsLetterOrDigit).ToArray());

			foreach (var unit in TestData.UnitTypes())
				Assert.IsTrue(english.ContainsKey(Key("Unit_", unit)), unit);
			foreach (var terrain in GameData.CreateTerrains())
				Assert.IsTrue(english.ContainsKey(Key("Terrain_", terrain.Type)), terrain.Type);
			foreach (var building in GameData.BuildingTypes)
				Assert.IsTrue(english.ContainsKey(Key("Building_", building.ToString())), building.ToString());
		}

		[TestMethod]
		public void DisplayNames_InEnglish()
		{
			Assert.AreEqual("Battle Copter", DisplayNames.Unit("Battle Copter"));
			Assert.AreEqual("Bridge", DisplayNames.Terrain("BridgeSea"));
			Assert.AreEqual("Rough Sea", DisplayNames.Terrain("Rough Sea"));
			Assert.AreEqual("Headquarters", DisplayNames.Building(BuildingType.Headquarter));
			Assert.AreEqual("Instant", DisplayNames.AISpeed(AISpeed.Instant));
			Assert.AreEqual("Fast", DisplayNames.AISpeed(AISpeed.Fast));
			Assert.AreEqual("Normal", DisplayNames.AISpeed(AISpeed.Normal));
		}

		[TestMethod]
		[DataRow(GameSession.ActionMove, "Move", "Déplacer", "Mover")]
		[DataRow(GameSession.ActionAttack, "Attack", "Attaquer", "Atacar")]
		[DataRow(GameSession.ActionCapture, "Capture", "Capturer", "Capturar")]
		[DataRow(GameSession.ActionDefend, "Defend", "Défendre", "Defender")]
		[DataRow(GameSession.ActionMoveDefend, "Move and defend", "Déplacer et défendre", "Mover y defender")]
		[DataRow(GameSession.ActionMerge, "Merge", "Fusionner", "Fusionar")]
		[DataRow(GameSession.ActionBoard, "Board", "Embarquer", "Embarcar")]
		[DataRow(GameSession.ActionDrop, "Drop", "Débarquer", "Desembarcar")]
		[DataRow(GameSession.ActionCancel, "Cancel", "Annuler", "Cancelar")]
		[DataRow(GameSession.ActionEndTurn, "End turn", "Fin du tour", "Terminar turno")]
		public void DisplayNames_MenuEntries(string id, string english, string french, string spanish)
		{
			Assert.AreEqual(english, DisplayNames.Action(id));

			Languages.Apply("fr");
			Assert.AreEqual(french, DisplayNames.Action(id));

			Languages.Apply("es");
			Assert.AreEqual(spanish, DisplayNames.Action(id));
		}

		[TestMethod]
		[DataRow(Team.None, "No team", "Sans équipe", "Sin equipo")]
		[DataRow(Team.Eagles, "Eagles", "Aigles", "Águilas")]
		[DataRow(Team.Cobras, "Cobras", "Cobras", "Cobras")]
		[DataRow(Team.Wolves, "Wolves", "Loups", "Lobos")]
		[DataRow(Team.Bears, "Bears", "Ours", "Osos")]
		public void DisplayNames_Teams(Team team, string english, string french, string spanish)
		{
			Assert.AreEqual(english, DisplayNames.Team(team));

			Languages.Apply("fr");
			Assert.AreEqual(french, DisplayNames.Team(team));

			Languages.Apply("es");
			Assert.AreEqual(spanish, DisplayNames.Team(team));
		}

		[TestMethod]
		public void DisplayNames_UnknownId_FallsBackToTheId()
		{
			Assert.AreEqual("Dragon", DisplayNames.Unit("Dragon"));
			Assert.AreEqual("Lava", DisplayNames.Terrain("Lava"));
			Assert.AreEqual("Dance", DisplayNames.Action("Dance"));
		}

		[TestMethod]
		public void Apply_French_SwitchesTheText()
		{
			Languages.Apply("fr");

			Assert.AreEqual("fr", CultureInfo.CurrentUICulture.Name);
			Assert.AreEqual("Menu principal", Strings.MainMenu_Title);
			Assert.AreEqual("Infanterie", DisplayNames.Unit("Infantry"));
			Assert.AreEqual("Rapide", DisplayNames.AISpeed(AISpeed.Fast));
			Assert.AreEqual("Français", Languages.Find("fr").DisplayName);
			Assert.AreEqual("Langue du système", Languages.Find("").DisplayName);
		}

		[TestMethod]
		public void Apply_Spanish_SwitchesTheText()
		{
			Languages.Apply("es");

			Assert.AreEqual("es", CultureInfo.CurrentUICulture.Name);
			Assert.AreEqual("Menú principal", Strings.MainMenu_Title);
			Assert.AreEqual("Infantería", DisplayNames.Unit("Infantry"));
			Assert.AreEqual("Rápida", DisplayNames.AISpeed(AISpeed.Fast));
			Assert.AreEqual("Español", Languages.Find("es").DisplayName);
			Assert.AreEqual("Idioma del sistema", Languages.Find("").DisplayName);
		}

		/// <summary>"System default" on a Windows in any kind of Spanish.</summary>
		[TestMethod]
		[DataRow("es-ES")]
		[DataRow("es-MX")]
		public void RegionalSpanish_UsesTheSpanishText(string cultureName)
		{
			CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

			Assert.AreEqual("Menú principal", Strings.MainMenu_Title);
		}

		[TestMethod]
		public void Apply_SystemDefaultOrUnknown_UsesTheSystemLanguage()
		{
			var system = CultureInfo.CurrentUICulture;
			Languages.Apply("fr");

			Languages.Apply("");
			Assert.AreEqual(system, CultureInfo.CurrentUICulture);

			Languages.Apply("fr");
			Languages.Apply("xx-not-a-language");
			Assert.AreEqual(system, CultureInfo.CurrentUICulture);
		}

		[TestMethod]
		public void Find_ReturnsTheMatchingLanguageOrTheSystemDefault()
		{
			Assert.AreEqual("fr", Languages.Find("fr").CultureName);
			Assert.AreEqual("English", Languages.Find("en").NativeName);
			Assert.AreSame(Languages.Available[0], Languages.Find(null));
			Assert.AreSame(Languages.Available[0], Languages.Find("de"));
			Assert.IsNull(Languages.Available[0].NativeName);
			Assert.AreEqual("System default", Languages.Available[0].DisplayName);
		}
	}
}
