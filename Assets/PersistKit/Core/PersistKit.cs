using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using PersistKit.Formatter;
using PersistKit.ReferenceStrategy;
using PersistKit.Serialization;
using PersistKit.Settings;
using PersistKit.Settings.Options;
using PersistKit.Storage;

namespace PersistKit.Core
{
    public static class PersistKit
    {
        private sealed class PendingValue
        {
            public object Value;
            public Type DeclaredType;
            public string ReferenceMode;
        }

        private static readonly Dictionary<string, PendingValue> SaveDict = new();
        private static readonly HashSet<string> DeletedKeys = new();

        private static Encoding _encoding;
        private static IStorage _storage;
        private static string _path;
        private static readonly DefaultSerializer _serializer = new();
        private static IFormatter _formatter;
        private static bool _initialized;
        private static bool _dirty;
        private static SaveDocument _document;
        private static ReferenceMode _referenceMode;
        private static IReferenceStrategy _referenceStrategy;

        public static ObjectNode Data;

        public static void Initialize()
        {
            if (_initialized)
                return;

            var settings = PersistKitSettingsRuntime.Settings;

            _encoding = EnumConverter.GetEncoding(settings.encodingType);
            _storage = EnumConverter.GetStorage(settings.saveLocation);
            _formatter = EnumConverter.GetFormatter(settings.serializeType);
            _referenceMode = settings.referenceMode;
            _referenceStrategy = EnumConverter.GetReferenceResolver(settings.referenceMode);

            var basePath = EnumConverter.GetPath(settings.savePath, settings.directory);
            _path = $"{basePath}/{settings.fileName}";

            if (_storage.Exists(_path))
            {
                var bytes = _storage.Read(_path);
                var json = _encoding.GetString(bytes);

                Data = (ObjectNode)_formatter.Deserialize(json);
                _document = SaveDocumentMapper.FromNode(Data, GetReferenceModeString());
            }
            else
            {
                _document = SaveDocumentMapper.CreateEmpty(GetReferenceModeString());
                Data = SaveDocumentMapper.ToNode(_document);
            }

            _initialized = true;
        }

        public static void Save<T>(string key, T value)
        {
            Save(key, value, null);
        }

        public static void Save<T>(string key, T value, SaveOptions options)
        {
            EnsureInit();

            DeletedKeys.Remove(key);
            SaveDict[key] = new PendingValue
            {
                Value = value,
                DeclaredType = typeof(T),
                ReferenceMode = ResolveReferenceMode(options)
            };
            _dirty = true;
        }

        public static bool Delete(string key)
        {
            EnsureInit();

            var existed = SaveDict.ContainsKey(key) ||
                          IsLiveEntry(key, out _);

            SaveDict.Remove(key);
            DeletedKeys.Add(key);
            _dirty = true;

            return existed;
        }

        public static bool Exists(string key)
        {
            EnsureInit();

            if (DeletedKeys.Contains(key))
                return false;

            if (SaveDict.ContainsKey(key))
                return true;

            return IsLiveEntry(key, out _);
        }

        public static IReadOnlyCollection<string> GetKeys()
        {
            EnsureInit();

            var keys = new HashSet<string>();

            if (_document != null)
            {
                foreach (var kv in _document.Entries)
                {
                    if (!kv.Value.Meta.Deleted)
                        keys.Add(kv.Key);
                }
            }

            foreach (var key in SaveDict.Keys)
                keys.Add(key);

            foreach (var key in DeletedKeys)
                keys.Remove(key);

            return keys.OrderBy(static key => key).ToArray();
        }

        public static bool TryLoad<T>(string key, out T value)
        {
            EnsureInit();

            if (DeletedKeys.Contains(key))
            {
                value = default;
                return false;
            }

            if (SaveDict.TryGetValue(key, out var pending))
            {
                if (pending.Value == null)
                {
                    value = default;
                    return false;
                }

                value = (T)pending.Value;
                return true;
            }

            if (!IsLiveEntry(key, out var entry))
            {
                value = default;
                return false;
            }

            var referenceStrategy = EnumConverter.GetReferenceResolver(entry.Meta.ReferenceMode);
            value = _serializer.DeserializeEntry<T>(entry, referenceStrategy);
            return true;
        }

