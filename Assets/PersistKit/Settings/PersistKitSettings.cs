using PersistKit.Settings.Options;
using UnityEngine;
using UnityEngine.Serialization;

namespace PersistKit.Settings
{
    public class PersistKitSettings : ScriptableObject
    {
        
        public SaveLocation saveLocation = SaveLocation.File;
        
        public SavePath savePath = SavePath.PersistentDataPath;
        
        public SerializeType serializeType = SerializeType.Json;
        
        public string directory = "";
        public string fileName = "persistkit.sav";
        
        public EncryptionType encryptionType = EncryptionType.None;
        public string encryptionKey = "";
        
        public int bufferSize = 8192;
        
        public EncodingType encodingType = EncodingType.UTF8;

        public ReferenceMode referenceMode = ReferenceMode.Off;
    }
}