using System.IO;
using System.Xml.Serialization;

namespace TBS.Core.Settings
{
	/// <summary>
	/// Reads and writes objects as XML.
	/// </summary>
	public static class Serializer
	{
		public static T Read<T>(Stream stream)
		{
			var serializer = new XmlSerializer(typeof(T));
			return (T)serializer.Deserialize(stream);
		}

		public static void Write<T>(T item, Stream stream)
		{
			var serializer = new XmlSerializer(item.GetType());
			serializer.Serialize(stream, item);
		}
	}
}
