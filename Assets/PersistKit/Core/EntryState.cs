namespace PersistKit.Core
{
    public enum EntryState
    {
        Missing,
        Persisted,
        Deleted,
        PendingCreate,
        PendingUpdate,
        PendingDelete,
        PendingRestore
    }
}
