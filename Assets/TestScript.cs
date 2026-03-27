using System;
using System.Collections.Generic;
using UnityEngine;

public class TestScript : MonoBehaviour
{
    public void Start()
    {
        PersistKit.Core.PersistKit.Reset();

        int glf = 1;
        string wt = "wt";

        var node1 = new Node();
        var node2 = new Node();
        node1.next = node2;
        node2.next = node1;

        PersistKit.Core.PersistKit.Save("node", node1);
        PersistKit.Core.PersistKit.Save("glf", glf);
        PersistKit.Core.PersistKit.Save("wt", wt);

        var list = new List<Node> { node1, node2 };
        var dict = new Dictionary<Node, Node>
        {
            { node1, node2 }
        };

        PersistKit.Core.PersistKit.Save("dict", dict);
        PersistKit.Core.PersistKit.Save("list", list);

        Debug.Log($"Exists(glf) before save: {PersistKit.Core.PersistKit.Exists("glf")}");
        Debug.Log($"Keys before save: {string.Join(", ", PersistKit.Core.PersistKit.GetKeys())}");

        PersistKit.Core.PersistKit.SaveAll();

        var copyGlf = PersistKit.Core.PersistKit.Load<int>("glf");
        var copyWt = PersistKit.Core.PersistKit.Load<string>("wt");
        var copyNode = PersistKit.Core.PersistKit.Load<Node>("node");
        var copyDict = PersistKit.Core.PersistKit.Load<Dictionary<Node, Node>>("dict");
        var copyList = PersistKit.Core.PersistKit.Load<List<Node>>("list");

        var foundNode = PersistKit.Core.PersistKit.TryLoad("node", out Node tryNode);
        var foundMissing = PersistKit.Core.PersistKit.TryLoad("missing", out int missingValue);

        Debug.Log($"Load glf: {copyGlf}");
        Debug.Log($"Load wt: {copyWt}");
        Debug.Log($"TryLoad node success: {foundNode}, next exists: {tryNode?.next != null}");
        Debug.Log($"TryLoad missing success: {foundMissing}, value: {missingValue}");
        Debug.Log($"Loaded dict count: {copyDict?.Count ?? 0}, list count: {copyList?.Count ?? 0}, node value: {copyNode?.value ?? -1}");

        var deleted = PersistKit.Core.PersistKit.Delete("wt");
        Debug.Log($"Delete wt result: {deleted}");
        Debug.Log($"Exists(wt) after delete before save: {PersistKit.Core.PersistKit.Exists("wt")}");
        Debug.Log($"Keys after delete before save: {string.Join(", ", PersistKit.Core.PersistKit.GetKeys())}");

        PersistKit.Core.PersistKit.SaveAll();

        var wtAfterDelete = PersistKit.Core.PersistKit.Load("wt", "deleted");
        Debug.Log($"Load wt after delete: {wtAfterDelete}");
        Debug.Log($"Final keys: {string.Join(", ", PersistKit.Core.PersistKit.GetKeys())}");
    }
}

[Serializable]
public class Node
{
    public int value = 10;
    public Node next;
}
