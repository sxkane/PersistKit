using System;
using System.Text;
using Newtonsoft.Json.Serialization;
using PersistKit.Formatter;
using PersistKit.ReferenceStrategy;
using PersistKit.Serialization;
using PersistKit.Settings.Options;
using PersistKit.Storage;
using UnityEngine;

namespace PersistKit.Settings
{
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

        public static IStorage GetStorage(SaveLocation saveLocation)
        {
            return saveLocation switch
            {
                SaveLocation.File => new FileStorage(),
                SaveLocation.PlayerPrefs => throw new NoneWrittenException(),
                SaveLocation.Memory => throw new NoneWrittenException(),
                SaveLocation.Resources => throw new NoneWrittenException(),
                _ => throw new ArgumentOutOfRangeException(nameof(saveLocation), saveLocation, null)
            };
        }

        public static IFormatter GetFormatter(SerializeType serializeType)
        {
            return serializeType switch
            {
                SerializeType.Json => new JsonFormatter(),
                SerializeType.Xml => throw new NoneWrittenException(),
                SerializeType.Binary => throw new NoneWrittenException(),
                _ => throw new ArgumentOutOfRangeException(nameof(serializeType), serializeType, null)
            };
        }

        public static IReferenceStrategy GetReferenceResolver(ReferenceMode referenceMode)
        {
            return referenceMode switch
            {
                ReferenceMode.Off => new OffReferenceStrategy(),
                ReferenceMode.Auto => new AutoReferenceStrategy(),
                ReferenceMode.Force => new ForceReferenceStrategy(),
                _ => throw new ArgumentOutOfRangeException(nameof(referenceMode), referenceMode, null)
            };
        }

        public static IReferenceStrategy GetReferenceResolver(string referenceMode)
        {
            if (string.IsNullOrWhiteSpace(referenceMode))
                return new OffReferenceStrategy();

            return referenceMode.ToLowerInvariant() switch
            {
                "off" => new OffReferenceStrategy(),
                "auto" => new AutoReferenceStrategy(),
                "force" => new ForceReferenceStrategy(),
                _ => throw new ArgumentOutOfRangeException(nameof(referenceMode), referenceMode, null)
            };
        }
    }
}

public class NoneWrittenException : Exception
{
    
}
