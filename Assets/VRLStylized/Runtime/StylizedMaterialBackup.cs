using System;
using System.Collections.Generic;
using UnityEngine;

namespace VRL.Stylized
{
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class StylizedMaterialBackup : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            public Renderer renderer;
            public Material[] originals;
            public Material[] applied;
        }
        [HideInInspector] public List<Entry> entries = new List<Entry>();
    }
}
