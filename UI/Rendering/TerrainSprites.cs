using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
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
		/// The sprite file (under <c>Content/Terrains/Medium</c>) and number of
		/// versions for each terrain type. Versions are the joins with neighbouring
		/// tiles (roads, rivers, sea coasts), numbered by <see cref="BoardRenderer"/>.
		/// </summary>
		internal static readonly IReadOnlyDictionary<string, (string File, int Versions)> Files =
			new Dictionary<string, (string, int)>
			{
				{ "Plains", ("Plains", 1) },
				{ "Road", ("Road", 16) },
				{ "Wood", ("Wood", 1) },
				{ "Mountain", ("Mountain", 1) },
				{ "Wasteland", ("Wasteland", 1) },
				{ "Ruins", ("Ruins", 1) },
				{ "Sea", ("Sea", 16) },
				{ "BridgeSea", ("Bridge", 16) },
				{ "BridgeRiver", ("Bridge", 16) },
				{ "River", ("River", 16) },
				{ "Beach", ("Beach", 1) },
				{ "Rough Sea", ("RoughSea", 1) },
				{ "Mist", ("Mist", 1) },
				{ "Reef", ("Reef", 1) },
			};

		private readonly IReadOnlyDictionary<string, Sprite> _sprites;

		/// <param name="sprites">A sprite for every terrain type, by type.</param>
		public TerrainSprites(IReadOnlyDictionary<string, Sprite> sprites)
		{
			_sprites = sprites ?? throw new ArgumentNullException(nameof(sprites));
		}

		/// <summary>Loads every terrain's sprite through the content pipeline.</summary>
		[ExcludeFromCodeCoverage(Justification = "Loads textures through the content pipeline, which needs a graphics device.")]
		public static TerrainSprites Load(ContentManager content) =>
			new TerrainSprites(Files.ToDictionary(
				f => f.Key,
				f => new Sprite(content.Load<Texture2D>("Terrains/Medium/" + f.Value.File), f.Value.Versions)));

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
