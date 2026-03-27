using System.Collections.Generic;
using System.IO;
using System.Linq;
using PersistKit.Settings;
using PersistKit.Settings.Options;
using PersistKit.Storage;
using UnityEditor;
using UnityEngine;

namespace PersistKit.Editor
{
    public class PersistKitWindow : EditorWindow
    {
        private enum WindowPage
        {
            Overview,
            Configuration,
            Providers,
            Runtime
        }

        private PersistKitSettings _settings;
        private Vector2 _scrollPosition;
        private WindowPage _currentPage;

        [MenuItem("Tools/PersistKit/Open Window")]
        public static void Open()
        {
            GetWindow<PersistKitWindow>("PersistKit");
        }

        private void OnEnable()
        {
            _settings = PersistKitSettingsRuntime.Settings;
        }

        private void OnGUI()
        {
            if (_settings == null)
            {
                EditorGUILayout.HelpBox("Settings not found.", MessageType.Error);
                return;
            }

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            DrawHeader();
            DrawTabs();
            DrawCurrentPage();

            EditorGUILayout.EndScrollView();
        }

        private void DrawHeader()
        {
            GUILayout.Label("PersistKit Control Center", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "A multi-panel workspace for configuring the active pipeline, inspecting registered providers and " +
                "running maintenance actions without leaving the editor.",
                MessageType.Info);
            EditorGUILayout.Space(6f);
        }

        private void DrawTabs()
        {
            _currentPage = (WindowPage)GUILayout.Toolbar(
                (int)_currentPage,
                new[] { "Overview", "Configuration", "Providers", "Runtime" });

            EditorGUILayout.Space(8f);
        }

        private void DrawCurrentPage()
        {
            switch (_currentPage)
            {
                case WindowPage.Overview:
                    DrawSummarySection();
                    DrawCapabilitiesSection();
                    DrawPathSection();
                    break;

                case WindowPage.Configuration:
                    DrawConfigurationSection();
                    break;

                case WindowPage.Providers:
                    DrawProviderStatusSection();
                    break;

                case WindowPage.Runtime:
                    DrawRuntimeSection();
                    break;
            }
        }

        private void DrawConfigurationSection()
        {
            DrawSectionHeader("Configuration", "Project defaults used the next time PersistKit initializes.");

            EditorGUI.BeginChangeCheck();

            _settings.serializeType = (SerializeType)EditorGUILayout.EnumPopup("Serialize Type", _settings.serializeType);
            _settings.savePath = (SavePath)EditorGUILayout.EnumPopup("Save Path", _settings.savePath);
            _settings.saveLocation = (SaveLocation)EditorGUILayout.EnumPopup("Storage", _settings.saveLocation);
            _settings.referenceMode = (ReferenceMode)EditorGUILayout.EnumPopup("Reference Mode", _settings.referenceMode);
            _settings.encodingType = (EncodingType)EditorGUILayout.EnumPopup("Encoding", _settings.encodingType);
            _settings.fileName = EditorGUILayout.TextField("File Name", _settings.fileName);
            _settings.directory = EditorGUILayout.TextField("Custom Directory", _settings.directory);

            if (EditorGUI.EndChangeCheck())
            {
                EditorUtility.SetDirty(_settings);
            }
        }

        private void DrawSummarySection()
        {
            var formatterReady = PersistKitProviderRegistry.HasFormatter(_settings.serializeType);
            var storageReady = PersistKitProviderRegistry.HasStorage(_settings.saveLocation);
            var referenceReady = PersistKitProviderRegistry.HasReferenceStrategy(_settings.referenceMode);
            var allReady = formatterReady && storageReady && referenceReady;

            DrawSectionHeader("Pipeline Summary", "The active formatter, storage and reference setup.");
            DrawReadOnlyRow("Formatter", _settings.serializeType.ToString());
            DrawReadOnlyRow("Storage", _settings.saveLocation.ToString());
            DrawReadOnlyRow("Reference Mode", _settings.referenceMode.ToString());
            DrawReadOnlyRow("Encoding", _settings.encodingType.ToString());
            DrawReadOnlyRow("Target", BuildFullPath());

            EditorGUILayout.HelpBox(
                allReady
                    ? "The current selection is fully registered and ready to initialize."
                    : "One or more selected providers are not registered yet.",
                allReady ? MessageType.Info : MessageType.Warning);

            EditorGUILayout.Space(12f);
        }

        private void DrawCapabilitiesSection()
        {
            DrawSectionHeader("Capabilities", "High-level behavior of the current pipeline.");

            var lines = new List<string>
            {
                GetStorageCapabilityText(_settings.saveLocation),
                GetFormatterCapabilityText(_settings.serializeType),
                GetReferenceCapabilityText(_settings.referenceMode),
                "Async API is available through PersistKit's async save, load and compact methods."
            };

            foreach (var line in lines)
            {
                EditorGUILayout.LabelField("- " + line, EditorStyles.wordWrappedLabel);
            }

            EditorGUILayout.Space(12f);
        }

