using PersistKit.Core;

namespace PersistKit.Formatter
{
    public interface IFormatter
    {
        string Serialize(IDataNode node);
        IDataNode Deserialize(string data);
    }
}