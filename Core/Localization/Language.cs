namespace TBS.Core.Localization
{
	/// <summary>A language the game can be shown in.</summary>
	public sealed class Language
	{
		internal Language(string cultureName, string nativeName)
		{
			CultureName = cultureName;
			NativeName = nativeName;
		}

		/// <summary>Culture name such as "fr", or "" for the Windows display language.</summary>
		public string CultureName { get; }

		/// <summary>Name of the language in that language, or null for the system default.</summary>
		internal string NativeName { get; }

		/// <summary>Text for the Options screen, in the current language.</summary>
		public string DisplayName => NativeName ?? Strings.Options_LanguageSystem;
	}
}
