using System.Collections.Generic;

namespace PersistKit.Core
{
    public class SaveDocument
    {
        public SaveMeta Meta = new();
        public Dictionary<string, SaveEntry> Entries = new();
    }

    public class SaveMeta
    {
        public int FormatVersion = 2;
        public string Serializer = "json";
        public string DefaultReferenceMode = "off";
        public long CreatedAtUtcTicks;
        public long UpdatedAtUtcTicks;
    }

    public class SaveEntry
    {
        public string Key;
        public string TypeName;
        public SaveEntryMeta Meta = new();
        public SavePayload Payload = new();
    }

    public class SaveEntryMeta
    {
        public int Revision;
        public bool Deleted;
        public string ReferenceMode = "off";
        public long UpdatedAtUtcTicks;
    }

    public class SavePayload
    {
        public IDataNode Data;
        public ObjectNode ObjectTable;
    }
}
