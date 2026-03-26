using System;
using PersistKit.Core;
using PersistKit.Serialization;

namespace PersistKit.Types
{
    public class BoolHandler : TypeHandler
    {
        public override Type Type { get; } = typeof(bool);
        public override IDataNode Write(object value, SerializeContext ctx)
        {
            return new ValueNode((bool)value);
        }

        public override object Read(IDataNode node, SerializeContext ctx)
        {
            return ((ValueNode)node).Value;
        }
    }
}