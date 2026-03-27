using PersistKit.Core;
using PersistKit.Serialization;

namespace PersistKit.ReferenceStrategy
{
    public sealed class OffReferenceStrategy : IReferenceStrategy
    {
        public string ModeName => "off";

        public bool EnableReferenceTable => false;

        public bool TryGetReference(object obj, SerializeContext ctx, out IDataNode node)
        {
            node = null;
            return false;
        }

        public bool ShouldTrack(object obj, SerializeContext ctx)
        {
            return false;
        }
    }
}
