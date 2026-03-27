using PersistKit.Core;
using PersistKit.Serialization;

namespace PersistKit.ReferenceStrategy
{
    public sealed class AutoReferenceStrategy : IReferenceStrategy
    {
        public string ModeName => "auto";

        public bool EnableReferenceTable => true;

        public bool TryGetReference(object obj, SerializeContext ctx, out IDataNode node)
        {
            if (!ShouldTrack(obj, ctx))
            {
                node = null;
                return false;
            }

            if (ctx.TryGetId(obj, out var existing))
            {
                node = new RefNode(existing);
                return true;
            }

            node = new RefNode(ctx.AddObject(obj));
            return true;
        }

        public bool ShouldTrack(object obj, SerializeContext ctx)
        {
            return obj != null && ctx.ShouldAutoTrack(obj);
        }
    }
}
