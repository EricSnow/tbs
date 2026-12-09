using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.UI.Rendering;

namespace TBS.Tests.UI.Rendering
{
	[TestClass]
	public class TerrainSpritesTests
	{
		/// <summary>A sprite with no texture: 24 pixels wide, as tall as asked, one row per version.</summary>
		private static Sprite Fake(int height, int versions = 1) => new Sprite(null, 24, height * versions, versions, 1, 100, 0);

		private static TerrainSprites Sprites() =>
			new TerrainSprites(TerrainSprites.Files.ToDictionary(f => f.Key, f => Fake(f.Key == "Mountain" ? 32 : 24, f.Value.Versions)));

		[TestMethod]
		public void EveryTerrainType_HasASpriteFile()
		{
			CollectionAssert.AreEquivalent(
				GameData.CreateTerrains().Select(t => t.Type).ToList(),
				TerrainSprites.Files.Keys.ToList());
		}

		[TestMethod]
		public void JoiningTerrain_Has16Versions()
		{
			foreach (var type in new[] { "Road", "Sea", "River", "BridgeSea", "BridgeRiver" })
				Assert.AreEqual(16, TerrainSprites.Files[type].Versions, type);
			Assert.AreEqual(1, TerrainSprites.Files["Plains"].Versions);
			Assert.AreEqual("Bridge", TerrainSprites.Files["BridgeSea"].File, "both bridges share one sheet");
			Assert.AreEqual("Bridge", TerrainSprites.Files["BridgeRiver"].File);
		}

		[TestMethod]
		public void WaterShoresAndForests_HaveThreeFrames_TheRestOne()
		{
			var animated = new[] { "Sea", "Beach", "Reef", "Rough Sea", "Wood" };
			foreach (var file in TerrainSprites.Files)
				Assert.AreEqual(animated.Contains(file.Key) ? 3 : 1, file.Value.Frames, file.Key);
		}

		[TestMethod]
		public void AnimatedTerrain_AllMoveTogether()
		{
			// One sprite per terrain type, so every sea tile shows the same frame.
			var sea = new Sprite(null, 72, 24 * 16, 16, 3, TerrainSprites.FrameTime, 0);
			var beach = new Sprite(null, 72, 24, 1, 3, TerrainSprites.FrameTime, 0);
			var sprites = new TerrainSprites(new Dictionary<string, Sprite> { { "Sea", sea }, { "Beach", beach } });

			sprites.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(TerrainSprites.FrameTime)));

			Assert.AreEqual(new Rectangle(24, 0, 24, 24), sea.SourceRectangle(0));
			Assert.AreEqual(new Rectangle(24, 0, 24, 24), beach.SourceRectangle(0));
			Assert.AreEqual(24, sea.Width, "a frame is one tile wide");
		}

		[TestMethod]
		public void For_FindsTheSpriteOfATerrain()
		{
			var sprites = Sprites();
			var terrains = GameData.CreateTerrains();

			Assert.AreSame(sprites.For("Mountain"), sprites.For(terrains[3]));
			Assert.AreEqual(32, sprites.For("Mountain").Height);
			Assert.ThrowsExactly<KeyNotFoundException>(() => sprites.For("Lava"));
		}

		[TestMethod]
		public void UnderlayFor_IsWhatShowsThrough()
		{
			Assert.AreEqual("Plains", TerrainSprites.UnderlayFor("Road"));
			Assert.AreEqual("Sea", TerrainSprites.UnderlayFor("BridgeSea"));
			Assert.AreEqual("Sea", TerrainSprites.UnderlayFor("Mist"));
			Assert.AreEqual("River", TerrainSprites.UnderlayFor("BridgeRiver"));
			Assert.IsNull(TerrainSprites.UnderlayFor("Plains"));
			Assert.IsNull(TerrainSprites.UnderlayFor("Sea"));
		}

		[TestMethod]
		public void TileSize_IsThePlainsSpriteSize()
		{
			Assert.AreEqual(new Point(24, 24), Sprites().TileSize);
		}

		[TestMethod]
		public void All_HasEverySprite()
		{
			Assert.AreEqual(TerrainSprites.Files.Count, Sprites().All.Count());
		}

		[TestMethod]
		public void Update_AnimatesEverySprite()
		{
			var sea = new Sprite(null, 30, 10, 1, 3, 100, 0);
			var sprites = new TerrainSprites(new Dictionary<string, Sprite> { { "Sea", sea } });

			sprites.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromMilliseconds(120)));

			Assert.AreEqual(10, sea.SourceRectangle().X, "the second frame after 120 ms");
		}

		[TestMethod]
		public void NeedsSprites()
		{
			Assert.ThrowsExactly<ArgumentNullException>(() => new TerrainSprites(null));
		}
	}
}
