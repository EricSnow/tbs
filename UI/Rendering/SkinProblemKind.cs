namespace TBS.UI.Rendering
{
	/// <summary>Why a skin's file can't be used.</summary>
	internal enum SkinProblemKind
	{
		/// <summary>The original is a PNG and the skin has a JPEG, or the other way round.</summary>
		WrongExtension,

		/// <summary>The file is larger than <see cref="SkinResolver.MaxFileSize"/>.</summary>
		TooBig,

		/// <summary>The file can't be opened, or isn't a picture.</summary>
		Unreadable,

		/// <summary>The picture doesn't have the original's size, so it would be cut wrongly.</summary>
		WrongSize
	}
}