        private void DrawPathSection()
        {
            DrawSectionHeader("Path Preview", "How the current save target resolves in this environment.");

            var basePath = BuildBasePath();
            var fullPath = BuildFullPath();
            var usesDirectory = _settings.saveLocation == SaveLocation.File || _settings.saveLocation == SaveLocation.Memory;

            DrawReadOnlyRow("Base Path", basePath);
            DrawReadOnlyRow("Resolved Target", fullPath);

            if (_settings.savePath == SavePath.CustomPath && string.IsNullOrWhiteSpace(_settings.directory))
            {
                EditorGUILayout.HelpBox("Custom Path is selected, but Custom Directory is empty.", MessageType.Warning);
            }
            else if (usesDirectory && !string.IsNullOrWhiteSpace(basePath) && !Directory.Exists(basePath))
            {
                EditorGUILayout.HelpBox("The target directory does not exist yet.", MessageType.Warning);
            }
            else
            {
                EditorGUILayout.HelpBox("Path resolution looks valid for the current selection.", MessageType.Info);
            }
        }

        private void DrawProviderStatusSection()
        {
            DrawSectionHeader("Provider Status", "Selection status and all registered implementations.");

            DrawProviderLine("Formatter", _settings.serializeType.ToString(), PersistKitProviderRegistry.HasFormatter(_settings.serializeType));
            DrawProviderLine("Storage", _settings.saveLocation.ToString(), PersistKitProviderRegistry.HasStorage(_settings.saveLocation));
            DrawProviderLine("Reference", _settings.referenceMode.ToString(), PersistKitProviderRegistry.HasReferenceStrategy(_settings.referenceMode));

            EditorGUILayout.Space(4f);
            DrawRegisteredList("Registered Formatters", PersistKitProviderRegistry.GetRegisteredFormatters().Select(static value => value.ToString()));
            DrawRegisteredList("Registered Storages", PersistKitProviderRegistry.GetRegisteredStorages().Select(static value => value.ToString()));
            DrawRegisteredList("Registered References", PersistKitProviderRegistry.GetRegisteredReferenceStrategies().Select(static value => value.ToString()));
        }

        private void DrawRuntimeSection()
        {
            var basePath = BuildBasePath();
            var fullPath = BuildFullPath();

            DrawSectionHeader("Runtime Tools", "Maintenance actions for the active target and storage backend.");
            DrawReadOnlyRow("Current Storage", _settings.saveLocation.ToString());
            DrawReadOnlyRow("Current Target", fullPath);
            DrawReadOnlyRow("Target Exists", CheckCurrentTargetExists(fullPath) ? "Yes" : "No");

            if (_settings.saveLocation == SaveLocation.Memory)
            {
                DrawReadOnlyRow("Memory Entries", MemoryStorage.Count.ToString());
            }

            EditorGUILayout.Space(6f);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("SaveAll"))
                {
                    PersistKit.Core.PersistKit.SaveAll();
                    Debug.Log("PersistKit SaveAll executed.");
                }

                if (GUILayout.Button("Compact"))
                {
                    var removed = PersistKit.Core.PersistKit.Compact();
                    Debug.Log($"PersistKit Compact removed {removed} deleted entries.");
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Reset"))
                {
                    PersistKit.Core.PersistKit.Reset(false);
                    Debug.Log("PersistKit reset.");
                }

                if (GUILayout.Button("Reset And Reload"))
                {
                    PersistKit.Core.PersistKit.Reset(true);
                    Debug.Log("PersistKit reset and reloaded.");
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Ping Settings Asset"))
                {
                    EditorGUIUtility.PingObject(_settings);
                }

                EditorGUI.BeginDisabledGroup(string.IsNullOrWhiteSpace(basePath) || !Directory.Exists(basePath));
                if (GUILayout.Button("Open Save Directory"))
                {
                    EditorUtility.RevealInFinder(basePath);
                }
                EditorGUI.EndDisabledGroup();
            }

            DrawStorageSpecificActions(fullPath);
        }

