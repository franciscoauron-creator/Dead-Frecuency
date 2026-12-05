// Sótano: nodo del grafo de paso (ver SotanoGraph.cs).
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency.Sotano
{
    public enum NodeKind { Room, Pass, Corner, Hide, Low }

    public class SotanoNode : MonoBehaviour
    {
        public NodeKind kind;
        public string room;
        public List<SotanoNode> links = new List<SotanoNode>();
        public Vector3 peek;          // dirección (mundo) hacia la que asomarse / mirar dentro
        public Vector3 Pos => transform.position;
    }
}

