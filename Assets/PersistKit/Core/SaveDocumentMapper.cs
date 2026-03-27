using System;
using PersistKit.Core;

namespace PersistKit.Core
{
    public static class SaveDocumentMapper
    {
        public static ObjectNode ToNode(SaveDocument document)
        {
            var root = new ObjectNode();

            root.Fields["meta"] = BuildMetaNode(document.Meta);
            root.Fields["entries"] = BuildEntriesNode(document);

            return root;
        }

        public static SaveDocument FromNode(ObjectNode node, string defaultReferenceMode)
        {
            if (node == null)
                return CreateEmpty(defaultReferenceMode);

            if (node.Fields.ContainsKey("entries"))
                return ReadDocument(node, defaultReferenceMode);

            if (node.Fields.ContainsKey("root"))
                return ReadLegacyDocument(node, defaultReferenceMode);

            return CreateEmpty(defaultReferenceMode);
        }

        public static SaveDocument CreateEmpty(string defaultReferenceMode)
        {
            var now = DateTime.UtcNow.Ticks;

            return new SaveDocument
            {
                Meta = new SaveMeta
                {
                    FormatVersion = 2,
                    Serializer = "json",
                    DefaultReferenceMode = defaultReferenceMode ?? "off",
                    CreatedAtUtcTicks = now,
                    UpdatedAtUtcTicks = now
                }
            };
        }

        private static SaveDocument ReadDocument(ObjectNode node, string defaultReferenceMode)
        {
            var document = CreateEmpty(defaultReferenceMode);

            if (node.Fields.TryGetValue("meta", out var metaNode) && metaNode is ObjectNode metaObject)
                document.Meta = ReadMeta(metaObject, defaultReferenceMode);

            if (!node.Fields.TryGetValue("entries", out var entriesNode) || entriesNode is not ObjectNode entriesObject)
                return document;

            foreach (var kv in entriesObject.Fields)
            {
                if (kv.Value is not ObjectNode entryObject)
                    continue;

                var entry = ReadEntry(kv.Key, entryObject, defaultReferenceMode);
                document.Entries[kv.Key] = entry;
            }

            return document;
        }

        private static SaveDocument ReadLegacyDocument(ObjectNode node, string defaultReferenceMode)
        {
            var document = CreateEmpty(defaultReferenceMode);

            if (!node.Fields.TryGetValue("root", out var rootNode) || rootNode is not ObjectNode rootObject)
                return document;

            node.Fields.TryGetValue("object", out var objectTableNode);
            var objectTable = objectTableNode as ObjectNode;

            foreach (var kv in rootObject.Fields)
            {
                var entry = new SaveEntry
                {
                    Key = kv.Key,
                    TypeName = InferTypeName(kv.Value, objectTable),
                    Meta = new SaveEntryMeta
                    {
                        Revision = 0,
                        Deleted = false,
                        ReferenceMode = defaultReferenceMode ?? "off",
                        UpdatedAtUtcTicks = document.Meta.UpdatedAtUtcTicks
                    },
                    Payload = new SavePayload
                    {
                        Data = kv.Value,
                        ObjectTable = objectTable
                    }
                };

                document.Entries[kv.Key] = entry;
            }

            return document;
        }

        private static ObjectNode BuildMetaNode(SaveMeta meta)
        {
            var metaNode = new ObjectNode();
            metaNode.Fields["formatVersion"] = new ValueNode(meta.FormatVersion);
            metaNode.Fields["serializer"] = new ValueNode(meta.Serializer);
            metaNode.Fields["defaultReferenceMode"] = new ValueNode(meta.DefaultReferenceMode);
            metaNode.Fields["createdAtUtcTicks"] = new ValueNode(meta.CreatedAtUtcTicks);
            metaNode.Fields["updatedAtUtcTicks"] = new ValueNode(meta.UpdatedAtUtcTicks);
            return metaNode;
        }

        private static ObjectNode BuildEntriesNode(SaveDocument document)
        {
            var entriesNode = new ObjectNode();

            foreach (var kv in document.Entries)
            {
                var entry = kv.Value;
                var entryNode = new ObjectNode();
                var entryMetaNode = new ObjectNode();
                var payloadNode = new ObjectNode();

                entryNode.Fields["type"] = new ValueNode(entry.TypeName);

                entryMetaNode.Fields["revision"] = new ValueNode(entry.Meta.Revision);
                entryMetaNode.Fields["deleted"] = new ValueNode(entry.Meta.Deleted);
                entryMetaNode.Fields["referenceMode"] = new ValueNode(entry.Meta.ReferenceMode);
                entryMetaNode.Fields["updatedAtUtcTicks"] = new ValueNode(entry.Meta.UpdatedAtUtcTicks);
                entryNode.Fields["meta"] = entryMetaNode;

                payloadNode.Fields["data"] = entry.Payload.Data ?? new ValueNode(null);
                if (entry.Payload.ObjectTable != null && entry.Payload.ObjectTable.Fields.Count > 0)
                    payloadNode.Fields["object"] = entry.Payload.ObjectTable;

                entryNode.Fields["payload"] = payloadNode;

                entriesNode.Fields[kv.Key] = entryNode;
            }

            return entriesNode;
        }

