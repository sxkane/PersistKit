using System.Collections.Generic;
using System.Text;
using PersistKit.Formatter;
using PersistKit.Serialization;
using PersistKit.Settings;
using PersistKit.Storage;

namespace PersistKit.Core
{
    public static class PersistKit
    {
        private static readonly Dictionary<string, object> SaveDict = new();
        
        // Settings
        private static Encoding _encoding;
        private static IStorage _storage;
        private static string _path;
        private static DefaultSerializer _serializer = new();
        private static IFormatter _formatter;
        private static bool _initialized;
        private static bool _dirty;

        public static ObjectNode Data;
        
        public static void Initialize()
        {
            if (_initialized) return;

            var settings = PersistKitSettingsRuntime.Settings;

            _encoding = EnumConverter.GetEncoding(settings.encodingType);
            _storage = EnumConverter.GetStorage(settings.saveLocation);
            _formatter = EnumConverter.GetFormatter(settings.serializeType);

            var basePath = EnumConverter.GetPath(settings.savePath, settings.directory);
            _path = $"{basePath}/{settings.fileName}";

            if (_storage.Exists(_path))
            {
                var bytes = _storage.Read(_path);
                var json = _encoding.GetString(bytes);
                
                Data = (ObjectNode)_formatter.Deserialize(json);
            }
            else
            {
                Data = new();
            }

            _initialized = true;
        }
        
        public static void Save<T>(string key, T value)
        {
            EnsureInit();

            SaveDict[key] = value;
            _dirty = true;
        }
        
        public static T Load<T>(string key, T defaultValue = default)
        {
            EnsureInit();

            return _serializer.Deserialize<T>(Data, key, true);
        }
        
        public static void SaveAll()
        {
            EnsureInit();

            if (!_dirty) return;
            
            // 写文件
            var rootNode = _serializer.Serialize(SaveDict, true);
            var json = _formatter.Serialize(rootNode);
            var bytes = _encoding.GetBytes(json);

            _storage.Write(_path, bytes);

            Data = (ObjectNode)rootNode;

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

            Data = null;
            _path = null;

            SaveDict.Clear();

            if (reloadImmediately)
                Initialize();
        }
    }
}