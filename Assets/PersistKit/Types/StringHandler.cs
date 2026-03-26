using System;
using PersistKit.Core;
using PersistKit.Serialization;

namespace PersistKit.Types
{
    public class StringHandler : TypeHandler
    {
        public override Type Type { get; } = typeof(string);
        public override IDataNode Write(object value, SerializeContext ctx)
        {
            return new ValueNode((string)value);
        }

        public override object Read(IDataNode node, SerializeContext ctx)
        {
            var v = ((ValueNode)node).Value;
            return Convert.ToString(v);
        }
    }
}