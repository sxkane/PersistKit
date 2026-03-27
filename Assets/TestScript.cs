using System;
using System.Threading.Tasks;
using PersistKit.Settings;
using PersistKit.Settings.Options;
using UnityEngine;

public class TestScript : MonoBehaviour
{
    public async void Start()
    {
        RunOffModeScenario();
        RunForceModeScenario();
        RunAutoModeScenario();
        RunPerEntryOverrideScenario();
        RunEntryLifecycleScenario();
        RunCompactScenario();
        RunMemoryStorageScenario();
        RunXmlFormatterScenario();
        RunBinaryFormatterScenario();
        RunPlayerPrefsStorageScenario();
        await RunAsyncSaveScenario();
    }

    private static void RunOffModeScenario()
    {
        var settings = PersistKitSettingsRuntime.Settings;
        settings.saveLocation = SaveLocation.File;
        settings.serializeType = SerializeType.Json;
        settings.referenceMode = ReferenceMode.Off;
        settings.fileName = "persistkit-off.json";

        PersistKit.Core.PersistKit.Reset();
        PersistKit.Core.PersistKit.Save("simple", new PlainNode
        {
            value = 7,
            next = new PlainNode { value = 8 }
        });
        PersistKit.Core.PersistKit.SaveAll();

        var loaded = PersistKit.Core.PersistKit.Load<PlainNode>("simple");
        Debug.Log($"[Off] load simple: {loaded?.value}, next: {loaded?.next?.value}");

        var cycleA = new Node { value = 1 };
        var cycleB = new Node { value = 2 };
        cycleA.next = cycleB;
        cycleB.next = cycleA;

        PersistKit.Core.PersistKit.Reset();
        PersistKit.Core.PersistKit.Save("cycle", cycleA);

        try
        {
            PersistKit.Core.PersistKit.SaveAll();
            Debug.LogError("[Off] expected cycle exception, but save succeeded.");
        }
        catch (InvalidOperationException ex)
        {
            Debug.Log($"[Off] cycle correctly rejected: {ex.Message}");
        }
    }

    private static void RunForceModeScenario()
    {
        var settings = PersistKitSettingsRuntime.Settings;
        settings.saveLocation = SaveLocation.File;
        settings.serializeType = SerializeType.Json;
        settings.referenceMode = ReferenceMode.Force;
        settings.fileName = "persistkit-force.json";

        var shared = new Node { value = 100 };
        var holder = new GraphHolder
        {
            left = shared,
            right = shared
        };

        shared.next = holder.left;

        PersistKit.Core.PersistKit.Reset();
        PersistKit.Core.PersistKit.Save("holder", holder);
        PersistKit.Core.PersistKit.SaveAll();

        PersistKit.Core.PersistKit.Reset(true);
        var loaded = PersistKit.Core.PersistKit.Load<GraphHolder>("holder");
        var sameRef = ReferenceEquals(loaded.left, loaded.right);
        var cyclePreserved = ReferenceEquals(loaded.left, loaded.left.next);

        Debug.Log($"[Force] shared reference preserved: {sameRef}, self cycle preserved: {cyclePreserved}");
    }

    private static void RunAutoModeScenario()
    {
        var settings = PersistKitSettingsRuntime.Settings;
        settings.saveLocation = SaveLocation.File;
        settings.serializeType = SerializeType.Json;
        settings.referenceMode = ReferenceMode.Auto;
        settings.fileName = "persistkit-auto.json";

        var shared = new Node { value = 200 };
        var holder = new GraphHolder
        {
            left = shared,
            right = shared
        };

        PersistKit.Core.PersistKit.Reset();
        PersistKit.Core.PersistKit.Save("holder", holder);
        PersistKit.Core.PersistKit.SaveAll();

        PersistKit.Core.PersistKit.Reset(true);
        var loaded = PersistKit.Core.PersistKit.Load<GraphHolder>("holder");
        var sameRef = ReferenceEquals(loaded.left, loaded.right);

        Debug.Log($"[Auto] shared reference preserved: {sameRef}");

        var cycleA = new Node { value = 11 };
        var cycleB = new Node { value = 12 };
        cycleA.next = cycleB;
        cycleB.next = cycleA;

        PersistKit.Core.PersistKit.Reset();
        PersistKit.Core.PersistKit.Save("cycle", cycleA);
        PersistKit.Core.PersistKit.SaveAll();

        PersistKit.Core.PersistKit.Reset(true);
        var loadedCycle = PersistKit.Core.PersistKit.Load<Node>("cycle");
        var cyclePreserved = ReferenceEquals(loadedCycle.next.next, loadedCycle);
        Debug.Log($"[Auto] cycle preserved: {cyclePreserved}");
    }

