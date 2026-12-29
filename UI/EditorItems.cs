using System;
using System.Collections.Generic;
using System.Linq;
using TBS.Core.Editor;
using TBS.Core.Localization;
using TBS.Core.Maps;

namespace TBS.UI
{
	/// <summary>
	/// What the map editor's palette offers for each tool, in palette order: the
	/// terrains as listed, the building types, then the unit types sorted by name
	/// (ordinally, so the order doesn't change with the language). It maps a palette
	/// cell to the <see cref="EditorTools"/> choice it stands for, and back.
	/// </summary>
	internal sealed class EditorItems
	{
		private readonly Terrain[] _terrains;
		private readonly string[] _unitTypes;

		public EditorItems(Terrain[] terrains, IEnumerable<string> unitTypes)
		{
			_terrains = terrains;
			_unitTypes = unitTypes.OrderBy(t => t, StringComparer.Ordinal).ToArray();
		}

		/// <summary>The unit types in palette order.</summary>
		public IReadOnlyList<string> UnitTypes => _unitTypes;

		/// <summary>How many items the palette shows for <paramref name="tool"/> (none for the eraser).</summary>
		public int Count(EditorTool tool)
		{
			switch (tool)
			{
				case EditorTool.Terrain: return _terrains.Length;
				case EditorTool.Building: return GameData.BuildingTypes.Length;
				case EditorTool.Unit: return _unitTypes.Length;
				default: return 0;
			}
		}

		/// <summary>The most items any tool shows, so the palette keeps one size between tabs.</summary>
		public int MostItems => Enum.GetValues<EditorTool>().Max(Count);

		/// <summary>The palette index of the current tool's choice, or -1 for the eraser.</summary>
		public int SelectedIndex(EditorTools tools)
		{
			switch (tools.Tool)
			{
				case EditorTool.Terrain: return tools.Terrain;
				case EditorTool.Building: return Array.IndexOf(GameData.BuildingTypes, tools.Building);
				case EditorTool.Unit: return Array.IndexOf(_unitTypes, tools.Unit);
				default: return -1;
			}
		}

		/// <summary>Makes the item at <paramref name="index"/> the current tool's choice.</summary>
		public void Select(EditorTools tools, int index)
		{
			switch (tools.Tool)
			{
				case EditorTool.Terrain: tools.Terrain = index; break;
				case EditorTool.Building: tools.Building = GameData.BuildingTypes[index]; break;
				case EditorTool.Unit: tools.Unit = _unitTypes[index]; break;
			}
		}

		/// <summary>The name shown while the mouse is over an item.</summary>
		public string Name(EditorTool tool, int index)
		{
			switch (tool)
			{
				case EditorTool.Terrain: return DisplayNames.Terrain(_terrains[index].Type);
				case EditorTool.Building: return DisplayNames.Building(GameData.BuildingTypes[index]);
				case EditorTool.Unit: return DisplayNames.Unit(_unitTypes[index]);
				default: return string.Empty;
			}
		}
	}
}
