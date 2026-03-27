using System;
using System.Text;
using PersistKit.Settings.Options;
using UnityEngine;

namespace PersistKit.Settings
{
    /// <summary>
    /// Translates persisted/editor-friendly enum values into runtime implementations or platform values.
    /// Provider creation is delegated to PersistKitProviderRegistry so this class stays as a thin adapter.
    /// </summary>
    public static class EnumConverter
    {
        public static Encoding GetEncoding(EncodingType encodingType)
        {
            return encodingType switch
            {
                EncodingType.UTF8 => Encoding.UTF8,
                EncodingType.ASCII => Encoding.ASCII,
                _ => throw new ArgumentOutOfRangeException(nameof(encodingType), encodingType, null)
            };
        }

        public static string GetPath(SavePath savePath, string customPath = "")
        {
            if (savePath == SavePath.CustomPath && string.IsNullOrEmpty(customPath))
                Debug.LogError("customPath cannot be null or empty");

            return savePath switch
            {
                SavePath.PersistentDataPath => Application.persistentDataPath,
                SavePath.DataPath => Application.dataPath,
                SavePath.CustomPath => customPath,
                _ => throw new ArgumentOutOfRangeException(nameof(savePath), savePath, null)
            };
        }

        public static PersistKit.Storage.IStorage GetStorage(SaveLocation saveLocation)
        {
            return PersistKitProviderRegistry.CreateStorage(saveLocation);
        }

        public static PersistKit.Formatter.IFormatter GetFormatter(SerializeType serializeType)
        {
            return PersistKitProviderRegistry.CreateFormatter(serializeType);
        }

        public static PersistKit.ReferenceStrategy.IReferenceStrategy GetReferenceResolver(ReferenceMode referenceMode)
        {
            return PersistKitProviderRegistry.CreateReferenceStrategy(referenceMode);
        }

        public static PersistKit.ReferenceStrategy.IReferenceStrategy GetReferenceResolver(string referenceMode)
        {
            if (string.IsNullOrWhiteSpace(referenceMode))
                return PersistKitProviderRegistry.CreateReferenceStrategy(ReferenceMode.Off);

            return PersistKitProviderRegistry.CreateReferenceStrategy(referenceMode);
        }
    }
}
