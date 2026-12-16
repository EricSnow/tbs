using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using TBS.Core.Maps;
using TBS.Core.Session;
using TBS.UI;
using TBS.UI.Rendering;

namespace TBS.Tests
{
	/// <summary>
	/// Keeps graphics, content loading and raw input out of the game rules (#36):
	/// nothing in TBS.Core may use them, or anything from the UI project (#37). Tile
	/// positions there are whole numbers, so nothing may use Vector2 either (#92).
	/// </summary>
	[TestClass]
	public class ArchitectureTests
	{
		/// <summary>MonoGame namespaces only the UI may use.</summary>
		private static readonly string[] UiNamespaces =
		{
			"Microsoft.Xna.Framework.Graphics",
			"Microsoft.Xna.Framework.Content",
			"Microsoft.Xna.Framework.Input",
			"TBS.UI",
		};

		private static Assembly Core => typeof(GameSession).Assembly;

		private static bool IsUiType(Type type) =>
			Involves(type, t => t.Namespace != null && UiNamespaces.Any(ns => t.Namespace == ns || t.Namespace.StartsWith(ns + ".")));

		private static bool IsFloatPosition(Type type) => Involves(type, t => t == typeof(Vector2));

		/// <summary>Whether a type, its elements or one of its type arguments is one to look for.</summary>
		private static bool Involves(Type type, Func<Type, bool> lookedFor)
		{
			while (type.IsArray || type.IsByRef || type.IsPointer)
				type = type.GetElementType();
			if (type.IsGenericType && type.GetGenericArguments().Any(t => Involves(t, lookedFor)))
				return true;
			return lookedFor(type);
		}

		private static IEnumerable<string> UiTypesUsedBy(Type type) => TypesUsedBy(type, IsUiType);

		private static IEnumerable<string> TypesUsedBy(Type type, Func<Type, bool> lookedFor)
		{
			const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
			if (type.BaseType != null && lookedFor(type.BaseType))
				yield return "base type " + type.BaseType.Name;
			foreach (var field in type.GetFields(all).Where(f => lookedFor(f.FieldType)))
				yield return "field " + field.Name;
			foreach (var property in type.GetProperties(all).Where(p => lookedFor(p.PropertyType)))
				yield return "property " + property.Name;
			foreach (var method in type.GetMethods(all).Concat<MethodBase>(type.GetConstructors(all)))
			{
				if (method is MethodInfo info && lookedFor(info.ReturnType))
					yield return "method " + method.Name + " returns " + info.ReturnType.Name;
				foreach (var parameter in method.GetParameters().Where(p => lookedFor(p.ParameterType)))
					yield return "method " + method.Name + " takes " + parameter.ParameterType.Name;
			}
		}

		[TestMethod]
		public void GameRules_DontUseGraphicsContentInputOrTheUI()
		{
			var problems = Core.GetTypes()
				.SelectMany(t => UiTypesUsedBy(t).Select(use => t.FullName + ": " + use))
				.ToList();

			Assert.AreEqual(0, problems.Count, "Game rules use UI types:\n" + string.Join("\n", problems));
		}

		[TestMethod]
		public void GameRules_HaveNoFloatPositions()
		{
			var problems = Core.GetTypes()
				.SelectMany(t => TypesUsedBy(t, IsFloatPosition).Select(use => t.FullName + ": " + use))
				.ToList();

			Assert.AreEqual(0, problems.Count, "Tile positions in the game rules are Points:\n" + string.Join("\n", problems));
		}

		[TestMethod]
		public void TheCoreProject_DoesntReferenceTheUIProject()
		{
			Assert.IsFalse(Core.GetReferencedAssemblies().Any(a => a.Name == "TBS.UI"));
		}

		[TestMethod]
		public void TheCheck_FindsUiTypes()
		{
			// The UI does use them, so the check isn't vacuous.
			Assert.IsTrue(UiTypesUsedBy(typeof(Sprite)).Any());
			Assert.IsTrue(IsUiType(typeof(Sprite)), "our own drawing types count too (Terrain used to hold a Sprite)");
			Assert.IsTrue(IsUiType(typeof(List<Sprite>)), "inside generics too");
			Assert.IsTrue(IsUiType(typeof(TbsGame)));
			Assert.IsFalse(IsUiType(typeof(Point)), "maths types are fine (#34 keeps them)");
			Assert.IsTrue(IsFloatPosition(typeof(List<Vector2?>)));
			Assert.IsFalse(IsFloatPosition(typeof(Point)));
			Assert.IsFalse(IsUiType(typeof(Terrain)));
		}
	}
}
