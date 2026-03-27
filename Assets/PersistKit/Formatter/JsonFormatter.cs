using System;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PersistKit.Core;

namespace PersistKit.Formatter
{
    public class JsonFormatter : IFormatter
    {
        public byte[] Serialize(IDataNode node, Encoding encoding)
        {
            var jToken = ToJson(node);
            var text = jToken.ToString(Formatting.Indented);
            return (encoding ?? Encoding.UTF8).GetBytes(text);
        }

        public IDataNode Deserialize(byte[] data, Encoding encoding)
        {
            var text = (encoding ?? Encoding.UTF8).GetString(data ?? Array.Empty<byte>());
            var token = JToken.Parse(text);
            return FromJson(token);
        }

        private JToken ToJson(IDataNode node)
        {
            if (node == null)
                return JValue.CreateNull();

            switch (node)
            {
                case ValueNode valueNode:
                    return valueNode.Value == null ? JValue.CreateNull() : new JValue(valueNode.Value);

                case RefNode refNode:
                    return new JObject
                    {
                        ["$ref"] = refNode.Id
                    };

                case ObjectNode objectNode:
                    var objectValue = new JObject();
                    foreach (var pair in objectNode.Fields)
                    {
                        objectValue[pair.Key] = ToJson(pair.Value);
                    }
                    return objectValue;

                case ArrayNode arrayNode:
                    var arrayValue = new JArray();
                    foreach (var item in arrayNode.Items)
                    {
                        arrayValue.Add(ToJson(item));
                    }
                    return arrayValue;

                default:
                    return JValue.CreateNull();
            }
        }

        private IDataNode FromJson(JToken token)
        {
            if (token.Type == JTokenType.Null)
                return new ValueNode(null);

            if (token is JValue value)
                return new ValueNode(value.Value);

            if (token.Type == JTokenType.Array)
            {
                var arrayNode = new ArrayNode();
                foreach (var item in (JArray)token)
                {
                    arrayNode.Items.Add(FromJson(item));
                }

                return arrayNode;
            }

            if (token.Type == JTokenType.Object)
            {
                var jsonObject = (JObject)token;
                if (jsonObject.TryGetValue("$ref", out var refToken))
                    return new RefNode(refToken.ToString());

                var objectNode = new ObjectNode();
                foreach (var property in jsonObject)
                {
                    objectNode.Fields[property.Key] = FromJson(property.Value);
                }

                return objectNode;
            }

            return new ValueNode(null);
        }
    }
}
