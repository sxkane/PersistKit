using System;
using System.Collections.Generic;
using PersistKit.Core;

namespace PersistKit.Serialization
{
    // 为了处理全局引用的问题，需要先全部注册，后填入数值
    public class SerializeContext
    {
        public bool EnableRef { get; }
        private readonly Dictionary<string, IDataNode> _idToNode = new();

        private readonly Dictionary<object, string> _objToId = new();
        private readonly Dictionary<string, object> _idToObj = new();

        private readonly Queue<object> _pending = new();
        private readonly HashSet<object> _enqueued = new();
        
        private int _nextId = 1;

        public SerializeContext(bool enableRef)
        {
            EnableRef = enableRef;
        }
        
        // Serialize 侧
        public string AddObject(object obj)
        {
            if (obj == null)
                return null;

            if (_objToId.TryGetValue(obj, out var id))
                return id;

            id = (_nextId++).ToString();

            _objToId[obj] = id;
            _idToObj[id] = obj;
            
            if (EnableRef)
            {
                // 防止重复 enqueue
                if (_enqueued.Add(obj))
                {
                    _pending.Enqueue(obj);
                }
            }

            return id;
        }

        public bool TryGetId(object obj, out string id)
            => _objToId.TryGetValue(obj, out id);

        public bool HasPending => _pending.Count > 0;

        public object Dequeue()
        {
            if (_pending.Count == 0)
                return null;

            return _pending.Dequeue();
        }
        
        // Deserialize 侧
        public void RegisterNode(string id, IDataNode node)
        {
            _idToNode[id] = node;
        }

        public bool TryGetNode(string id, out IDataNode node)
        {
            return _idToNode.TryGetValue(id, out node);
        }

        public void RegisterObject(string id, object obj)
        {
            if (id == null || obj == null)
                return;

            _idToObj[id] = obj;
        }

        public bool TryGetObject(string id, out object obj)
            => _idToObj.TryGetValue(id, out obj);

        public object GetOrCreate(string id, Func<object> factory)
        {
            if (_idToObj.TryGetValue(id, out var obj))
                return obj;

            obj = factory?.Invoke();

            if (obj != null)
                _idToObj[id] = obj;

            return obj;
        }
        
        // Type 判断
        public static bool IsReferenceType(Type type)
        {
            // string 特判：当作值类型
            return !type.IsValueType && type != typeof(string);
        }
    }
}