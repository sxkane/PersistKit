using System;
using PersistKit.Core;
using PersistKit.Serialization;

namespace PersistKit.Types
{
    public class IntHandler : TypeHandler
    {
        public override Type Type { get; } =  typeof(int);
        public override IDataNode Write(object value, SerializeContext ctx)
        {
            return new ValueNode((int)value);
        }

        public override object Read(IDataNode node, SerializeContext ctx)
        {
            var v = ((ValueNode)node).Value;

            return Convert.ToInt32(v);
        }
    }
}