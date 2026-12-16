using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.UnifiedRayTracing;

namespace VRL.Mirror
{
    // Editor-only first integration. Does not change the active scene or URP renderer.
    public sealed class MirrorPreview : EditorWindow
    {
        RayTracingContext context;
        IRayTracingAccelStruct acceleration;
        IRayTracingShader shader;
        GraphicsBuffer scratch;
        RenderTexture output;
        Mesh mesh;
        int style;
        string status = "Build preview to trace a cube above a mirror.";
        [MenuItem("Tools/VRL/Mirror Preview")]
        static void Open() => GetWindow<MirrorPreview>("VRL Mirror");
        void OnGUI()
        {
            EditorGUILayout.HelpBox("Static ray tracing prototype. Reference uses diagnostic barycentric colors; full PBR materials are not integrated yet.", MessageType.Info);
            style = EditorGUILayout.Popup("Reflection style", style, new[] { "Reference", "Toon", "Cool / warm" });
            if (GUILayout.Button("Build / refresh preview")) Build();
            EditorGUILayout.LabelField(status);
            if (output != null)
            {
                Render();
                GUI.DrawTexture(GUILayoutUtility.GetAspectRect(16f / 9f), output, ScaleMode.ScaleToFit, false);
            }
        }
        void Build()
        {
            Release();
            try
            {
                var resources = new RayTracingResources();
                resources.Load();
                var backend = RayTracingContext.IsBackendSupported(RayTracingBackend.Hardware)
                    ? RayTracingBackend.Hardware : RayTracingBackend.Compute;
                context = new RayTracingContext(backend, resources);
                shader = context.LoadRayTracingShader("Assets/VRLMirror/Editor/MirrorPreview.urtshader");
                acceleration = context.CreateAccelerationStructure(new AccelerationStructureOptions());
                var temporary = GameObject.CreatePrimitive(PrimitiveType.Cube);
                try { mesh = Instantiate(temporary.GetComponent<MeshFilter>().sharedMesh); }
                finally { DestroyImmediate(temporary); }
                var instance = new MeshInstanceDesc(mesh, 0);
                instance.localToWorldMatrix = Matrix4x4.TRS(new Vector3(0, 1, 0), Quaternion.Euler(0, 25, 0), Vector3.one);
                instance.instanceID = 0;
                acceleration.AddInstance(instance);
                output = new RenderTexture(640, 360, 0, RenderTextureFormat.ARGBFloat) { enableRandomWrite = true, hideFlags = HideFlags.HideAndDontSave };
                output.Create();
                scratch = RayTracingHelper.CreateScratchBufferForBuildAndDispatch(acceleration, shader, 640, 360, 1);
                using (var cmd = new CommandBuffer())
                {
                    acceleration.Build(cmd, scratch);
                    Graphics.ExecuteCommandBuffer(cmd);
                }
                status = "Backend: " + backend + " | static cube + analytic mirror";
            }
            catch (System.Exception e) { Release(); status = e.Message; Debug.LogException(e); }
        }
        void Render()
        {
            using (var cmd = new CommandBuffer())
            {
                shader.SetAccelerationStructure(cmd, "_AccelStruct", acceleration);
                shader.SetIntParam(cmd, Shader.PropertyToID("_Style"), style);
                shader.SetTextureParam(cmd, Shader.PropertyToID("_OutputTexture"), output);
                shader.Dispatch(cmd, scratch, 640, 360, 1);
                Graphics.ExecuteCommandBuffer(cmd);
            }
        }
        void OnDisable() => Release();
        void Release()
        {
            scratch?.Dispose(); scratch = null;
            acceleration?.Dispose(); acceleration = null;
            context?.Dispose(); context = null;
            if (output != null) { output.Release(); DestroyImmediate(output); output = null; }
            if (mesh != null) { DestroyImmediate(mesh); mesh = null; }
            shader = null;
        }
    }
}
