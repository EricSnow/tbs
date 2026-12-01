using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace TBS.Localization
{
	/// <summary>
	/// The languages the game is translated into, and switching between them.
	/// </summary>
	/// <remarks>
	/// Text comes from Strings.resx (English, the neutral language) and its satellite
	/// files such as Strings.fr.resx. To add a language, add Strings.xx.resx next to
	/// Strings.resx and add an entry to <see cref="Available"/>. If the language uses
	/// characters outside Latin-1, also add them to the fonts in Content/Fonts.
	/// </remarks>
	static class Languages
	{
		public sealed class Language
		{
			public Language(string cultureName, string nativeName)
			{
				CultureName = cultureName;
				NativeName = nativeName;
			}

			/// <summary>Culture name such as "fr", or "" for the Windows display language.</summary>
			public string CultureName { get; }

			/// <summary>Name of the language in that language, or null for the system default.</summary>
			public string NativeName { get; }

			/// <summary>Text for the Options screen, in the current language.</summary>
			public string DisplayName => NativeName ?? Strings.Options_LanguageSystem;
		}

		/// <summary>
		/// Languages offered in the Options screen. The first entry follows Windows.
		/// </summary>
		public static readonly IReadOnlyList<Language> Available = new[]
		{
			new Language("", null),
			new Language("en", "English"),
			new Language("fr", "Français")
		};

		private static readonly CultureInfo SystemUICulture = CultureInfo.CurrentUICulture;

		/// <summary>
		/// The entry of <see cref="Available"/> for a saved culture name; unknown names
		/// fall back to the system default.
		/// </summary>
		public static Language Find(string cultureName)
		{
			return Available.FirstOrDefault(l => l.CultureName == (cultureName ?? ""))
				?? Available[0];
		}

		/// <summary>
		/// Switches the user interface language. Number and date formatting keep
		/// following the user's regional settings (CurrentCulture is not changed).
		/// Screens created afterwards use the new language. Unknown names (for example
		/// from a hand-edited settings file) fall back to the system default.
		/// </summary>
		public static void Apply(string cultureName)
		{
			var language = Find(cultureName);
			var culture = language.CultureName.Length == 0
				? SystemUICulture
				: CultureInfo.GetCultureInfo(language.CultureName);

			CultureInfo.DefaultThreadCurrentUICulture = culture;
			CultureInfo.CurrentUICulture = culture;
		}
	}
}
