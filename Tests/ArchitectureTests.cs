using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TBS.Core.Maps;
using TBS.Core.Session;
using TBS.UI;
using TBS.UI.Rendering;

namespace TBS.Tests
{
	/// <summary>
	/// Keeps graphics, content loading and raw input out of the game rules (#36):
	/// nothing in TBS.Core may use them, or anything from the UI project (#37).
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

		private static bool IsUiType(Type type)
		{
			while (type.IsArray || type.IsByRef || type.IsPointer)
				type = type.GetElementType();
			if (type.IsGenericType && type.GetGenericArguments().Any(IsUiType))
				return true;
			return type.Namespace != null && UiNamespaces.Any(ns => type.Namespace == ns || type.Namespace.StartsWith(ns + "."));
		}

		private static IEnumerable<string> UiTypesUsedBy(Type type)
		{
			const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
			if (type.BaseType != null && IsUiType(type.BaseType))
				yield return "base type " + type.BaseType.Name;
			foreach (var field in type.GetFields(all).Where(f => IsUiType(f.FieldType)))
				yield return "field " + field.Name;
			foreach (var property in type.GetProperties(all).Where(p => IsUiType(p.PropertyType)))
				yield return "property " + property.Name;
			foreach (var method in type.GetMethods(all).Concat<MethodBase>(type.GetConstructors(all)))
			{
				if (method is MethodInfo info && IsUiType(info.ReturnType))
					yield return "method " + method.Name + " returns " + info.ReturnType.Name;
				foreach (var parameter in method.GetParameters().Where(p => IsUiType(p.ParameterType)))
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
			Assert.IsFalse(IsUiType(typeof(Microsoft.Xna.Framework.Vector2)), "maths types are fine (#34 keeps them)");
			Assert.IsFalse(IsUiType(typeof(Terrain)));
		}
	}
}
