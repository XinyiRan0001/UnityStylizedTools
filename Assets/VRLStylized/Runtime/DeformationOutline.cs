using System.Collections.Generic;
using UnityEngine;

namespace VRL.Stylized
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(SkinnedMeshRenderer))]
    public sealed class DeformationOutline : MonoBehaviour
    {
        [Range(1,12)] public float sensitivity = 4;
        [Range(0,30)] public float smoothing = 12;
        [Tooltip("CPU BakeMesh sampling rate. This is a prototype, not a GPU deformation pipeline.")]
        [Range(5,60)] public float updatesPerSecond = 30;
        [SerializeField, HideInInspector] string status;
        public string Status => status;
        SkinnedMeshRenderer skin;
        Mesh source, baked;
        Texture2D strainTexture;
        Vector3[] rest;
        int[] triangles;
        float[] strain, sum, weights, pixels;
        readonly List<Vector3> positions = new List<Vector3>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        double lastUpdate;
        static readonly int Map = Shader.PropertyToID("_VRLStrainMap");
        static readonly int Size = Shader.PropertyToID("_VRLStrainSize");
        void OnEnable() { skin = GetComponent<SkinnedMeshRenderer>(); Initialize(); }
        void Initialize()
        {
            Release();
            source = skin != null ? skin.sharedMesh : null;
            if (source == null || !source.isReadable) { status = "A readable skinned mesh is required (Read/Write enabled)."; return; }
            rest = source.vertices; triangles = source.triangles;
            int count = rest.Length;
            if (count == 0) { status = "Mesh has no vertices."; return; }
            strain = new float[count]; sum = new float[count]; weights = new float[count];
            baked = new Mesh { name = "VRL temporary deformation sample", hideFlags = HideFlags.HideAndDontSave };
            int width = Mathf.Min(256,count), height = (count+width-1)/width;
            pixels = new float[width*height];
            strainTexture = new Texture2D(width,height,TextureFormat.RFloat,false,true)
            { name = "VRL vertex strain", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            lastUpdate = 0;
            status = "Ready: measuring local edge stretch against the source mesh.";
        }
        void LateUpdate()
        {
            if (skin == null) return;
            if (skin.sharedMesh != source) Initialize();
            if (baked == null) return;
            double now = Time.realtimeSinceStartupAsDouble;
            double elapsed = now-lastUpdate;
            if (elapsed < 1.0/updatesPerSecond) return;
            lastUpdate = now;
            skin.BakeMesh(baked,false);
            baked.GetVertices(positions);
            if (positions.Count != rest.Length) { status = "Baked vertex count does not match source mesh."; return; }
            System.Array.Clear(sum,0,sum.Length); System.Array.Clear(weights,0,weights.Length);
            for (int i=0; i+2<triangles.Length; i+=3)
            { Edge(triangles[i],triangles[i+1]); Edge(triangles[i+1],triangles[i+2]); Edge(triangles[i+2],triangles[i]); }
            float blend = smoothing <= 0 ? 1 : 1-Mathf.Exp(-smoothing*(float)System.Math.Min(elapsed,0.2));
            for (int i=0; i<strain.Length; ++i)
            {
                float target = weights[i]>0 ? Mathf.Clamp(sum[i]/weights[i]*sensitivity,-1,1) : 0;
                strain[i] = Mathf.Lerp(strain[i],target,blend); pixels[i] = strain[i];
            }
            strainTexture.SetPixelData(pixels,0); strainTexture.Apply(false,false);
            Bind(true);
        }
        void Edge(int a,int b)
        {
            float length = Vector3.Distance(rest[a],rest[b]);
            if (length < 0.000001f) return;
            float ratio = Vector3.Distance(positions[a],positions[b])/length;
            float value = Mathf.Log(Mathf.Max(ratio,0.001f));
            sum[a] += value*length; sum[b] += value*length;
            weights[a] += length; weights[b] += length;
        }
        [ContextMenu("Capture current pose as reference")]
        public void CaptureReferencePose()
        {
            if (baked == null || skin == null) return;
            skin.BakeMesh(baked,false);
            rest = baked.vertices;
            System.Array.Clear(strain,0,strain.Length);
            System.Array.Clear(pixels,0,pixels.Length);
            strainTexture.SetPixelData(pixels,0); strainTexture.Apply(false,false);
            Bind(true);
            status = "Reference captured from current pose (session only).";
        }
        void Bind(bool enabled)
        {
            if (skin == null) return;
            // Preserve unrelated property overrides, including per-material slots.
            for (int i=0; i<skin.sharedMaterials.Length; ++i)
            {
                block.Clear(); skin.GetPropertyBlock(block,i);
                if (block.isEmpty) skin.GetPropertyBlock(block);
                if (enabled) block.SetTexture(Map,strainTexture);
                else block.SetTexture(Map,Texture2D.blackTexture);
                block.SetVector(Size,enabled ? new Vector4(strainTexture.width,strainTexture.height,rest.Length,1) : Vector4.zero);
                skin.SetPropertyBlock(block,i);
            }
        }
        void OnDisable() => Release();
        void Release()
        {
            Bind(false);
            if (baked != null) { if (Application.isPlaying) Destroy(baked); else DestroyImmediate(baked); }
            if (strainTexture != null) { if (Application.isPlaying) Destroy(strainTexture); else DestroyImmediate(strainTexture); }
            baked = null; strainTexture = null;
        }
    }
}