        private void DrawStorageSpecificActions(string fullPath)
        {
            switch (_settings.saveLocation)
            {
                case SaveLocation.File:
                    EditorGUI.BeginDisabledGroup(!File.Exists(fullPath));
                    if (GUILayout.Button("Delete File Target"))
                    {
                        File.Delete(fullPath);
                        Debug.Log("PersistKit file target deleted.");
                    }
                    EditorGUI.EndDisabledGroup();
                    EditorGUILayout.HelpBox("File storage can be inspected directly on disk.", MessageType.Info);
                    break;

                case SaveLocation.PlayerPrefs:
                    EditorGUI.BeginDisabledGroup(!PlayerPrefs.HasKey(fullPath));
                    if (GUILayout.Button("Delete PlayerPrefs Target"))
                    {
                        PlayerPrefsStorage.Remove(fullPath);
                        Debug.Log("PersistKit PlayerPrefs target deleted.");
                    }
                    EditorGUI.EndDisabledGroup();
                    EditorGUILayout.HelpBox("PlayerPrefs storage keeps one whole save document per key.", MessageType.Info);
                    break;

                case SaveLocation.Memory:
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUI.BeginDisabledGroup(!CheckCurrentTargetExists(fullPath));
                        if (GUILayout.Button("Delete Memory Target"))
                        {
                            MemoryStorage.Remove(fullPath);
                            Debug.Log("PersistKit memory target deleted.");
                        }
                        EditorGUI.EndDisabledGroup();

                        EditorGUI.BeginDisabledGroup(MemoryStorage.Count == 0);
                        if (GUILayout.Button("Clear All Memory Targets"))
                        {
                            MemoryStorage.ClearAll();
                            Debug.Log("PersistKit memory storage cleared.");
                        }
                        EditorGUI.EndDisabledGroup();
                    }

                    EditorGUILayout.HelpBox("Memory storage is process-local and ideal for tests or temporary runtime sessions.", MessageType.Info);
                    break;

                default:
                    EditorGUILayout.HelpBox("No runtime tool is registered for the selected storage yet.", MessageType.Warning);
                    break;
            }
        }

        private static void DrawProviderLine(string label, string value, bool supported)
        {
            var statusStyle = supported ? EditorStyles.miniBoldLabel : EditorStyles.boldLabel;

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(label, GUILayout.Width(80f));
                EditorGUILayout.LabelField(value, GUILayout.MinWidth(120f));
                EditorGUILayout.LabelField(supported ? "Available" : "Missing", statusStyle, GUILayout.Width(70f));
            }
        }

        private static void DrawRegisteredList(string label, IEnumerable<string> items)
        {
            var content = string.Join(", ", items);
            DrawReadOnlyRow(label, string.IsNullOrWhiteSpace(content) ? "None" : content);
        }

        private static void DrawSectionHeader(string title, string subtitle)
        {
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(subtitle, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(4f);
        }

        private static void DrawReadOnlyRow(string label, string value)
        {
            EditorGUILayout.LabelField(label, value, EditorStyles.wordWrappedLabel);
        }

        private string BuildBasePath()
        {
            return EnumConverter.GetPath(_settings.savePath, _settings.directory);
        }

        private string BuildFullPath()
        {
            return $"{BuildBasePath()}/{_settings.fileName}";
        }

        private bool CheckCurrentTargetExists(string fullPath)
        {
            return _settings.saveLocation switch
            {
                SaveLocation.File => File.Exists(fullPath),
                SaveLocation.Memory => EnumConverter.GetStorage(SaveLocation.Memory).Exists(fullPath),
                SaveLocation.PlayerPrefs => PlayerPrefs.HasKey(fullPath),
                _ => false
            };
        }

        private static string GetStorageCapabilityText(SaveLocation saveLocation)
        {
            return saveLocation switch
            {
                SaveLocation.File => "File storage supports persistent save files and is the primary production backend.",
                SaveLocation.Memory => "Memory storage is process-local and ideal for tests, temporary sessions and fast iteration.",
                SaveLocation.PlayerPrefs => "PlayerPrefs storage writes one whole document per key and suits lighter save data.",
                SaveLocation.Resources => "Resources is not registered yet, so this selection is currently configuration-only.",
                _ => "Storage capability is unknown."
            };
        }

        private static string GetFormatterCapabilityText(SerializeType serializeType)
        {
            return serializeType switch
            {
                SerializeType.Json => "JSON is human-readable and the easiest format for debugging or inspecting saved content.",
                SerializeType.Xml => "XML works well for structured inspection, but it is more verbose than JSON.",
                SerializeType.Binary => "Binary now writes raw formatter bytes directly, which is better aligned with compact persistence.",
                _ => "Formatter capability is unknown."
            };
        }

        private static string GetReferenceCapabilityText(ReferenceMode referenceMode)
        {
            return referenceMode switch
            {
                ReferenceMode.Off => "Off keeps graphs inline and rejects cycles with a clear exception.",
                ReferenceMode.Auto => "Auto analyzes the object graph and tracks repeated or cyclic references when needed.",
                ReferenceMode.Force => "Force always builds reference tables for reference types and is the safest choice for complex graphs.",
                _ => "Reference capability is unknown."
            };
        }
    }
}