        private static SaveMeta ReadMeta(ObjectNode metaNode, string defaultReferenceMode)
        {
            return new SaveMeta
            {
                FormatVersion = ReadInt(metaNode, "formatVersion", 2),
                Serializer = ReadString(metaNode, "serializer", "json"),
                DefaultReferenceMode = ReadString(metaNode, "defaultReferenceMode", defaultReferenceMode ?? "off"),
                CreatedAtUtcTicks = ReadLong(metaNode, "createdAtUtcTicks", DateTime.UtcNow.Ticks),
                UpdatedAtUtcTicks = ReadLong(metaNode, "updatedAtUtcTicks", DateTime.UtcNow.Ticks)
            };
        }

        private static SaveEntry ReadEntry(string key, ObjectNode entryNode, string defaultReferenceMode)
        {
            var entry = new SaveEntry
            {
                Key = key,
                TypeName = ReadString(entryNode, "type", null)
            };

            if (entryNode.Fields.TryGetValue("meta", out var metaNode) && metaNode is ObjectNode metaObject)
            {
                entry.Meta = new SaveEntryMeta
                {
                    Revision = ReadInt(metaObject, "revision", 0),
                    Deleted = ReadBool(metaObject, "deleted", false),
                    ReferenceMode = ReadString(metaObject, "referenceMode", defaultReferenceMode ?? "off"),
                    UpdatedAtUtcTicks = ReadLong(metaObject, "updatedAtUtcTicks", 0)
                };
            }

            if (entryNode.Fields.TryGetValue("payload", out var payloadNode) && payloadNode is ObjectNode payloadObject)
            {
                payloadObject.Fields.TryGetValue("data", out var dataNode);
                payloadObject.Fields.TryGetValue("object", out var objectNode);

                entry.Payload = new SavePayload
                {
                    Data = dataNode,
                    ObjectTable = objectNode as ObjectNode
                };
            }

            return entry;
        }

        private static string InferTypeName(IDataNode dataNode, ObjectNode objectTable)
        {
            if (dataNode is ObjectNode objectNode)
                return TryReadObjectType(objectNode);

            if (dataNode is RefNode refNode && objectTable != null &&
                objectTable.Fields.TryGetValue(refNode.Id, out var targetNode) &&
                targetNode is ObjectNode targetObject)
            {
                return TryReadObjectType(targetObject);
            }

            if (dataNode is ValueNode valueNode && valueNode.Value != null)
                return valueNode.Value.GetType().AssemblyQualifiedName;

            return null;
        }

        private static string TryReadObjectType(ObjectNode objectNode)
        {
            if (objectNode.Fields.TryGetValue("$type", out var typeNode) && typeNode is ValueNode valueNode)
                return valueNode.Value?.ToString();

            return null;
        }

        private static string ReadString(ObjectNode node, string fieldName, string defaultValue)
        {
            if (!node.Fields.TryGetValue(fieldName, out var valueNode) || valueNode is not ValueNode value)
                return defaultValue;

            return value.Value?.ToString() ?? defaultValue;
        }

        private static int ReadInt(ObjectNode node, string fieldName, int defaultValue)
        {
            if (!node.Fields.TryGetValue(fieldName, out var valueNode) || valueNode is not ValueNode value || value.Value == null)
                return defaultValue;

            return Convert.ToInt32(value.Value);
        }

        private static long ReadLong(ObjectNode node, string fieldName, long defaultValue)
        {
            if (!node.Fields.TryGetValue(fieldName, out var valueNode) || valueNode is not ValueNode value || value.Value == null)
                return defaultValue;

            return Convert.ToInt64(value.Value);
        }

        private static bool ReadBool(ObjectNode node, string fieldName, bool defaultValue)
        {
            if (!node.Fields.TryGetValue(fieldName, out var valueNode) || valueNode is not ValueNode value || value.Value == null)
                return defaultValue;

            return Convert.ToBoolean(value.Value);
        }
    }
}
