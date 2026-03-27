using System.Text;
using PersistKit.Core;

namespace PersistKit.Formatter
{
    /// <summary>
    /// Converts PersistKit's IDataNode tree to and from a persisted byte payload.
    /// Text-based formatters use the supplied encoding, while binary formatters can ignore it.
    /// </summary>
    public interface IFormatter
    {
        byte[] Serialize(IDataNode node, Encoding encoding);
        IDataNode Deserialize(byte[] data, Encoding encoding);
    }
}
