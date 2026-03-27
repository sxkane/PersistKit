using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using PersistKit.Formatter;
using PersistKit.ReferenceStrategy;
using PersistKit.Serialization;
using PersistKit.Settings;
using PersistKit.Settings.Options;
using PersistKit.Storage;

namespace PersistKit.Core
{
    /// <summary>
    /// High-level facade for PersistKit's runtime document/session workflow.
    /// It owns initialization, pending entry state, commit/compact operations and sync/async APIs.
    /// </summary>
    public static class PersistKit
    {
        /// <summary>
        /// In-memory pending change for one key before SaveAll/SaveAllAsync commits it into SaveDocument.
        /// </summary>
        private sealed class PendingValue
        {
            public object Value;
            public Type DeclaredType;
            public string ReferenceMode;
        }

        private static readonly Dictionary<string, PendingValue> SaveDict = new();
        private static readonly HashSet<string> DeletedKeys = new();
        private static readonly SemaphoreSlim CommitLock = new(1, 1);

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
                Data = (ObjectNode)_formatter.Deserialize(bytes, _encoding);
                _document = SaveDocumentMapper.FromNode(Data, GetReferenceModeString());
            }
            else
            {
                _document = SaveDocumentMapper.CreateEmpty(GetReferenceModeString());
                Data = SaveDocumentMapper.ToNode(_document);
            }

