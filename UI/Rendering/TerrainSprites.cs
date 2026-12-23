using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// The sprite for each terrain type, kept on the drawing side so the game
	/// rules (<see cref="Terrain"/>) know nothing about graphics.
	/// </summary>
	internal sealed class TerrainSprites
	{
		/// <summary>
		/// The sprite file (under <c>Content/Terrains/Medium</c>) of each terrain type.
		/// In art.json, versions (rows) are the joins with neighbouring tiles (roads,
		/// rivers, sea coasts), numbered by <see cref="BoardRenderer"/>; frames (columns)
		/// animate water, shores and forests (#44).
		/// </summary>
		internal static readonly IReadOnlyDictionary<string, string> Files =
			new Dictionary<string, string>
			{
				{ "Plains", "Plains" },
				{ "Road", "Road" },
				{ "Wood", "Wood" },
				{ "Mountain", "Mountain" },
				{ "Wasteland", "Wasteland" },
				{ "Ruins", "Ruins" },
				{ "Sea", "Sea" },
				{ "BridgeSea", "Bridge" },
				{ "BridgeRiver", "Bridge" },
				{ "River", "River" },
				{ "Beach", "Beach" },
				{ "Rough Sea", "RoughSea" },
				{ "Mist", "Mist" },
				{ "Reef", "Reef" },
			};

		/// <summary>Milliseconds each frame of animated terrain stays on screen.</summary>
		internal const int FrameTime = 400;

		private readonly IReadOnlyDictionary<string, Sprite> _sprites;

		/// <param name="sprites">A sprite for every terrain type, by type.</param>
		public TerrainSprites(IReadOnlyDictionary<string, Sprite> sprites)
		{
			_sprites = sprites ?? throw new ArgumentNullException(nameof(sprites));
		}

		/// <summary>Loads every terrain's sprite.</summary>
		[ExcludeFromCodeCoverage(Justification = "Loads textures, which needs a graphics device.")]
		public static TerrainSprites Load(ArtLibrary art) =>
			new TerrainSprites(Files.ToDictionary(
				f => f.Key,
				f => art.Sprite("Terrains/Medium/" + f.Value, FrameTime)));

		/// <summary>The sprite drawn for a terrain type.</summary>
		/// <exception cref="KeyNotFoundException">No sprite for that type.</exception>
		public Sprite For(string terrainType) => _sprites[terrainType];

		/// <summary>The sprite drawn for a terrain.</summary>
		public Sprite For(Terrain terrain) => For(terrain.Type);

		/// <summary>
		/// The terrain type drawn underneath one that is partly see-through (roads
		/// over plains, bridges and mist over water), or null when it covers the
		/// whole tile itself.
		/// </summary>
		public static string UnderlayFor(string terrainType)
		{
			switch (terrainType)
			{
				case "Road": return "Plains";
				case "BridgeSea":
				case "Mist": return "Sea";
				case "BridgeRiver": return "River";
				default: return null;
			}
		}

		/// <summary>Size of one map tile, in pixels: the plains sprite's size.</summary>
		public Point TileSize => new Point(For("Plains").Width, For("Plains").Height);

		/// <summary>Every sprite, for example to find the tallest.</summary>
		public IEnumerable<Sprite> All => _sprites.Values;

		/// <summary>Advances the animated terrain (sea, rivers...).</summary>
		public void Update(GameTime gameTime)
		{
			foreach (var sprite in _sprites.Values)
				sprite.Update(gameTime);
		}
	}
}
