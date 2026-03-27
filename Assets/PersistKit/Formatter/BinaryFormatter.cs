using System.Globalization;
using System.IO;
using System.Text;
using PersistKit.Core;

namespace PersistKit.Formatter
{
    public class BinaryFormatter : IFormatter
    {
        private const byte TagNull = 0;
        private const byte TagValue = 1;
        private const byte TagObject = 2;
        private const byte TagArray = 3;
        private const byte TagRef = 4;

        public byte[] Serialize(IDataNode node, Encoding encoding)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream, Encoding.UTF8, true);

            WriteNode(writer, node);
            writer.Flush();
            return stream.ToArray();
        }

        public IDataNode Deserialize(byte[] data, Encoding encoding)
        {
            if (data == null || data.Length == 0)
                return new ValueNode(null);

            using var stream = new MemoryStream(data);
            using var reader = new BinaryReader(stream, Encoding.UTF8, true);
            return ReadNode(reader);
        }

        private void WriteNode(BinaryWriter writer, IDataNode node)
        {
            switch (node)
            {
                case null:
                    writer.Write(TagNull);
                    break;

                case ValueNode valueNode:
                    writer.Write(TagValue);
                    WriteValue(writer, valueNode.Value);
                    break;

                case ObjectNode objectNode:
                    writer.Write(TagObject);
                    writer.Write(objectNode.Fields.Count);
                    foreach (var pair in objectNode.Fields)
                    {
                        writer.Write(pair.Key ?? string.Empty);
                        WriteNode(writer, pair.Value);
                    }
                    break;

                case ArrayNode arrayNode:
                    writer.Write(TagArray);
                    writer.Write(arrayNode.Items.Count);
                    foreach (var item in arrayNode.Items)
                    {
                        WriteNode(writer, item);
                    }
                    break;

                case RefNode refNode:
                    writer.Write(TagRef);
                    writer.Write(refNode.Id ?? string.Empty);
                    break;

                default:
                    writer.Write(TagNull);
                    break;
            }
        }

        private IDataNode ReadNode(BinaryReader reader)
        {
            var tag = reader.ReadByte();
            return tag switch
            {
                TagNull => new ValueNode(null),
                TagValue => new ValueNode(ReadValue(reader)),
                TagObject => ReadObject(reader),
                TagArray => ReadArray(reader),
                TagRef => new RefNode(reader.ReadString()),
                _ => new ValueNode(null)
            };
        }

        private void WriteValue(BinaryWriter writer, object value)
        {
            if (value == null)
            {
                writer.Write(string.Empty);
                writer.Write(string.Empty);
                return;
            }

            var type = value.GetType();
            writer.Write(type.AssemblyQualifiedName ?? string.Empty);
            writer.Write(System.Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
        }

        private object ReadValue(BinaryReader reader)
        {
            var typeName = reader.ReadString();
            var raw = reader.ReadString();

            if (string.IsNullOrEmpty(typeName))
                return null;

            var type = System.Type.GetType(typeName);
            if (type == null || type == typeof(string))
                return raw;

            if (type == typeof(bool))
                return bool.Parse(raw);
            if (type == typeof(int))
                return int.Parse(raw, CultureInfo.InvariantCulture);
            if (type == typeof(float))
                return float.Parse(raw, CultureInfo.InvariantCulture);
            if (type == typeof(double))
                return double.Parse(raw, CultureInfo.InvariantCulture);
            if (type == typeof(long))
                return long.Parse(raw, CultureInfo.InvariantCulture);
            if (type == typeof(short))
                return short.Parse(raw, CultureInfo.InvariantCulture);
            if (type == typeof(byte))
                return byte.Parse(raw, CultureInfo.InvariantCulture);

            return raw;
        }

        private static ObjectNode ReadObject(BinaryReader reader)
        {
            var objectNode = new ObjectNode();
            var count = reader.ReadInt32();

            for (var index = 0; index < count; index++)
            {
                var key = reader.ReadString();
                objectNode.Fields[key] = ReadNodeStatic(reader);
            }

            return objectNode;
        }

        private static ArrayNode ReadArray(BinaryReader reader)
        {
            var arrayNode = new ArrayNode();
            var count = reader.ReadInt32();

            for (var index = 0; index < count; index++)
            {
                arrayNode.Items.Add(ReadNodeStatic(reader));
            }

            return arrayNode;
        }

        private static IDataNode ReadNodeStatic(BinaryReader reader)
        {
            var formatter = new BinaryFormatter();
            return formatter.ReadNode(reader);
        }
    }
}
