using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PersistKit.Core;

namespace PersistKit.Formatter
{
    public class JsonFormatter : IFormatter
    {
        public string Serialize(IDataNode node)
        {
            var jToken = ToJson(node);
            return jToken.ToString(Formatting.Indented);
        }

        public IDataNode Deserialize(string data)
        {
            var token = JToken.Parse(data);
            return FromJson(token);
        }

        private JToken ToJson(IDataNode node)
        {
            if (node == null)
                return JValue.CreateNull();

            switch (node)
            {
                case ValueNode v:
                    return v.Value == null 
                        ? JValue.CreateNull() 
                        : new JValue(v.Value);

                case RefNode r:
                    return new JObject
                    {
                        ["$ref"] = r.Id
                    };

                case ObjectNode o:
                    var obj = new JObject();
                    foreach (var kv in o.Fields)
                    {
                        obj[kv.Key] = ToJson(kv.Value);
                    }
                    return obj;

                case ArrayNode a:
                    var arr = new JArray();
                    foreach (var item in a.Items)
                    {
                        arr.Add(ToJson(item));
                    }
                    return arr;
            }
            
            return JValue.CreateNull();
        }

        private IDataNode FromJson(JToken token)
        {
            if (token.Type == JTokenType.Null)
                return new ValueNode(null);

            // Value
            if (token is JValue value)
                return new ValueNode(value.Value);

            // Array
            if (token.Type == JTokenType.Array)
            {
                var arr = new ArrayNode();

                foreach (var item in (JArray)token)
                    arr.Items.Add(FromJson(item));

                return arr;
            }

            // Object（重点）
            if (token.Type == JTokenType.Object)
            {
                var jobj = (JObject)token;

                // 优先识别 $ref
                if (jobj.TryGetValue("$ref", out var refToken))
                {
                    return new RefNode(refToken.ToString());
                }

                // 未来可以扩展：
                // if (jobj.TryGetValue("$id", out ...))

                var obj = new ObjectNode();

                foreach (var p in jobj)
                {
                    obj.Fields[p.Key] = FromJson(p.Value);
                }

                return obj;
            }

            return new ValueNode(null);
        }
    }
}