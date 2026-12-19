using System;
using System.IO;
using System.Linq;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.IO;
using TBS.UI.Rendering;

namespace TBS.Tests.UI.Rendering
{
	[TestClass]
	public class SkinResolverTests
	{
		private const string Folder = @"C:\Skins\Winter";

		private static readonly ArtPicture Plains = new ArtPicture("Terrains/Medium/Plains", "png", 24, 24, 1, 1, 0);
		private static readonly ArtPicture Tank = new ArtPicture("Units/Big/Tank", "png", 96, 192, 3, 6, 3);
		private static readonly ArtPicture Preview = new ArtPicture("Units/Preview/Tank", "png", 72, 48, 3, 2, 1);

		private readonly IFileSystem _files = A.Fake<IFileSystem>();
		private readonly SkinResolver _skin;

		public SkinResolverTests()
		{
			_skin = new SkinResolver(_files, Folder);
		}

		private void SkinHas(string file, byte[] contents)
		{
			var path = Path.Combine(Folder, file);
			A.CallTo(() => _files.FileExists(path)).Returns(true);
			A.CallTo(() => _files.OpenRead(path)).ReturnsLazily(() => new MemoryStream(contents));
		}

		private void AssertRefused(ArtPicture picture, SkinProblemKind kind, Point? size = null)
		{
			Assert.IsNull(_skin.Load(picture), "the original is used");
			Assert.AreEqual(new SkinProblem(picture, kind, size), _skin.Problems.Single());
		}

		[TestMethod]
		public void APictureTheSkinReplaces_IsTheSkins()
		{
			var file = TestData.PngHeader(24, 24);
			SkinHas(@"Terrains\Medium\Plains.png", file);

			CollectionAssert.AreEqual(file, _skin.Load(Plains));
			Assert.AreEqual(0, _skin.Problems.Count);
		}

		[TestMethod]
		public void APictureTheSkinLeavesOut_IsTheOriginal()
		{
			Assert.IsNull(_skin.Load(Plains));
			Assert.AreEqual(0, _skin.Problems.Count);
		}

		[TestMethod]
		[DataRow("jpg")]
		[DataRow("jpeg")]
		public void AnotherKindOfFile_IsRefused(string extension)
		{
			SkinHas(@"Terrains\Medium\Plains." + extension, TestData.PngHeader(24, 24));

			AssertRefused(Plains, SkinProblemKind.WrongExtension);
		}

		[TestMethod]
		public void AFileThatIsTooBig_IsRefused()
		{
			SkinHas(@"Terrains\Medium\Plains.png", TestData.PngHeader(24, 24).Concat(new byte[SkinResolver.MaxFileSize]).ToArray());

			AssertRefused(Plains, SkinProblemKind.TooBig);
		}

		[TestMethod]
		public void TheLargestFileAllowed_IsUsed()
		{
			var start = TestData.PngHeader(24, 24);
			SkinHas(@"Terrains\Medium\Plains.png", start.Concat(new byte[SkinResolver.MaxFileSize - start.Length]).ToArray());

			Assert.IsNotNull(_skin.Load(Plains));
		}

		[TestMethod]
		public void AFileThatIsntAPicture_IsRefused()
		{
			SkinHas(@"Terrains\Medium\Plains.png", new byte[] { 1, 2, 3 });

			AssertRefused(Plains, SkinProblemKind.Unreadable);
		}

		[TestMethod]
		public void AFileThatCantBeOpened_IsRefused()
		{
			foreach (var error in new Exception[] { new IOException("in use"), new UnauthorizedAccessException() })
			{
				var skin = new SkinResolver(_files, Folder);
				A.CallTo(() => _files.FileExists(A<string>._)).Returns(true);
				A.CallTo(() => _files.OpenRead(A<string>._)).Throws(error);

				Assert.IsNull(skin.Load(Plains));
				Assert.AreEqual(new SkinProblem(Plains, SkinProblemKind.Unreadable), skin.Problems.Single());
			}
		}

		[TestMethod]
		public void TakingTheProblems_EmptiesTheList()
		{
			_skin.ReportUnreadable(Plains);

			Assert.AreEqual(1, _skin.TakeProblems().Count);
			Assert.AreEqual(0, _skin.Problems.Count);
			Assert.AreEqual(0, _skin.TakeProblems().Count);
		}

		[TestMethod]
		public void AFileThatDoesntDecode_CanBeReported()
		{
			_skin.ReportUnreadable(Plains);

			Assert.AreEqual(new SkinProblem(Plains, SkinProblemKind.Unreadable), _skin.Problems.Single());
		}

		[TestMethod]
		[DataRow(48, 48)]
		[DataRow(24, 25)]
		[DataRow(23, 24)]
		[DataRow(24, 60, DisplayName = "only unit sheets may have more colours")]
		public void APictureOfAnotherSize_IsRefused(int width, int height)
		{
			SkinHas(@"Terrains\Medium\Plains.png", TestData.PngHeader(width, height));

			AssertRefused(Plains, SkinProblemKind.WrongSize, new Point(width, height));
		}

		[TestMethod]
		[DataRow(192, true, DisplayName = "red and blue")]
		[DataRow(480, true, DisplayName = "all five colours")]
		[DataRow(288, false, DisplayName = "three colours")]
		[DataRow(96, false, DisplayName = "only red")]
		public void AUnitSheet_HasTwoColoursOrAll(int height, bool used)
		{
			SkinHas(@"Units\Big\Tank.png", TestData.PngHeader(96, height));

			Assert.AreEqual(used, _skin.Load(Tank) != null);
			Assert.AreEqual(used ? 0 : 1, _skin.Problems.Count);
		}

		[TestMethod]
		public void APreviewSheet_MayHaveAllFiveColours()
		{
			SkinHas(@"Units\Preview\Tank.png", TestData.PngHeader(72, 120));

			Assert.IsNotNull(_skin.Load(Preview));
		}

		[TestMethod]
		public void EveryPictureOfTheGame_IsAccepted()
		{
			// "New skin from default" copies these, so a new skin must not have problems.
			var skin = new SkinResolver(PhysicalFileSystem.Instance, TestData.ArtDirectory);
			foreach (var picture in TestData.Art().Pictures)
				Assert.IsNotNull(skin.Load(picture), picture.FileName);
			Assert.AreEqual(0, skin.Problems.Count);
		}
	}
}
