using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.UI.Rendering;

namespace TBS.Tests.UI.Rendering
{
	[TestClass]
	public class ArtManifestTests
	{
		private const string Sea = "{ \"path\": \"Terrains/Sea\", \"extension\": \"png\", \"width\": 72, \"height\": 384, \"frames\": 3, \"versions\": 16 }";
		private const string Tank = "{ \"path\": \"Units/Tank\", \"extension\": \"png\", \"width\": 96, \"height\": 192, \"frames\": 3, \"versions\": 6, \"rowsPerColour\": 3 }";

		private static string Manifest(string pictures, string unused = "") =>
			$"{{ \"pictures\": [ {pictures} ], \"unused\": [ {unused} ] }}";

		private static void AssertRefused(string json, string message)
		{
			Assert.AreEqual(message, Assert.ThrowsExactly<InvalidDataException>(() => ArtManifest.Parse(json)).Message);
		}

		// ---- Reading ----

		[TestMethod]
		public void Parse_ReadsEveryPicture()
		{
			var art = ArtManifest.Parse(Manifest(Sea + ", " + Tank, "\"Old.png\""));

			CollectionAssert.AreEqual(new[]
			{
				new ArtPicture("Terrains/Sea", "png", 72, 384, 3, 16, 0),
				new ArtPicture("Units/Tank", "png", 96, 192, 3, 6, 3)
			}, art.Pictures.ToArray());
			CollectionAssert.AreEqual(new[] { "Old.png" }, art.Unused.ToArray());
		}

		[TestMethod]
		public void For_FindsAPictureByItsPath()
		{
			var art = ArtManifest.Parse(Manifest(Sea + ", " + Tank));

			Assert.AreEqual("Units/Tank.png", art.For("Units/Tank").FileName);
			Assert.AreEqual("art.json has no picture \"Units/Dragon\".", Assert.ThrowsExactly<KeyNotFoundException>(() => art.For("Units/Dragon")).Message);
		}

		[TestMethod]
		public void Parse_NeedsBothLists()
		{
			AssertRefused("{ \"unused\": [] }", "art.json needs a list called \"pictures\".");
			AssertRefused("{ \"pictures\": [] }", "art.json needs a list called \"unused\".");
			AssertRefused("{ \"pictures\": 3, \"unused\": [] }", "art.json needs a list called \"pictures\".");
		}

		[TestMethod]
		public void Parse_RefusesAPictureTwice()
		{
			// Windows ignores the case of file names, so these are the same file.
			AssertRefused(Manifest(Sea + ", " + Sea.Replace("Sea", "SEA")), "art.json has the picture \"Terrains/Sea\" twice.");
		}

		[TestMethod]
		[DataRow("\"path\": \"Terrains/Sea\", ", "", "art.json: picture 1 has no \"path\".")]
		[DataRow("\"path\": \"Terrains/Sea\"", "\"path\": \" \"", "art.json: picture 1: \"path\" must be a text, not \" \".")]
		[DataRow("\"path\": \"Terrains/Sea\"", "\"path\": 7", "art.json: picture 1: \"path\" must be a text, not 7.")]
		[DataRow("\"extension\": \"png\", ", "", "art.json: picture \"Terrains/Sea\" has no \"extension\".")]
		[DataRow("\"png\"", "\"gif\"", "art.json: picture \"Terrains/Sea\": \"extension\" must be png or jpg, not \"gif\".")]
		[DataRow("72", "0", "art.json: picture \"Terrains/Sea\": \"width\" must be a whole number, 1 or more, not 0.")]
		[DataRow("72", "7.5", "art.json: picture \"Terrains/Sea\": \"width\" must be a whole number, 1 or more, not 7.5.")]
		[DataRow("72", "\"wide\"", "art.json: picture \"Terrains/Sea\": \"width\" must be a whole number, 1 or more, not \"wide\".")]
		[DataRow("72", "73", "art.json: picture \"Terrains/Sea\": 73 pixels can't be 3 frames wide.")]
		[DataRow("384", "385", "art.json: picture \"Terrains/Sea\": 385 pixels can't be 16 versions tall.")]
		[DataRow("\"versions\": 16", "\"versions\": 16, \"rowsPerColour\": 3", "art.json: picture \"Terrains/Sea\": 16 versions aren't 2 colours of 3 rows.")]
		public void Parse_SaysWhatIsWrongWithAPicture(string correct, string wrong, string message)
		{
			AssertRefused(Manifest(Sea.Replace(correct, wrong)), message);
		}

		// ---- The manifest and the pictures the game ships with ----

		[TestMethod]
		public void EveryPictureFile_IsInTheManifest()
		{
			// Compares the case too, which Windows would ignore but other systems don't.
			var art = TestData.Art();
			var files = new[] { "*.png", "*.jpg" }
				.SelectMany(pattern => Directory.GetFiles(TestData.ArtDirectory, pattern, SearchOption.AllDirectories))
				.Select(file => Path.GetRelativePath(TestData.ArtDirectory, file).Replace('\\', '/'))
				.Order(StringComparer.Ordinal);
			var listed = art.Pictures.Select(p => p.FileName).Concat(art.Unused).Order(StringComparer.Ordinal);

			Assert.AreEqual(string.Join("\n", files), string.Join("\n", listed));
		}

		[TestMethod]
		public void EveryPicture_HasTheSizeInTheManifest()
		{
			foreach (var picture in TestData.Art().Pictures)
				Assert.AreEqual(new Point(picture.Width, picture.Height), ImageHeader.ReadSize(File.ReadAllBytes(TestData.ArtFile(picture))), picture.FileName);
		}

		[TestMethod]
		public void EveryTerrainBuildingAndUnit_HasItsPictures()
		{
			var art = TestData.Art();
			foreach (var terrain in TerrainSprites.Files)
			{
				var picture = art.For("Terrains/Medium/" + terrain.Value.File);
				Assert.AreEqual(terrain.Value.Versions, picture.Versions, terrain.Key);
				Assert.AreEqual(terrain.Value.Frames, picture.Frames, terrain.Key);
			}
			foreach (var building in GameData.BuildingTypes)
				Assert.AreEqual((6, 4), (art.For("Buildings/" + building).Versions, art.For("Buildings/" + building).Frames), building.ToString());
			foreach (var unit in UnitSpriteFiles.Names.Values)
				foreach (var (folder, rows) in new[] { ("Big", 3), ("Small", 3), ("Preview", 1) })
				{
					var picture = art.For($"Units/{folder}/{unit}");
					Assert.AreEqual((rows, 3), (picture.RowsPerColour, picture.Frames), picture.Path);
				}
		}
	}
}
