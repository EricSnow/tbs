using System;
using System.Buffers.Binary;
using Microsoft.Xna.Framework;

namespace TBS.UI.Rendering
{
	/// <summary>
	/// Reads a picture's size from the start of its file, without decoding it and so
	/// without a graphics device (#139).
	/// </summary>
	internal static class ImageHeader
	{
		/// <summary>The signature every PNG starts with, then its first chunk: 13 bytes of header.</summary>
		private static ReadOnlySpan<byte> PngStart => new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52 };

		/// <summary>The size in pixels of a PNG or JPEG file, or null when it is neither or is damaged.</summary>
		public static Point? ReadSize(ReadOnlySpan<byte> file)
		{
			if (file.StartsWith(PngStart))
				return PngSize(file.Slice(PngStart.Length));
			if (file.Length >= 2 && file[0] == 0xFF && file[1] == 0xD8)
				return JpegSize(file.Slice(2));
			return null;
		}

		private static Point? PngSize(ReadOnlySpan<byte> header)
		{
			if (header.Length < 8)
				return null;
			return Size(BinaryPrimitives.ReadInt32BigEndian(header), BinaryPrimitives.ReadInt32BigEndian(header.Slice(4)));
		}

		/// <summary>
		/// Goes through the segments, each a marker (0xFF and its type) and a length, up
		/// to the "start of frame", which has the size.
		/// </summary>
		private static Point? JpegSize(ReadOnlySpan<byte> segments)
		{
			while (segments.Length >= 4 && segments[0] == 0xFF)
			{
				var type = segments[1];
				if (type == 0xFF)
				{
					// A marker may have extra 0xFF bytes in front of it.
					segments = segments.Slice(1);
					continue;
				}
				// The length counts its own two bytes, but not the marker.
				var length = BinaryPrimitives.ReadUInt16BigEndian(segments.Slice(2));
				if (length < 2 || segments.Length < 2 + length)
					return null;
				if (IsStartOfFrame(type))
					return length < 7 ? null : Size(BinaryPrimitives.ReadUInt16BigEndian(segments.Slice(7)), BinaryPrimitives.ReadUInt16BigEndian(segments.Slice(5)));
				segments = segments.Slice(2 + length);
			}
			return null;
		}

		/// <summary>0xC0 to 0xCF, except three that mean other things: Huffman tables, a reserved one and arithmetic coding.</summary>
		private static bool IsStartOfFrame(byte type) => type >= 0xC0 && type <= 0xCF && type != 0xC4 && type != 0xC8 && type != 0xCC;

		private static Point? Size(int width, int height) => width > 0 && height > 0 ? new Point(width, height) : null;
	}
}
