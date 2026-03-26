using System;
using PersistKit.Core;
using PersistKit.Serialization;

namespace PersistKit.Types
{
    public class DoubleHandler : TypeHandler
    {
        public override Type Type { get; } = typeof(double);
        public override IDataNode Write(object value, SerializeContext ctx)
        {
            return new ValueNode((double)value);
        }

        public override object Read(IDataNode node, SerializeContext ctx)
        {
            var v = ((ValueNode)node).Value;
            return Convert.ToDouble(v);
        }
    }
}