using System;
using System.Collections.Generic;
using UnityEngine;

public class TestScript : MonoBehaviour
{
    public void Start()
    {
        int glf = 1;
        string wt = "wt";
        
        
        Node node1 = new Node();
        Node node2 = new Node();
        node1.next = node2;
        node2.next = node1;
        
        PersistKit.Core.PersistKit.Save("node", node1);
        PersistKit.Core.PersistKit.Save("glf", glf);
        PersistKit.Core.PersistKit.Save("wt", wt);
        
        List<Node> list = new List<Node> { node1, node2 };
        Dictionary<Node, Node>  dict = new Dictionary<Node, Node>();
        dict.Add(node1, node2);
        
        PersistKit.Core.PersistKit.Save("dict", dict);
        PersistKit.Core.PersistKit.Save("list", list);
        
        PersistKit.Core.PersistKit.SaveAll();

        var copyGlf = PersistKit.Core.PersistKit.Load<int>("glf");
        var copyWt = PersistKit.Core.PersistKit.Load<string>("wt");
        var copyNode = PersistKit.Core.PersistKit.Load<Node>("node");
        var copyDict = PersistKit.Core.PersistKit.Load<Dictionary<Node, Node>>("dict");
        var copyList = PersistKit.Core.PersistKit.Load<List<Node>>("list");


        Debug.Log(copyGlf);
    }
}

[Serializable]
public class Node
{
    public int value = 10;
    public Node next = null;

    public Node()
    {
    }
}