        public static T Load<T>(string key, T defaultValue = default)
        {
            EnsureInit();

            if (!TryLoad<T>(key, out var value))
                return defaultValue;

            return value;
        }

        public static void SaveAll()
        {
            EnsureInit();

            if (!_dirty)
                return;

            foreach (var key in DeletedKeys)
            {
                if (!_document.Entries.TryGetValue(key, out var entry))
                {
                    entry = new SaveEntry
                    {
                        Key = key
                    };
                }

                entry.Meta.Revision += 1;
                entry.Meta.Deleted = true;
                entry.Meta.ReferenceMode = GetReferenceModeString();
                entry.Meta.UpdatedAtUtcTicks = DateTime.UtcNow.Ticks;
                entry.Payload = new SavePayload
                {
                    Data = new ValueNode(null),
                    ObjectTable = null
                };

                _document.Entries[key] = entry;
            }

            foreach (var kv in SaveDict)
            {
                var key = kv.Key;
                var pending = kv.Value;
                var referenceStrategy = EnumConverter.GetReferenceResolver(pending.ReferenceMode);
                var payload = _serializer.SerializeEntry(pending.Value, pending.DeclaredType, referenceStrategy);

                _document.Entries.TryGetValue(key, out var existingEntry);

                var entry = existingEntry ?? new SaveEntry
                {
                    Key = key
                };

                entry.TypeName = ResolveTypeName(pending);
                entry.Meta.Revision = (existingEntry?.Meta.Revision ?? 0) + 1;
                entry.Meta.Deleted = false;
                entry.Meta.ReferenceMode = pending.ReferenceMode;
                entry.Meta.UpdatedAtUtcTicks = DateTime.UtcNow.Ticks;
                entry.Payload = payload;

                _document.Entries[key] = entry;
            }

            _document.Meta.DefaultReferenceMode = GetReferenceModeString();
            _document.Meta.UpdatedAtUtcTicks = DateTime.UtcNow.Ticks;

            var rootNode = SaveDocumentMapper.ToNode(_document);
            var json = _formatter.Serialize(rootNode);
            var bytes = _encoding.GetBytes(json);

            _storage.Write(_path, bytes);

            Data = rootNode;
            SaveDict.Clear();
            DeletedKeys.Clear();
            _dirty = false;
        }

        public static void Flush()
        {
            SaveAll();
        }

        private static void EnsureInit()
        {
            if (!_initialized)
                Initialize();
        }

        public static void Reset(bool reloadImmediately = false)
        {
            _initialized = false;
            _dirty = false;
            _document = null;
            _referenceStrategy = null;

            Data = null;
            _path = null;

            SaveDict.Clear();
            DeletedKeys.Clear();

            if (reloadImmediately)
                Initialize();
        }

        private static string GetReferenceModeString()
        {
            return _referenceMode.ToString().ToLowerInvariant();
        }

        private static string ResolveTypeName(PendingValue pending)
        {
            if (pending.Value != null)
                return pending.Value.GetType().AssemblyQualifiedName;

            return pending.DeclaredType?.AssemblyQualifiedName;
        }

        private static string ResolveReferenceMode(SaveOptions options)
        {
            if (options?.ReferenceModeOverride is ReferenceMode referenceMode)
                return referenceMode.ToString().ToLowerInvariant();

            return GetReferenceModeString();
        }

        private static bool IsLiveEntry(string key, out SaveEntry entry)
        {
            entry = null;

            if (_document == null || !_document.Entries.TryGetValue(key, out var candidate))
                return false;

            if (candidate.Meta.Deleted)
                return false;

            entry = candidate;
            return true;
        }
    }
}
