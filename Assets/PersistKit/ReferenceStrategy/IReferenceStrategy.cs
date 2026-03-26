using PersistKit.Core;
using PersistKit.Serialization;

namespace PersistKit.ReferenceStrategy
{
    public interface IReferenceStrategy
    {
        bool TryGetReference(object obj, SerializeContext ctx, out IDataNode node);

        bool ShouldTrack(object obj);
    }
}