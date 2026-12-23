using UnityEngine.Rendering;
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
        [HideInInspector] public bool dynamicHair;
        [HideInInspector] public Material hairSource;
        [HideInInspector] public Renderer[] hairRenderers;
        [HideInInspector] public Shader hairShader;
        Material caster;
        RenderTexture mask;
        readonly System.Collections.Generic.List<Material> hairSlots = new System.Collections.Generic.List<Material>();

        void OnEnable() => RenderPipelineManager.beginCameraRendering += RenderHair;
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= RenderHair;
            Clear();
            ReleaseHair();
        }

        void ReleaseHair()
        {
            if (mask) { mask.Release(); DisposeObject(mask); mask = null; }
            if (caster) { DisposeObject(caster); caster = null; }
        }

        static void DisposeObject(Object obj)
        {
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        bool Live => dynamicHair && head && hairSource && hairShader && hairRenderers != null &&
            hairRenderers.Length>0 && faceMaterial && faceMaterial.HasProperty("_FringeEnabled") &&
            faceMaterial.GetFloat("_FringeEnabled")>.5f;

        void RenderHair(ScriptableRenderContext context, Camera camera)
        {
            if (!Live || (camera.cameraType!=CameraType.Game && camera.cameraType!=CameraType.SceneView)) return;
            Refresh();
            if (boundSlot<0 || !target.enabled || target.forceRenderingOff || (camera.cullingMask & (1<<gameObject.layer))==0) return;
            var cmd = CommandBufferPool.Get("VRL Dynamic Hair Shadow");
            try
            {
                RecordHair(cmd);
                context.ExecuteCommandBuffer(cmd);
                Refresh();
            }
            finally { CommandBufferPool.Release(cmd); }
        }

        internal void RecordHair(CommandBuffer cmd)
        {
            if (!caster) caster = new Material(hairShader) { hideFlags=HideFlags.HideAndDontSave };
            if (!mask)
            {
                var format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8)
                    ? RenderTextureFormat.R8 : RenderTextureFormat.ARGB32;
                mask = new RenderTexture(512,512,0,format,RenderTextureReadWrite.Linear)
                {
                    name="VRL Hair Silhouette", useMipMap=true, autoGenerateMips=false,
                    filterMode=FilterMode.Trilinear, wrapMode=TextureWrapMode.Clamp,
                    hideFlags=HideFlags.HideAndDontSave
                };
            }
            if (!mask.IsCreated()) mask.Create();
            caster.SetVector("_Origin",block.GetVector("_VRLHeadCenter"));
            caster.SetVector("_AxisX",block.GetVector("_VRLHeadRight"));
            caster.SetVector("_AxisZ",block.GetVector("_VRLHeadForward"));
            string key = hairSource.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
            bool mapped = hairSource.HasProperty(key);
            caster.SetTexture("_HairTex",mapped ? hairSource.GetTexture(key) : null);
            caster.SetTextureScale("_HairTex",mapped ? hairSource.GetTextureScale(key) : Vector2.one);
            caster.SetTextureOffset("_HairTex",mapped ? hairSource.GetTextureOffset(key) : Vector2.zero);
            bool clip = hairSource.HasProperty("_AlphaClip") ? hairSource.GetFloat("_AlphaClip")>.5f :
                hairSource.IsKeywordEnabled("_ALPHATEST_ON");
            caster.SetFloat("_Threshold",clip && hairSource.HasProperty("_Cutoff") ? hairSource.GetFloat("_Cutoff") : 0);
            caster.SetFloat("_TintAlpha",hairSource.HasProperty("_BaseColor") ? hairSource.GetColor("_BaseColor").a : 1);
            cmd.SetRenderTarget(mask);
            cmd.ClearRenderTarget(false,true,Color.black);
            foreach (var source in hairRenderers)
            {
                if (!source || !source.enabled || source.forceRenderingOff || !source.gameObject.activeInHierarchy) continue;
                Mesh mesh = source is SkinnedMeshRenderer skin ? skin.sharedMesh : source.GetComponent<MeshFilter>()?.sharedMesh;
                if (!mesh || mesh.subMeshCount==0) continue;
                source.GetSharedMaterials(hairSlots);
                for (int i=0;i<hairSlots.Count;i++)
                    if (hairSlots[i]==hairSource) cmd.DrawRenderer(source,caster,Mathf.Min(i,mesh.subMeshCount-1),0);
            }
            cmd.GenerateMips(mask);
        }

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
            if (!Live && mask) ReleaseHair();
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
            Vector4 origin = head.TransformPoint(center);
            if (Live && mask)
            {
                origin.w = 1;
                block.SetTexture("_VRLLiveFringe",mask);
            }
            block.SetVector("_VRLHeadCenter",origin);
            block.SetVector("_VRLHeadForward", new Vector4(f.x, f.y, f.z, h));
            block.SetVector("_VRLHeadRight", new Vector4(r.x, r.y, r.z, w));
            target.SetPropertyBlock(block, slot);
            boundSlot = slot;
        }
    }
}
