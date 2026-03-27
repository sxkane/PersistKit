using System;
using System.Reflection;
using PersistKit.Core;
using PersistKit.Serialization;

namespace PersistKit.Types
{
    public class ReflectionHandler : TypeHandler
    {
        public override Type Type { get; }

        public ReflectionHandler(Type type)
        {
            Type = type;
        }

        public override IDataNode Write(object value, SerializeContext ctx)
        {
            if (value == null)
                return new ValueNode(null);

            if (ctx.ReferenceStrategy.TryGetReference(value, ctx, out var referenceNode))
                return referenceNode;

            return WriteInline(value, ctx);
        }

        public IDataNode WriteInline(object value, SerializeContext ctx)
        {
            if (!ctx.EnterInline(value))
            {
                throw new InvalidOperationException(
                    $"Cycle detected while serializing type '{value.GetType().FullName}' in reference mode '{ctx.ReferenceStrategy.ModeName}'.");
            }

            try
            {
                var objNode = new ObjectNode();

                var type = value.GetType();
                objNode.Fields["$type"] = new ValueNode(type.AssemblyQualifiedName);

                var fields = type.GetFields(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                foreach (var f in fields)
                {
                    var fieldValue = f.GetValue(value);
                    var handler = TypeRegistry.Get(f.FieldType);

                    objNode.Fields[f.Name] = handler.Write(fieldValue, ctx);
                }

                return objNode;
            }
            finally
            {
                ctx.ExitInline(value);
            }
        }

        public override object Read(IDataNode node, SerializeContext ctx)
        {
            if (node is ValueNode v && v.Value == null)
                return null;

            if (node is RefNode r)
            {
                if (ctx.TryGetObject(r.Id, out var obj))
                    return obj;

                if (ctx.TryGetNode(r.Id, out var targetNode))
                {
                    var objectTypeName = ((ValueNode)((ObjectNode)targetNode).Fields["$type"]).Value.ToString();
                    var type = Type.GetType(objectTypeName);

                    obj = Activator.CreateInstance(type, true);
                    ctx.RegisterObject(r.Id, obj);

                    ReadInto(targetNode, obj, ctx);
                    return obj;
                }

                throw new Exception($"Unresolved ref: {r.Id}");
            }

            var objNode = (ObjectNode)node;

            var typeName = ((ValueNode)objNode.Fields["$type"]).Value.ToString();
            var realType = Type.GetType(typeName) ?? Type;

            var instance = Activator.CreateInstance(realType, true);

            var fields = realType.GetFields(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            foreach (var f in fields)
            {
                if (!objNode.Fields.TryGetValue(f.Name, out var fieldNode))
                    continue;

                var handler = TypeRegistry.Get(f.FieldType);
                var value = handler.Read(fieldNode, ctx);

                f.SetValue(instance, value);
            }

            return instance;
        }

        public void ReadInto(IDataNode node, object instance, SerializeContext ctx)
        {
            var objNode = (ObjectNode)node;

            var fields = instance.GetType().GetFields(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            foreach (var f in fields)
            {
                if (!objNode.Fields.TryGetValue(f.Name, out var fieldNode))
                    continue;

                var handler = TypeRegistry.Get(f.FieldType);
                var value = handler.Read(fieldNode, ctx);

                f.SetValue(instance, value);
            }
        }
    }
}
