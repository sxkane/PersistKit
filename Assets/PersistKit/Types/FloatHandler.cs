using System;
using PersistKit.Core;
using PersistKit.Serialization;

namespace PersistKit.Types
{
    public class FloatHandler : TypeHandler
    {
        public override Type Type { get; } = typeof(float);
        public override IDataNode Write(object value, SerializeContext ctx)
        {
            return new ValueNode((float)value);
        }

        public override object Read(IDataNode node, SerializeContext ctx)
        {
            var v = ((ValueNode)node).Value;
            return Convert.ToSingle(v);
        }
    }
}