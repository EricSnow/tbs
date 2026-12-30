using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Maps;

namespace TBS.Tests.Core
{
	[TestClass]
	public class TerrainCodesTests
	{
		private static readonly Terrain[] TerrainTypes = GameData.CreateTerrains();

		[TestMethod]
		public void Code_UsesDigitsThenLetters()
		{
			Assert.AreEqual('0', TerrainCodes.Code(0));
			Assert.AreEqual('9', TerrainCodes.Code(9));
			Assert.AreEqual('a', TerrainCodes.Code(10));
			Assert.AreEqual('d', TerrainCodes.Code(13));
			Assert.AreEqual('z', TerrainCodes.Code(TerrainCodes.MaxTerrains - 1));
		}

		[TestMethod]
		[DataRow(-1)]
		[DataRow(TerrainCodes.MaxTerrains)]
		public void Code_OutsideTheCodes_Throws(int index) =>
			Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => TerrainCodes.Code(index));

		[TestMethod]
		public void EveryCode_ReadsBackAsItsIndex()
		{
			foreach (var index in Enumerable.Range(0, TerrainCodes.MaxTerrains))
			{
				Assert.IsTrue(TerrainCodes.TryIndex(TerrainCodes.Code(index), TerrainCodes.MaxTerrains, out var read));
				Assert.AreEqual(index, read);
			}
		}

		[TestMethod]
		[DataRow('/')]
		[DataRow(':')]
		[DataRow('`')]
		[DataRow('{')]
		[DataRow('A')]
		[DataRow(' ')]
		public void TryIndex_NotACode_IsRejected(char code)
		{
			Assert.IsFalse(TerrainCodes.TryIndex(code, TerrainCodes.MaxTerrains, out var index));
			Assert.AreEqual(-1, index);
		}

		[TestMethod]
		public void TryIndex_CodeBeyondTheTable_IsRejected()
		{
			Assert.IsTrue(TerrainCodes.TryIndex('c', 13, out _));
			Assert.IsFalse(TerrainCodes.TryIndex('d', 13, out var index));
			Assert.AreEqual(-1, index);
		}

		[TestMethod]
		public void CodeOf_FindsTheTerrainByTypeInAnotherTable()
		{
			var otherTable = GameData.CreateTerrains();

			Assert.AreEqual('a', TerrainCodes.CodeOf(otherTable, TerrainTypes[10]));
		}

		[TestMethod]
		public void CodeOf_TerrainMissingFromTheTable_Throws()
		{
			var withoutReef = TerrainTypes.Where(t => t.Type != "Reef").ToArray();

			Assert.ThrowsExactly<ArgumentException>(() => TerrainCodes.CodeOf(withoutReef, TerrainTypes.Single(t => t.Type == "Reef")));
		}
	}
}
