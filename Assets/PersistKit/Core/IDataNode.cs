using System.Collections.Generic;

namespace PersistKit.Core
{
    public interface IDataNode { }

    /// <summary>
    /// 表示一个值节点（int / float / string / null）
    ///
    /// JSON示例：
    /// 123
    /// "hello"
    /// true
    /// null
    /// </summary>
    public class ValueNode : IDataNode
    {
        public object Value;

        public ValueNode(object value)
        {
            Value = value;
        }
    }

    /// <summary>
    /// 表示一个对象（类似JSON object）
    ///
    /// JSON示例：
    /// {
    ///   "hp": 100,
    ///   "name": "player"
    /// }
    ///
    /// 注意：这里只支持 string key
    /// 所以 Dictionary<TKey, TValue> 不能直接用它
    /// </summary>
    public class ObjectNode : IDataNode
    {
        public Dictionary<string, IDataNode> Fields = new();
    }

    /// <summary>
    /// 表示数组（List / Dictionary / 自定义集合）
    ///
    /// JSON示例（List）：
    /// [1, 2, 3]
    ///
    /// JSON示例（Dictionary）：
    /// [
    ///   { "key": 1, "value": "a" },
    ///   { "key": 2, "value": "b" }
    /// ]
    /// </summary>
    public class ArrayNode : IDataNode
    {
        public List<IDataNode> Items = new();
    }

    /// <summary>
    /// 表示引用（解决循环引用）
    ///
    /// JSON示例：
    /// { "$ref": "1" }
    ///
    /// 通常配合：
    /// {
    ///   "root": { "$ref": "1" },
    ///   "objects": {
    ///     "1": { "$type": "...", "hp": 100 }
    ///   }
    /// }
    /// </summary>
    public class RefNode : IDataNode
    {
        public string Id;

        public RefNode(string id)
        {
            Id = id;
        }
    }
}