    private static void RunPerEntryOverrideScenario()
    {
        var settings = PersistKitSettingsRuntime.Settings;
        settings.saveLocation = SaveLocation.File;
        settings.serializeType = SerializeType.Json;
        settings.referenceMode = ReferenceMode.Off;
        settings.fileName = "persistkit-override.json";

        var forcedA = new Node { value = 301 };
        var forcedB = new Node { value = 302 };
        forcedA.next = forcedB;
        forcedB.next = forcedA;

        var autoShared = new Node { value = 401 };
        var autoHolder = new GraphHolder
        {
            left = autoShared,
            right = autoShared
        };

        PersistKit.Core.PersistKit.Reset();
        PersistKit.Core.PersistKit.Save("forceCycle", forcedA, new PersistKit.Core.SaveOptions
        {
            ReferenceModeOverride = ReferenceMode.Force
        });
        PersistKit.Core.PersistKit.Save("autoHolder", autoHolder, new PersistKit.Core.SaveOptions
        {
            ReferenceModeOverride = ReferenceMode.Auto
        });
        PersistKit.Core.PersistKit.Save("plain", new PlainNode
        {
            value = 500,
            next = new PlainNode { value = 501 }
        });
        PersistKit.Core.PersistKit.SaveAll();

        PersistKit.Core.PersistKit.Reset(true);

        var loadedForce = PersistKit.Core.PersistKit.Load<Node>("forceCycle");
        var loadedAuto = PersistKit.Core.PersistKit.Load<GraphHolder>("autoHolder");
        var loadedPlain = PersistKit.Core.PersistKit.Load<PlainNode>("plain");

        var forceCyclePreserved = ReferenceEquals(loadedForce.next.next, loadedForce);
        var autoSharedPreserved = ReferenceEquals(loadedAuto.left, loadedAuto.right);

        Debug.Log($"[Override] forceCycle preserved with global off: {forceCyclePreserved}");
        Debug.Log($"[Override] autoHolder shared ref preserved with global off: {autoSharedPreserved}");
        Debug.Log($"[Override] plain value still loads inline: {loadedPlain?.value}, next: {loadedPlain?.next?.value}");
    }

    private static void RunEntryLifecycleScenario()
    {
        var settings = PersistKitSettingsRuntime.Settings;
        settings.saveLocation = SaveLocation.File;
        settings.serializeType = SerializeType.Json;
        settings.referenceMode = ReferenceMode.Off;
        settings.fileName = "persistkit-lifecycle.json";

        PersistKit.Core.PersistKit.Reset();

        PersistKit.Core.PersistKit.Save("transient", new PlainNode { value = 1 });
        Debug.Log($"[Lifecycle] transient after save: {PersistKit.Core.PersistKit.GetEntryState("transient")}");
        PersistKit.Core.PersistKit.Delete("transient");
        Debug.Log($"[Lifecycle] transient after delete-before-commit: {PersistKit.Core.PersistKit.GetEntryState("transient")}");
        PersistKit.Core.PersistKit.SaveAll();
        Debug.Log($"[Lifecycle] transient exists after commit: {PersistKit.Core.PersistKit.Exists("transient")}");

        PersistKit.Core.PersistKit.Save("restorable", new PlainNode { value = 10 });
        PersistKit.Core.PersistKit.SaveAll();
        Debug.Log($"[Lifecycle] restorable persisted: {PersistKit.Core.PersistKit.GetEntryState("restorable")}");

        PersistKit.Core.PersistKit.Delete("restorable");
        Debug.Log($"[Lifecycle] restorable pending delete: {PersistKit.Core.PersistKit.GetEntryState("restorable")}");
        PersistKit.Core.PersistKit.SaveAll();
        Debug.Log($"[Lifecycle] restorable deleted: {PersistKit.Core.PersistKit.GetEntryState("restorable")}");

        PersistKit.Core.PersistKit.Save("restorable", new PlainNode { value = 20 });
        Debug.Log($"[Lifecycle] restorable pending restore: {PersistKit.Core.PersistKit.GetEntryState("restorable")}");
        PersistKit.Core.PersistKit.SaveAll();

        PersistKit.Core.PersistKit.Reset(true);
        var restored = PersistKit.Core.PersistKit.Load<PlainNode>("restorable");
        Debug.Log($"[Lifecycle] restorable after restore: state={PersistKit.Core.PersistKit.GetEntryState("restorable")}, value={restored?.value}");
    }

