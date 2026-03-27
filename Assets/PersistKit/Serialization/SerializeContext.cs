using System;
using System.Collections.Generic;
using PersistKit.Core;
using PersistKit.ReferenceStrategy;

namespace PersistKit.Serialization
{
    public class SerializeContext
    {
        public IReferenceStrategy ReferenceStrategy { get; }

        public bool EnableRef => ReferenceStrategy?.EnableReferenceTable ?? false;

        private readonly Dictionary<string, IDataNode> _idToNode = new();
        private readonly Dictionary<object, string> _objToId = new(ReferenceEqualityComparer.Instance);
        private readonly Dictionary<string, object> _idToObj = new();
        private readonly Queue<object> _pending = new();
        private readonly HashSet<object> _enqueued = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<object> _inlineStack = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<object> _autoTracked;

        private int _nextId = 1;

        public SerializeContext(IReferenceStrategy referenceStrategy, object root = null)
        {
            ReferenceStrategy = referenceStrategy ?? new OffReferenceStrategy();

            if (ReferenceStrategy is AutoReferenceStrategy && root != null)
                _autoTracked = ReferenceGraphAnalyzer.Analyze(root);
            else
                _autoTracked = new HashSet<object>(ReferenceEqualityComparer.Instance);
        }

        public string AddObject(object obj)
        {
            if (obj == null)
                return null;

            if (_objToId.TryGetValue(obj, out var id))
                return id;

            id = (_nextId++).ToString();

            _objToId[obj] = id;
            _idToObj[id] = obj;

            if (EnableRef && ReferenceStrategy.ShouldTrack(obj, this) && _enqueued.Add(obj))
                _pending.Enqueue(obj);

            return id;
        }

        public bool TryGetId(object obj, out string id)
        {
            return _objToId.TryGetValue(obj, out id);
        }

        public bool HasPending => _pending.Count > 0;

        public object Dequeue()
        {
            if (_pending.Count == 0)
                return null;

            return _pending.Dequeue();
        }

        public bool EnterInline(object obj)
        {
            if (obj == null)
                return true;

            return _inlineStack.Add(obj);
        }

        public void ExitInline(object obj)
        {
            if (obj == null)
                return;

            _inlineStack.Remove(obj);
        }

        public bool IsInInlineStack(object obj)
        {
            return obj != null && _inlineStack.Contains(obj);
        }

        public bool ShouldAutoTrack(object obj)
        {
            return obj != null && _autoTracked.Contains(obj);
        }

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
        {
            return _idToObj.TryGetValue(id, out obj);
        }

        public object GetOrCreate(string id, Func<object> factory)
        {
            if (_idToObj.TryGetValue(id, out var obj))
                return obj;

            obj = factory?.Invoke();

            if (obj != null)
                _idToObj[id] = obj;

            return obj;
        }

        public static bool IsReferenceType(Type type)
        {
            return !type.IsValueType && type != typeof(string);
        }
    }
}
