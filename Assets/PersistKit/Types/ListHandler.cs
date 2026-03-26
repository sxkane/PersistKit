using System;
using System.Collections;
using PersistKit.Core;
using PersistKit.Serialization;

namespace PersistKit.Types
{
    public class ListHandler : TypeHandler
    {
        public override Type Type { get; }
        
        public ListHandler(Type type)
        {
            Type = type;
        }
        
        public override IDataNode Write(object value, SerializeContext ctx)
        {
            var array = new ArrayNode();

            var elementType = Type.GetGenericArguments()[0];
            var handler = TypeRegistry.Get(elementType);

            foreach (var item in (IEnumerable)value)
            {
                array.Items.Add(handler.Write(item, ctx));
            }

            return array;
        }

        public override object Read(IDataNode node, SerializeContext ctx)
        {
            if (node is not ArrayNode array)
                return null;

            var elementType = Type.GetGenericArguments()[0];
            var list = (IList)Activator.CreateInstance(Type);
            var handler = TypeRegistry.Get(elementType);
            
            foreach (var child in array.Items)
            {
                object value = handler.Read(child, ctx);   
                list.Add(value);
            }

            return list;
        }
    }
}