    private static void RunCompactScenario()
    {
        var settings = PersistKitSettingsRuntime.Settings;
        settings.saveLocation = SaveLocation.File;
        settings.serializeType = SerializeType.Json;
        settings.referenceMode = ReferenceMode.Off;
        settings.fileName = "persistkit-compact.json";

        PersistKit.Core.PersistKit.Reset();
        PersistKit.Core.PersistKit.Save("keep", new PlainNode { value = 1 });
        PersistKit.Core.PersistKit.Save("remove", new PlainNode { value = 2 });
        PersistKit.Core.PersistKit.SaveAll();

        PersistKit.Core.PersistKit.Delete("remove");
        PersistKit.Core.PersistKit.SaveAll();

        Debug.Log($"[Compact] before compact state(remove)={PersistKit.Core.PersistKit.GetEntryState("remove")}, keys={string.Join(", ", PersistKit.Core.PersistKit.GetKeys())}");

        var removedCount = PersistKit.Core.PersistKit.Compact();
        PersistKit.Core.PersistKit.Reset(true);

        Debug.Log($"[Compact] removed entries: {removedCount}");
        Debug.Log($"[Compact] after compact state(remove)={PersistKit.Core.PersistKit.GetEntryState("remove")}, exists(remove)={PersistKit.Core.PersistKit.Exists("remove")}");
        Debug.Log($"[Compact] final keys={string.Join(", ", PersistKit.Core.PersistKit.GetKeys())}, keep={PersistKit.Core.PersistKit.Load<PlainNode>("keep")?.value}");
    }

    private static void RunMemoryStorageScenario()
    {
        var settings = PersistKitSettingsRuntime.Settings;
        settings.saveLocation = SaveLocation.Memory;
        settings.serializeType = SerializeType.Json;
        settings.referenceMode = ReferenceMode.Auto;
        settings.fileName = "persistkit-memory";

        var shared = new Node { value = 777 };
        var holder = new GraphHolder
        {
            left = shared,
            right = shared
        };

        PersistKit.Core.PersistKit.Reset();
        PersistKit.Core.PersistKit.Save("memoryHolder", holder);
        PersistKit.Core.PersistKit.SaveAll();

        PersistKit.Core.PersistKit.Reset(true);
        var loaded = PersistKit.Core.PersistKit.Load<GraphHolder>("memoryHolder");
        Debug.Log($"[MemoryStorage] load success: {ReferenceEquals(loaded.left, loaded.right)}, value={loaded.left?.value}");

        settings.saveLocation = SaveLocation.File;
    }

    private static void RunPlayerPrefsStorageScenario()
    {
        var settings = PersistKitSettingsRuntime.Settings;
        settings.saveLocation = SaveLocation.PlayerPrefs;
        settings.serializeType = SerializeType.Json;
        settings.referenceMode = ReferenceMode.Auto;
        settings.fileName = "persistkit-playerprefs";

        var shared = new Node { value = 888 };
        var holder = new GraphHolder
        {
            left = shared,
            right = shared
        };

        PersistKit.Core.PersistKit.Reset();
        PersistKit.Core.PersistKit.Save("prefsHolder", holder);
        PersistKit.Core.PersistKit.SaveAll();

        PersistKit.Core.PersistKit.Reset(true);
        var loaded = PersistKit.Core.PersistKit.Load<GraphHolder>("prefsHolder");
        Debug.Log($"[PlayerPrefsStorage] load success: {ReferenceEquals(loaded.left, loaded.right)}, value={loaded.left?.value}");

        settings.saveLocation = SaveLocation.File;
    }

