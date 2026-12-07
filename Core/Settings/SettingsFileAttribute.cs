using System;

namespace TBS.Core.Settings
{
	/// <summary>
	/// Names the file (without extension) a settings type is saved in. Without it,
	/// the type name is used.
	/// </summary>
	[AttributeUsage(AttributeTargets.Class, Inherited = false)]
	internal sealed class SettingsFileAttribute : Attribute
	{
		public SettingsFileAttribute(string name)
		{
			Name = name;
		}

		public string Name { get; }
	}
}
