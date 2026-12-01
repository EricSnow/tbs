using System.IO;
using System.Xml.Serialization;

namespace TBS.Settings
{
	public static class Serializer
	{
		public static T Read<T>(string file)
		{
			using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read))
			{
				var serializer = new XmlSerializer(typeof(T));
				return (T)serializer.Deserialize(stream);
			}
		}

		public static void Write<T>(T item, string file)
		{
			var directory = Path.GetDirectoryName(file);
			if (!string.IsNullOrEmpty(directory))
				Directory.CreateDirectory(directory);

			// FileMode.Create truncates an existing file; OpenOrCreate would leave the tail
			// of a longer previous file behind and corrupt the XML.
			using (var stream = new FileStream(file, FileMode.Create, FileAccess.Write))
			{
				var serializer = new XmlSerializer(item.GetType());
				serializer.Serialize(stream, item);
			}
		}
	}
}
