using PersistKit.Core;
using PersistKit.Serialization;

namespace PersistKit.ReferenceStrategy
{
    public interface IReferenceStrategy
    {
        string ModeName { get; }

        bool EnableReferenceTable { get; }

        bool TryGetReference(object obj, SerializeContext ctx, out IDataNode node);

        bool ShouldTrack(object obj, SerializeContext ctx);
    }
}
