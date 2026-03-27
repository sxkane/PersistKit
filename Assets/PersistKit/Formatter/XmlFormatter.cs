using System;
using System.Globalization;
using System.Text;
using System.Xml.Linq;
using PersistKit.Core;

namespace PersistKit.Formatter
{
    public class XmlFormatter : IFormatter
    {
        public byte[] Serialize(IDataNode node, Encoding encoding)
        {
            var document = new XDocument(ToXml(node, "node"));
            var text = document.ToString();
            return (encoding ?? Encoding.UTF8).GetBytes(text);
        }

        public IDataNode Deserialize(byte[] data, Encoding encoding)
        {
            var text = (encoding ?? Encoding.UTF8).GetString(data ?? Array.Empty<byte>());
            var document = XDocument.Parse(text);
            return FromXml(document.Root);
        }

        private XElement ToXml(IDataNode node, string elementName, string fieldName = null)
        {
            var element = node switch
            {
                null => new XElement(elementName, new XAttribute("kind", "value"), new XAttribute("type", "null")),
                ValueNode valueNode => ToValueElement(elementName, valueNode),
                RefNode refNode => new XElement(elementName,
                    new XAttribute("kind", "ref"),
                    new XAttribute("id", refNode.Id ?? string.Empty)),
                ObjectNode objectNode => ToObjectElement(elementName, objectNode),
                ArrayNode arrayNode => ToArrayElement(elementName, arrayNode),
                _ => new XElement(elementName, new XAttribute("kind", "value"), new XAttribute("type", "null"))
            };

            if (fieldName != null)
                element.SetAttributeValue("name", fieldName);

            return element;
        }

        private XElement ToValueElement(string elementName, ValueNode valueNode)
        {
            if (valueNode.Value == null)
                return new XElement(elementName, new XAttribute("kind", "value"), new XAttribute("type", "null"));

            var runtimeType = valueNode.Value.GetType();

            return new XElement(elementName,
                new XAttribute("kind", "value"),
                new XAttribute("type", runtimeType.AssemblyQualifiedName ?? runtimeType.FullName ?? "System.String"),
                new XText(Convert.ToString(valueNode.Value, CultureInfo.InvariantCulture) ?? string.Empty));
        }

        private XElement ToObjectElement(string elementName, ObjectNode objectNode)
        {
            var element = new XElement(elementName, new XAttribute("kind", "object"));
            foreach (var pair in objectNode.Fields)
            {
                element.Add(ToXml(pair.Value, "field", pair.Key));
            }

            return element;
        }

        private XElement ToArrayElement(string elementName, ArrayNode arrayNode)
        {
            var element = new XElement(elementName, new XAttribute("kind", "array"));
            foreach (var item in arrayNode.Items)
            {
                element.Add(ToXml(item, "item"));
            }

            return element;
        }

        private IDataNode FromXml(XElement element)
        {
            if (element == null)
                return new ValueNode(null);

            var kind = (string)element.Attribute("kind");
            return kind switch
            {
                "value" => FromValueElement(element),
                "ref" => new RefNode((string)element.Attribute("id")),
                "object" => FromObjectElement(element),
                "array" => FromArrayElement(element),
                _ => new ValueNode(null)
            };
        }

        private IDataNode FromValueElement(XElement element)
        {
            var typeName = (string)element.Attribute("type");
            if (string.IsNullOrWhiteSpace(typeName) || string.Equals(typeName, "null", StringComparison.OrdinalIgnoreCase))
                return new ValueNode(null);

            var type = Type.GetType(typeName);
            var raw = element.Value;

            if (type == null || type == typeof(string))
                return new ValueNode(raw);

            if (type == typeof(bool))
                return new ValueNode(bool.Parse(raw));
            if (type == typeof(int))
                return new ValueNode(int.Parse(raw, CultureInfo.InvariantCulture));
            if (type == typeof(float))
                return new ValueNode(float.Parse(raw, CultureInfo.InvariantCulture));
            if (type == typeof(double))
                return new ValueNode(double.Parse(raw, CultureInfo.InvariantCulture));
            if (type == typeof(long))
                return new ValueNode(long.Parse(raw, CultureInfo.InvariantCulture));
            if (type == typeof(short))
                return new ValueNode(short.Parse(raw, CultureInfo.InvariantCulture));
            if (type == typeof(byte))
                return new ValueNode(byte.Parse(raw, CultureInfo.InvariantCulture));

            return new ValueNode(raw);
        }

        private IDataNode FromObjectElement(XElement element)
        {
            var objectNode = new ObjectNode();
            foreach (var child in element.Elements("field"))
            {
                var fieldName = (string)child.Attribute("name");
                if (string.IsNullOrEmpty(fieldName))
                    continue;

                objectNode.Fields[fieldName] = FromXml(child);
            }

            return objectNode;
        }

        private IDataNode FromArrayElement(XElement element)
        {
            var arrayNode = new ArrayNode();
            foreach (var child in element.Elements("item"))
            {
                arrayNode.Items.Add(FromXml(child));
            }

            return arrayNode;
        }
    }
}
