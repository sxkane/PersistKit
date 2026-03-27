using PersistKit.Settings.Options;
using UnityEngine;
using UnityEngine.Serialization;

namespace PersistKit.Settings
{
    /// <summary>
    /// Project-level defaults used by PersistKit at runtime and by the editor tooling.
    /// Most fields are defaults, while per-entry overrides can still be supplied through SaveOptions.
    /// </summary>
    public class PersistKitSettings : ScriptableObject
    {
        [Header("Storage")]
        public SaveLocation saveLocation = SaveLocation.File;
        public SavePath savePath = SavePath.PersistentDataPath;

        [Header("Formatting")]
        public SerializeType serializeType = SerializeType.Json;
        public string directory = "";
        public string fileName = "persistkit.sav";

        [Header("Security")]
        public EncryptionType encryptionType = EncryptionType.None;
        public string encryptionKey = "";

        [Header("Runtime")]
        public int bufferSize = 8192;
        public EncodingType encodingType = EncodingType.UTF8;
        public ReferenceMode referenceMode = ReferenceMode.Off;
    }
}
