using System;
using System.Collections;
using PersistKit.Core;
using PersistKit.Serialization;

namespace PersistKit.Types
{
    public class DictionaryHandler : TypeHandler
    {
        public override Type Type { get; }

        public DictionaryHandler(Type type)
        {
            Type = type;
        }
        
        public override IDataNode Write(object value, SerializeContext ctx)
        {
            if (value == null)
                return new ValueNode(null);

            var args = Type.GetGenericArguments();

            var keyHandler = TypeRegistry.Get(args[0]);
            var valueHandler = TypeRegistry.Get(args[1]);

            var array = new ArrayNode();

            foreach (DictionaryEntry pair in (IDictionary)value)
            {
                var item = new ObjectNode();

                item.Fields["key"] = keyHandler.Write(pair.Key, ctx);
                item.Fields["value"] = valueHandler.Write(pair.Value, ctx);

                array.Items.Add(item);
            }

            return array;
        }

        public override object Read(IDataNode node, SerializeContext ctx)
        {
            if (node is ValueNode v && v.Value == null)
                return null;

            var array = node as ArrayNode;
            if (array == null)
                return null;

            var args = Type.GetGenericArguments();

            var keyHandler = TypeRegistry.Get(args[0]);
            var valueHandler = TypeRegistry.Get(args[1]);

            var dict = (IDictionary)Activator.CreateInstance(Type);

            foreach (var itemNode in array.Items)
            {
                var obj = itemNode as ObjectNode;
                
                var key = keyHandler.Read(obj.Fields["key"], ctx);
                var value = valueHandler.Read(obj.Fields["value"], ctx);

                dict.Add(key, value);
            }

            return dict;
        }
    }
}