using System;
using PersistKit.Settings;
using PersistKit.Settings.Options;
using UnityEngine;

public class TestScript : MonoBehaviour
{
    public void Start()
    {
        RunOffModeScenario();
        RunForceModeScenario();
        RunAutoModeScenario();
        RunPerEntryOverrideScenario();
    }

    private static void RunOffModeScenario()
    {
        var settings = PersistKitSettingsRuntime.Settings;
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
