using System;
using System.Collections.Generic;
using PersistKit.Core;
using PersistKit.Types;

namespace PersistKit.Serialization
{
    public class DefaultSerializer
    {
        public SavePayload SerializeEntry(object value, Type declaredType, bool enableReference = false)
        {
            var ctx = new SerializeContext(enableReference);
            var objectNode = new ObjectNode();
            IDataNode dataNode;

            if (value == null)
            {
                dataNode = new ValueNode(null);
            }
            else
            {
                var runtimeType = value.GetType();
                var handler = TypeRegistry.Get(runtimeType);

                if (enableReference && handler is ReflectionHandler)
                {
                    var id = ctx.AddObject(value);
                    dataNode = new RefNode(id);
                }
                else
                {
                    dataNode = handler.Write(value, ctx);
                }

                if (enableReference)
                    BuildObjectTable(ctx, objectNode);
            }

            return new SavePayload
            {
                Data = dataNode,
                ObjectTable = objectNode.Fields.Count > 0 ? objectNode : null
            };
        }

        public T DeserializeEntry<T>(SaveEntry entry, bool enableReference = false)
        {
            if (entry == null || entry.Payload == null)
                return default;

            var value = DeserializeEntry(entry.Payload, typeof(T), enableReference);
            return value == null ? default : (T)value;
        }

        public object DeserializeEntry(SavePayload payload, Type targetType, bool enableReference = false)
        {
            if (payload == null)
                return null;

            var ctx = new SerializeContext(enableReference);

            InitializeReference(payload.ObjectTable, ctx);

            var handler = TypeRegistry.Get(targetType);
            return handler.Read(payload.Data, ctx);
        }

        public IDataNode Serialize(object root, bool enableReference = false)
        {
            if (root is not Dictionary<string, object> dict)
                return new ObjectNode();
            
            var ctx = new SerializeContext(enableReference);
            
            var rootData = new ObjectNode();
            var objectNode = new ObjectNode();

            if (enableReference)
            {
                foreach (var kv in dict)
                {
                    var value = kv.Value;
                    var handler = TypeRegistry.Get(value.GetType());
                    
                    if (handler is not ReflectionHandler)
                    {
                        rootData.Fields[kv.Key] = handler.Write(kv.Value, ctx);
                    }
                    else
                    {
                        var id = ctx.AddObject(kv.Value);
                        rootData.Fields[kv.Key] = new RefNode(id);
                    }
                }

                BuildObjectTable(ctx, objectNode);
            }
            else
            {
                foreach (var kv in dict)
                {
                    var value = kv.Value;
                    var handler = TypeRegistry.Get(value.GetType());
                    rootData.Fields[kv.Key] = handler.Write(value, ctx);
                }
            }

            var dataNode = new ObjectNode();
            dataNode.Fields["root"] = rootData;
            
            if (enableReference && objectNode.Fields.Count > 0) 
                dataNode.Fields["object"] = objectNode;
            
            return dataNode;
        }
        
        public T Deserialize<T>(IDataNode node, string key, bool enableReference = false)
        {
            if (node is not ObjectNode data)
                return default;
            
            var ctx = new SerializeContext(enableReference);

            var rootData = data.Fields["root"] as ObjectNode;
            if (rootData == null)
                return default;

            InitializeReference(GetObjectTable(data), ctx);
            
            if (!rootData.Fields.TryGetValue(key, out var rootNode))
                return default;

            var handlerRoot = TypeRegistry.Get(typeof(T));
            var result = handlerRoot.Read(rootNode, ctx);

            return (T)result;
        }

        public Dictionary<string, object> DeserializeALlObject(IDataNode node, bool enableReference = false)
        {
            if (node is not ObjectNode data)
                return null;
            
            var ctx = new SerializeContext(enableReference);

            var rootData = data.Fields["root"] as ObjectNode;
            if (rootData == null)
                return null;

            InitializeReference(GetObjectTable(data), ctx);

            var result = new Dictionary<string, object>();

            foreach (var kv in rootData.Fields)
            {
                var nodeValue = kv.Value;
                
                var obj = DeserializeDynamic(nodeValue, ctx);
                result[kv.Key] = obj;
            }

            return result;
        }

        private ObjectNode GetObjectTable(ObjectNode data)
        {
            if (data == null)
                return null;

            if (!data.Fields.TryGetValue("object", out var objNodeRaw))
                return null;

            return objNodeRaw as ObjectNode;
        }

        private void InitializeReference(ObjectNode objectData, SerializeContext ctx)
        {
            if (!ctx.EnableRef)
                return;

            if (objectData == null)
                return;

            // 注册所有 Node
            foreach (var kv in objectData.Fields)
            {
                ctx.RegisterNode(kv.Key, kv.Value);
            }

            // 创建空对象
            foreach (var kv in objectData.Fields)
            {
                var objNode = kv.Value as ObjectNode;
                var typeName = ((ValueNode)objNode!.Fields["$type"]).Value.ToString();
                
                var type = Type.GetType(typeName);
                var instance = Activator.CreateInstance(type!, true);

                ctx.RegisterObject(kv.Key, instance);
            }

            // 填充字段
            foreach (var kv in objectData.Fields)
            {
                if (!ctx.TryGetObject(kv.Key, out var instance))
                    continue;

                var handler = TypeRegistry.Get(instance.GetType()) as ReflectionHandler;
                handler?.ReadInto(kv.Value, instance, ctx);
            }
        }
        
        private void BuildObjectTable(SerializeContext ctx, ObjectNode objectNode)
        {
            while (ctx.HasPending)
            {
                var obj = ctx.Dequeue();

                if (!ctx.TryGetId(obj, out var id))
                    continue;

                if (TypeRegistry.Get(obj.GetType()) is ReflectionHandler rh)
                {
                    objectNode.Fields[id] = rh.WriteInline(obj, ctx);
                }
            }
        }
        
        private object DeserializeDynamic(IDataNode node, SerializeContext ctx)
        {
            switch (node)
            {
                case ValueNode v:
                    return v.Value;

                case RefNode r:
                    if (ctx.TryGetObject(r.Id, out var obj))
                        return obj;
                    return null;

                case ObjectNode o:
                    if (o.Fields.TryGetValue("$type", out var typeNode))
                    {
                        var typeName = ((ValueNode)typeNode).Value.ToString();
                        var type = Type.GetType(typeName);

                        var handler = TypeRegistry.Get(type);
                        return handler.Read(o, ctx);
                    }
                    return null;

                case ArrayNode a:
                    var list = new List<object>();
                    foreach (var item in a.Items)
                    {
                        list.Add(DeserializeDynamic(item, ctx));
                    }
                    return list;
            }

            return null;
        }
    }
}