    private static void RunXmlFormatterScenario()
    {
        var settings = PersistKitSettingsRuntime.Settings;
        settings.saveLocation = SaveLocation.File;
        settings.serializeType = SerializeType.Xml;
        settings.referenceMode = ReferenceMode.Auto;
        settings.fileName = "persistkit-xml.xml";

        var shared = new Node { value = 999 };
        var holder = new GraphHolder
        {
            left = shared,
            right = shared
        };

        PersistKit.Core.PersistKit.Reset();
        PersistKit.Core.PersistKit.Save("xmlHolder", holder);
        PersistKit.Core.PersistKit.SaveAll();

        PersistKit.Core.PersistKit.Reset(true);
        var loaded = PersistKit.Core.PersistKit.Load<GraphHolder>("xmlHolder");
        Debug.Log($"[XmlFormatter] load success: {ReferenceEquals(loaded.left, loaded.right)}, value={loaded.left?.value}");

        settings.serializeType = SerializeType.Json;
    }

    private static void RunBinaryFormatterScenario()
    {
        var settings = PersistKitSettingsRuntime.Settings;
        settings.saveLocation = SaveLocation.File;
        settings.serializeType = SerializeType.Binary;
        settings.referenceMode = ReferenceMode.Auto;
        settings.fileName = "persistkit-binary.bin";

        var shared = new Node { value = 1001 };
        var holder = new GraphHolder
        {
            left = shared,
            right = shared
        };

        PersistKit.Core.PersistKit.Reset();
        PersistKit.Core.PersistKit.Save("binaryHolder", holder);
        PersistKit.Core.PersistKit.SaveAll();

        PersistKit.Core.PersistKit.Reset(true);
        var loaded = PersistKit.Core.PersistKit.Load<GraphHolder>("binaryHolder");
        Debug.Log($"[BinaryFormatter] load success: {ReferenceEquals(loaded.left, loaded.right)}, value={loaded.left?.value}");

        settings.serializeType = SerializeType.Json;
    }

    private static async Task RunAsyncSaveScenario()
    {
        var settings = PersistKitSettingsRuntime.Settings;
        settings.saveLocation = SaveLocation.File;
        settings.serializeType = SerializeType.Json;
        settings.referenceMode = ReferenceMode.Auto;
        settings.fileName = "persistkit-async.json";

        var shared = new Node { value = 900 };
        var holder = new GraphHolder
        {
            left = shared,
            right = shared
        };

        PersistKit.Core.PersistKit.Reset();
        PersistKit.Core.PersistKit.Save("asyncHolder", holder);
        await PersistKit.Core.PersistKit.SaveAllAsync();

        PersistKit.Core.PersistKit.Reset();
        await PersistKit.Core.PersistKit.InitializeAsync();
        var loaded = await PersistKit.Core.PersistKit.LoadAsync<GraphHolder>("asyncHolder");
        var tryLoaded = await PersistKit.Core.PersistKit.TryLoadAsync<GraphHolder>("asyncHolder");
        Debug.Log($"[Async] save/load success: {ReferenceEquals(loaded.left, loaded.right)}, tryLoad success: {tryLoaded.success}");

        PersistKit.Core.PersistKit.Delete("asyncHolder");
        await PersistKit.Core.PersistKit.SaveAllAsync();
        var removedCount = await PersistKit.Core.PersistKit.CompactAsync();

        PersistKit.Core.PersistKit.Reset();
        await PersistKit.Core.PersistKit.InitializeAsync();
        var missing = await PersistKit.Core.PersistKit.TryLoadAsync<GraphHolder>("asyncHolder");
        Debug.Log($"[Async] compact removed: {removedCount}, exists after compact: {PersistKit.Core.PersistKit.Exists("asyncHolder")}, tryLoad after compact: {missing.success}");
    }
}

[Serializable]
public class PlainNode
{
    public int value;
    public PlainNode next;
}

[Serializable]
public class Node
{
    public int value = 10;
    public Node next;
}

[Serializable]
public class GraphHolder
{
    public Node left;
    public Node right;
}
