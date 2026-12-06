using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TBS.Tests
{
	/// <summary>
	/// Keeps graphics, content loading and raw input out of the game rules (#36),
	/// so the rules stay testable and can move to their own project (#37).
	/// </summary>
	[TestClass]
	public class ArchitectureTests
	{
		/// <summary>MonoGame namespaces only the drawing and input side may use.</summary>
		private static readonly string[] UiNamespaces =
		{
			"Microsoft.Xna.Framework.Graphics",
			"Microsoft.Xna.Framework.Content",
			"Microsoft.Xna.Framework.Input",
		};

		/// <summary>Namespaces of the drawing and input side.</summary>
		private static readonly string[] UiCode = { "TBS.Screens", "TBS.ScreenManager", "TBS.Rendering", "TBS.Input" };

		/// <summary>
		/// UI classes still in the root folder; they move to the UI project in #37.
		/// </summary>
		private static readonly string[] UiClassesInTheRoot = { "TbsGame", "MouseInput", "KeyboardInput", "DebugOverlay" };

		private static bool IsUiType(Type type)
		{
			while (type.IsArray || type.IsByRef || type.IsPointer)
				type = type.GetElementType();
			if (type.IsGenericType && type.GetGenericArguments().Any(IsUiType))
				return true;
			if (type.Namespace == null)
				return false;
			return UiNamespaces.Concat(UiCode).Any(ns => type.Namespace == ns || type.Namespace.StartsWith(ns + "."))
				|| (type.Namespace == "TBS" && UiClassesInTheRoot.Contains(type.Name));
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

		private static bool IsGameRule(Type type)
		{
			var top = type;
			while (top.DeclaringType != null)
				top = top.DeclaringType;
			return top.Namespace != null
				&& top.Namespace.StartsWith("TBS")
				&& !UiCode.Any(ns => top.Namespace == ns || top.Namespace.StartsWith(ns + "."))
				&& !(top.Namespace == "TBS" && UiClassesInTheRoot.Contains(top.Name))
				&& !top.Name.StartsWith("<"); // compiler-generated
		}

		[TestMethod]
		public void GameRules_DontUseGraphicsContentOrInput()
		{
			var problems = typeof(GameSession).Assembly.GetTypes()
				.Where(IsGameRule)
				.SelectMany(t => UiTypesUsedBy(t).Select(use => t.FullName + ": " + use))
				.ToList();

			Assert.AreEqual(0, problems.Count, "Game rules use UI types:\n" + string.Join("\n", problems));
		}

		[TestMethod]
		public void TheCheck_FindsUiTypes()
		{
			// The drawing side does use them, so the check isn't vacuous.
			Assert.IsTrue(UiTypesUsedBy(typeof(TBS.Rendering.Sprite)).Any());
			Assert.IsTrue(IsUiType(typeof(TBS.Rendering.Sprite)), "our own drawing types count too (Terrain used to hold a Sprite)");
			Assert.IsTrue(IsUiType(typeof(System.Collections.Generic.List<TBS.Rendering.Sprite>)), "inside generics too");
			Assert.IsTrue(IsUiType(typeof(TbsGame)));
			Assert.IsFalse(IsUiType(typeof(Microsoft.Xna.Framework.Vector2)), "maths types are fine (#34 keeps them)");
			Assert.IsFalse(IsGameRule(typeof(TBS.Rendering.Sprite)));
			Assert.IsTrue(IsGameRule(typeof(Terrain)));
			Assert.IsTrue(IsGameRule(typeof(Unit)));
		}
	}
}
