using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using System.IO;
#endif

namespace PersistKit.Settings
{
    public static class PersistKitSettingsRuntime
    {
        private static PersistKitSettings _settings;

        public static PersistKitSettings Settings
        {
            get
            {
                if (_settings == null)
                {
                    _settings = Resources.Load<PersistKitSettings>("PersistKitSettings");

#if UNITY_EDITOR
                    if (_settings == null)
                    {
                        Debug.LogWarning("PersistKitSettings not found, creating...");
                        _settings = CreateSettingsAsset();
                    }
#endif

                    if (_settings == null)
                    {
                        // Runtime fallback（打包后）
                        Debug.LogError("PersistKitSettings not found in build!");
                        _settings = ScriptableObject.CreateInstance<PersistKitSettings>();
                    }
                }

                return _settings;
            }
        }

#if UNITY_EDITOR
        private static PersistKitSettings CreateSettingsAsset()
        {
            string resourcesPath = "Assets/Resources";
            string assetPath = resourcesPath + "/PersistKitSettings.asset";
            
            if (!Directory.Exists(resourcesPath))
            {
                Directory.CreateDirectory(resourcesPath);
                AssetDatabase.Refresh();
            }
            
            var settings = ScriptableObject.CreateInstance<PersistKitSettings>();

            AssetDatabase.CreateAsset(settings, assetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[PersistKit] Created Settings at: {assetPath}");

            return settings;
        }
#endif
    }
}