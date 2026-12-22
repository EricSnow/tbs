using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FakeItEasy;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core;
using TBS.Core.IO;
using TBS.UI.Rendering;

namespace TBS.Tests.UI.Rendering
{
	[TestClass]
	public class SkinStoreTests
	{
		private const string Folder = @"C:\TBS\Skins";
		private const string ArtFolder = @"C:\Game\Content";

		private readonly IFileSystem _files = A.Fake<IFileSystem>();
		private readonly SkinStore _store;

		public SkinStoreTests()
		{
			_store = new SkinStore(_files, Folder, ArtFolder);
		}

		private void SkinsAre(params string[] names)
		{
			A.CallTo(() => _files.DirectoryExists(Folder)).Returns(true);
			A.CallTo(() => _files.GetDirectories(Folder)).Returns(names.Select(n => Path.Combine(Folder, n)).ToArray());
			foreach (var name in names)
				A.CallTo(() => _files.DirectoryExists(Path.Combine(Folder, name))).Returns(true);
		}

		[TestMethod]
		public void SkinsAreKept_PerUser()
		{
			Assert.AreEqual(Path.Combine(GamePaths.SettingsDirectory, "Skins"), GamePaths.SkinsDirectory);
		}

		[TestMethod]
		public void Names_AreTheFolders_Sorted()
		{
			SkinsAre("winter", "Neon", "Autumn");

			CollectionAssert.AreEqual(new[] { "Autumn", "Neon", "winter" }, _store.GetNames());
		}

		[TestMethod]
		public void Names_WithoutASkinsFolder_AreNone()
		{
			Assert.AreEqual(0, _store.GetNames().Length);
			A.CallTo(() => _files.GetDirectories(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		public void AFolderWhoseNameASkinCantHave_IsLeftOut()
		{
			SkinsAre("#old", "Winter");

			CollectionAssert.AreEqual(new[] { "Winter" }, _store.GetNames());
			Assert.IsFalse(_store.Exists("#old"));
		}

		[TestMethod]
		public void Exists_OnlyForASkinsFolder()
		{
			SkinsAre("Winter");

			Assert.IsTrue(_store.Exists("Winter"));
			Assert.IsFalse(_store.Exists("Summer"));
			Assert.IsFalse(_store.Exists(SkinStore.Default), "the game's own art isn't a skin");
			Assert.IsFalse(_store.Exists(null));
		}

		[TestMethod]
		public void ANameThatLeavesTheSkinsFolder_IsNoSkin()
		{
			A.CallTo(() => _files.DirectoryExists(A<string>._)).Returns(true);

			Assert.IsFalse(_store.Exists(@"..\Maps"));
			Assert.IsFalse(_store.Exists(".."));
			Assert.IsFalse(_store.Exists(@"C:\Windows"));
		}

		[TestMethod]
		public void Next_GoesRoundDefaultAndEverySkin()
		{
			SkinsAre("Neon", "Winter");

			Assert.AreEqual("Neon", _store.Next(SkinStore.Default, 1));
			Assert.AreEqual("Winter", _store.Next("Neon", 1));
			Assert.AreEqual(SkinStore.Default, _store.Next("Winter", 1));
			Assert.AreEqual("Winter", _store.Next(SkinStore.Default, -1));
			Assert.AreEqual("Neon", _store.Next("Gone", 1), "a deleted skin counts as Default");
		}

		[TestMethod]
		public void Next_WithoutSkins_StaysOnDefault()
		{
			Assert.AreEqual(SkinStore.Default, _store.Next(SkinStore.Default, 1));
		}

		[TestMethod]
		public void Open_LooksInTheSkinsFolder()
		{
			var picture = new ArtPicture("Flag", "png", 11, 11, 1, 1, 0);

			_store.Open("Winter").Load(picture);

			A.CallTo(() => _files.FileExists(Path.Combine(Folder, "Winter", "Flag.png"))).MustHaveHappened();
		}

		[TestMethod]
		public void CreateDirectory_MakesTheSkinsFolder()
		{
			_store.CreateDirectory();

			A.CallTo(() => _files.CreateDirectory(Folder)).MustHaveHappenedOnceExactly();
		}

		[TestMethod]
		public void ANewSkin_HasACopyOfEveryPictureTheGameDraws()
		{
			var art = TestData.Art();
			var copies = new Dictionary<string, MemoryStream>();
			A.CallTo(() => _files.OpenRead(A<string>._)).ReturnsLazily((string path) => new MemoryStream(Contents(path)));
			A.CallTo(() => _files.Create(A<string>._)).ReturnsLazily((string path) => copies[path] = new MemoryStream());

			_store.CreateFromDefault("Winter", art);

			Assert.AreEqual(art.Pictures.Count, copies.Count);
			foreach (var picture in art.Pictures)
			{
				var file = picture.FileName.Replace('/', Path.DirectorySeparatorChar);
				var copy = Path.Combine(Folder, "Winter", file);
				CollectionAssert.AreEqual(Contents(Path.Combine(ArtFolder, file)), copies[copy].ToArray(), file);
				A.CallTo(() => _files.CreateDirectory(Path.GetDirectoryName(copy))).MustHaveHappened();
			}
		}

		/// <summary>Contents that differ for every file, to tell the copies apart.</summary>
		private static byte[] Contents(string path) => System.Text.Encoding.UTF8.GetBytes(path);

		[TestMethod]
		public void ANewSkin_CantReplaceAnother()
		{
			SkinsAre("Winter");

			Assert.ThrowsExactly<IOException>(() => _store.CreateFromDefault("Winter", TestData.Art()));
			A.CallTo(() => _files.Create(A<string>._)).MustNotHaveHappened();
		}

		[TestMethod]
		[DataRow("")]
		[DataRow(@"..\Maps")]
		[DataRow("NUL")]
		public void ANewSkin_NeedsAValidName(string name)
		{
			Assert.ThrowsExactly<ArgumentException>(() => _store.CreateFromDefault(name, TestData.Art()));
			A.CallTo(() => _files.Create(A<string>._)).MustNotHaveHappened();
		}
	}
}
