using UnityEngine;

namespace VRL.Stylized
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class FaceFrame : MonoBehaviour
    {
        public Transform head;
        public Material faceMaterial;
        public Vector3 center;
        public Vector3 forward = Vector3.forward, right = Vector3.right;
        [Min(0.001f)] public float width = 0.4f, height = 0.46f;
        Renderer target;
        MaterialPropertyBlock block;
        int boundSlot = -1;
        readonly System.Collections.Generic.List<Material> slots = new System.Collections.Generic.List<Material>();

        void LateUpdate() => Refresh();
        void OnDisable() => Clear();

        void Clear()
        {
            if (boundSlot < 0 || !target) return;
            target.GetSharedMaterials(slots);
            if (boundSlot < slots.Count)
            {
                target.GetPropertyBlock(block, boundSlot);
                block.SetVector("_VRLHeadRight", Vector4.zero);
                target.SetPropertyBlock(block, boundSlot);
            }
            boundSlot = -1;
        }

        public void Refresh()
        {
            if (!target) target = GetComponent<Renderer>();
            if (!target || !head || !faceMaterial || !isActiveAndEnabled) { Clear(); return; }
            target.GetSharedMaterials(slots);
            int slot = slots.IndexOf(faceMaterial);
            if (slot != boundSlot) Clear();
            if (slot < 0) return;
            Vector3 f = head.TransformDirection(forward).normalized;
            Vector3 r = Vector3.ProjectOnPlane(head.TransformDirection(right), f).normalized;
            if (f.sqrMagnitude < 0.5f || r.sqrMagnitude < 0.5f) { Clear(); return; }
            Vector3 up = Vector3.Cross(f, r);
            float w = width * head.TransformVector(head.InverseTransformDirection(r)).magnitude;
            float h = height * head.TransformVector(head.InverseTransformDirection(up)).magnitude;
            block ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(block, slot);
            if (block.isEmpty) target.GetPropertyBlock(block);
            block.SetVector("_VRLHeadCenter", head.TransformPoint(center));
            block.SetVector("_VRLHeadForward", new Vector4(f.x, f.y, f.z, h));
            block.SetVector("_VRLHeadRight", new Vector4(r.x, r.y, r.z, w));
            target.SetPropertyBlock(block, slot);
            boundSlot = slot;
        }
    }
}