            _initialized = true;
        }

        public static async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            if (_initialized)
                return;

            await CommitLock.WaitAsync(cancellationToken);
            try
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

                if (await _storage.ExistsAsync(_path, cancellationToken))
                {
                    var bytes = await _storage.ReadAsync(_path, cancellationToken);
                    Data = (ObjectNode)_formatter.Deserialize(bytes, _encoding);
                    _document = SaveDocumentMapper.FromNode(Data, GetReferenceModeString());
                }
                else
                {
                    _document = SaveDocumentMapper.CreateEmpty(GetReferenceModeString());
                    Data = SaveDocumentMapper.ToNode(_document);
                }

                _initialized = true;
            }
            finally
            {
                CommitLock.Release();
            }
        }

        public static void Save<T>(string key, T value)
        {
            Save(key, value, null);
        }

        public static void Save<T>(string key, T value, SaveOptions options)
        {
            EnsureInit();

            CommitLock.Wait();
            try
            {
                DeletedKeys.Remove(key);
                SaveDict[key] = new PendingValue
                {
                    Value = value,
                    DeclaredType = typeof(T),
                    ReferenceMode = ResolveReferenceMode(options)
                };

                UpdateDirtyFlag();
            }
            finally
            {
                CommitLock.Release();
            }
        }

        public static bool Delete(string key)
        {
            EnsureInit();

            CommitLock.Wait();
            try
            {
                var state = GetEntryStateCore(key);

                switch (state)
                {
                    case EntryState.PendingCreate:
                        SaveDict.Remove(key);
                        break;

                    case EntryState.PendingRestore:
                        SaveDict.Remove(key);
                        break;

                    case EntryState.PendingUpdate:
                    case EntryState.Persisted:
                        SaveDict.Remove(key);
                        DeletedKeys.Add(key);
                        break;

                    case EntryState.PendingDelete:
                    case EntryState.Deleted:
                    case EntryState.Missing:
                        return false;
                }

                UpdateDirtyFlag();
                return true;
            }
            finally
            {
                CommitLock.Release();
            }
        }

        public static bool Exists(string key)
        {
            EnsureInit();

            return GetEntryState(key) is EntryState.Persisted
                or EntryState.PendingCreate
                or EntryState.PendingUpdate
                or EntryState.PendingRestore;
        }

        public static IReadOnlyCollection<string> GetKeys()
        {
            EnsureInit();

            var keys = new HashSet<string>();

            if (_document != null)
            {
                foreach (var key in _document.Entries.Keys)
                {
                    if (Exists(key))
                        keys.Add(key);
                }
            }

            foreach (var key in SaveDict.Keys)
            {
                if (Exists(key))
                    keys.Add(key);
            }

            return keys.OrderBy(static key => key).ToArray();
        }

        public static EntryState GetEntryState(string key)
        {
            EnsureInit();

            CommitLock.Wait();
            try
            {
                return GetEntryStateCore(key);
            }
            finally
            {
                CommitLock.Release();
            }
        }

        public static bool TryLoad<T>(string key, out T value)
        {
            EnsureInit();

            CommitLock.Wait();
            try
            {
                var state = GetEntryStateCore(key);
                if (state is EntryState.Missing or EntryState.Deleted or EntryState.PendingDelete)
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

                if (!TryGetEntry(key, out var entry))
                {
                    value = default;
                    return false;
                }

                var referenceStrategy = EnumConverter.GetReferenceResolver(entry.Meta.ReferenceMode);
                value = _serializer.DeserializeEntry<T>(entry, referenceStrategy);
                return true;
            }
            finally
            {
                CommitLock.Release();
            }
        }

        public static async Task<(bool success, T value)> TryLoadAsync<T>(string key, CancellationToken cancellationToken = default)
        {
            await EnsureInitAsync(cancellationToken);

            await CommitLock.WaitAsync(cancellationToken);
            try
            {
                var state = GetEntryStateCore(key);
                if (state is EntryState.Missing or EntryState.Deleted or EntryState.PendingDelete)
                    return (false, default);

                if (SaveDict.TryGetValue(key, out var pending))
                {
                    if (pending.Value == null)
                        return (false, default);

                    return (true, (T)pending.Value);
                }

                if (!TryGetEntry(key, out var entry))
                    return (false, default);

                var referenceStrategy = EnumConverter.GetReferenceResolver(entry.Meta.ReferenceMode);
                var value = _serializer.DeserializeEntry<T>(entry, referenceStrategy);
                return (true, value);
            }
            finally
            {
                CommitLock.Release();
            }
        }

        public static T Load<T>(string key, T defaultValue = default)
        {
            EnsureInit();

            return !TryLoad<T>(key, out var value) ? defaultValue : value;
        }

        public static async Task<T> LoadAsync<T>(string key, T defaultValue = default, CancellationToken cancellationToken = default)
        {
            var result = await TryLoadAsync<T>(key, cancellationToken);
            return result.success ? result.value : defaultValue;
        }

        public static void SaveAll()
        {
            EnsureInit();

            CommitLock.Wait();
            try
            {
                SaveAllCore();
            }
            finally
            {
                CommitLock.Release();
            }
        }

        public static async Task SaveAllAsync(CancellationToken cancellationToken = default)
        {
            EnsureInit();

            await CommitLock.WaitAsync(cancellationToken);
            try
            {
                if (!_dirty)
                    return;

                ApplyPendingChanges();
                await PersistDocumentAsync(cancellationToken);
                SaveDict.Clear();
                DeletedKeys.Clear();
                _dirty = false;
            }
            finally
            {
                CommitLock.Release();
            }
        }

        public static void Flush()
        {
            SaveAll();
        }

        public static int Compact()
        {
            EnsureInit();

            CommitLock.Wait();
            try
            {
                return CompactCore();
            }
            finally
            {
                CommitLock.Release();
            }
        }

        public static async Task<int> CompactAsync(CancellationToken cancellationToken = default)
        {
            await EnsureInitAsync(cancellationToken);

            await CommitLock.WaitAsync(cancellationToken);
            try
            {
                if (_document == null || _document.Entries.Count == 0)
                    return 0;

                var removedKeys = _document.Entries
                    .Where(static kv => kv.Value.Meta.Deleted)
                    .Select(static kv => kv.Key)
                    .ToArray();

                if (removedKeys.Length == 0)
                    return 0;

                foreach (var key in removedKeys)
                {
                    _document.Entries.Remove(key);
                    SaveDict.Remove(key);
                    DeletedKeys.Remove(key);
                }

                _document.Meta.UpdatedAtUtcTicks = DateTime.UtcNow.Ticks;
                await PersistDocumentAsync(cancellationToken);

                return removedKeys.Length;
            }
            finally
            {
                CommitLock.Release();
            }
        }

        private static void EnsureInit()
        {
            if (!_initialized)
                Initialize();
        }

        private static async Task EnsureInitAsync(CancellationToken cancellationToken)
        {
            if (!_initialized)
                await InitializeAsync(cancellationToken);
        }

        public static void Reset(bool reloadImmediately = false)
        {
            CommitLock.Wait();
            try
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
            finally
            {
                CommitLock.Release();
            }
        }

        private static void SaveAllCore()
        {
            if (!_dirty)
                return;

            ApplyPendingChanges();
            PersistDocument();
            SaveDict.Clear();
            DeletedKeys.Clear();
            _dirty = false;
        }

        private static void ApplyPendingChanges()
        {
            // Apply deletes first so a later pending save for the same key becomes the new authoritative entry state.
            foreach (var key in DeletedKeys)
            {
                if (!TryGetEntry(key, out var entry))
                    continue;

                entry.Meta.Revision += 1;
                entry.Meta.Deleted = true;
                entry.Meta.ReferenceMode = entry.Meta.ReferenceMode ?? GetReferenceModeString();
                entry.Meta.UpdatedAtUtcTicks = DateTime.UtcNow.Ticks;
                entry.Payload = new SavePayload
                {
                    Data = new ValueNode(null),
                    ObjectTable = null
                };
            }

            // Pending saves are materialized as full entries so the document stays entry-centric
            // regardless of which formatter or storage backend is active underneath.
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
        }

        private static int CompactCore()
        {
            if (_document == null || _document.Entries.Count == 0)
                return 0;

            var removedKeys = _document.Entries
                .Where(static kv => kv.Value.Meta.Deleted)
                .Select(static kv => kv.Key)
                .ToArray();

            if (removedKeys.Length == 0)
                return 0;

            foreach (var key in removedKeys)
            {
                _document.Entries.Remove(key);
                SaveDict.Remove(key);
                DeletedKeys.Remove(key);
            }

            _document.Meta.UpdatedAtUtcTicks = DateTime.UtcNow.Ticks;
            PersistDocument();

            return removedKeys.Length;
        }

        private static EntryState GetEntryStateCore(string key)
        {
            var hasPendingSave = SaveDict.ContainsKey(key);
            var hasPendingDelete = DeletedKeys.Contains(key);
            SaveEntry persistedEntry = null;
            var hasPersisted = _document != null && _document.Entries.TryGetValue(key, out persistedEntry);

            if (hasPendingSave)
            {
                if (!hasPersisted)
                    return EntryState.PendingCreate;

                return persistedEntry.Meta.Deleted
                    ? EntryState.PendingRestore
                    : EntryState.PendingUpdate;
            }

            if (hasPendingDelete)
                return hasPersisted && !persistedEntry.Meta.Deleted ? EntryState.PendingDelete : EntryState.Missing;

            if (!hasPersisted)
                return EntryState.Missing;

            return persistedEntry.Meta.Deleted ? EntryState.Deleted : EntryState.Persisted;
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

        private static bool TryGetEntry(string key, out SaveEntry entry)
        {
            entry = null;
            return _document != null && _document.Entries.TryGetValue(key, out entry);
        }

        private static void UpdateDirtyFlag()
        {
            _dirty = SaveDict.Count > 0 || DeletedKeys.Count > 0;
        }

        private static void PersistDocument()
        {
            // SaveDocument is mapped back into the generic node tree so every formatter can share one serialization surface.
            var rootNode = SaveDocumentMapper.ToNode(_document);
            var bytes = _formatter.Serialize(rootNode, _encoding);

            _storage.Write(_path, bytes);
            Data = rootNode;
        }

        private static async Task PersistDocumentAsync(CancellationToken cancellationToken)
        {
            var rootNode = SaveDocumentMapper.ToNode(_document);
            var bytes = _formatter.Serialize(rootNode, _encoding);

            await _storage.WriteAsync(_path, bytes, cancellationToken);
            Data = rootNode;
        }
    }
}
