using PersistKit.Settings;
using PersistKit.Settings.Options;
using UnityEditor;
using UnityEngine;

namespace PersistKit.Editor
{
    public class PersistKitWindow : EditorWindow
    {
        [MenuItem("Tools/PersistKit/Open Window")]
        public static void Open()
        {
            GetWindow<PersistKitWindow>("PersistKit");
        }

        private PersistKitSettings _settings;

        private void OnEnable()
        {
            _settings = PersistKitSettingsRuntime.Settings;
        }

        private void OnGUI()
        {
            if (_settings == null)
            {
                EditorGUILayout.HelpBox("Settings not found", MessageType.Error);
                return;
            }

            GUILayout.Label("PersistKit Tools", EditorStyles.boldLabel);
            EditorGUILayout.Space(5);

            // 配置编辑
            EditorGUILayout.LabelField("配置", EditorStyles.miniBoldLabel);

            EditorGUI.BeginChangeCheck();

            _settings.serializeType =
                (SerializeType)EditorGUILayout.EnumPopup("序列化方式", _settings.serializeType);

            _settings.savePath =
                (SavePath)EditorGUILayout.EnumPopup("存档路径", _settings.savePath);

            _settings.saveLocation =
                (SaveLocation)EditorGUILayout.EnumPopup("存储方式", _settings.saveLocation);

            _settings.encodingType =
                (EncodingType)EditorGUILayout.EnumPopup("编码", _settings.encodingType);

            _settings.fileName =
                EditorGUILayout.TextField("文件名", _settings.fileName);

            _settings.directory =
                EditorGUILayout.TextField("自定义路径", _settings.directory);

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(_settings);
            }

            EditorGUILayout.Space(10);

            // 路径预览
            EditorGUILayout.LabelField("路径预览", EditorStyles.miniBoldLabel);

            string basePath = EnumConverter.GetPath(_settings.savePath, _settings.directory);
            string fullPath = $"{basePath}/{_settings.fileName}";

            EditorGUILayout.HelpBox(fullPath, MessageType.Info);

            EditorGUILayout.Space(10);

            // 工具
            EditorGUILayout.LabelField("工具", EditorStyles.miniBoldLabel);

            if (GUILayout.Button("Ping Settings Asset"))
            {
                EditorGUIUtility.PingObject(_settings);
            }

            if (GUILayout.Button("打开存档目录"))
            {
                EditorUtility.RevealInFinder(basePath);
            }

            if (GUILayout.Button("删除存档"))
            {
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                    Debug.Log("存档已删除");
                }
            }

            if (GUILayout.Button("重载 PersistKit"))
            {
                PersistKit.Core.PersistKit.Reset(true);
                Debug.Log("PersistKit 已重载");
            }
        }
    }
}