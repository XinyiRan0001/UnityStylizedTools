using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace VRL.Stylized
{
    public sealed class SplitComparisonWindow : EditorWindow
    {
        [SerializeField] Renderer[] targets;
        [SerializeField] Camera gameCamera;
        [SerializeField] bool gameView, swapped, horizontal, paused;
        [SerializeField] bool labels = true;
        [SerializeField] float split = 0.5f;
        RenderTexture original, styled;
        Camera preview;
        double nextFrame;
        string error;
        bool ready;
        const double Interval = 1.0 / 24;

        internal static void Open(List<Renderer> renderers)
        {
            var window = GetWindow<SplitComparisonWindow>("Before / After");
            window.minSize = new Vector2(420,280);
            window.targets = renderers.ToArray();
            window.gameCamera = Camera.main;
            window.gameView = SceneView.lastActiveSceneView == null;
            window.paused = false;
            window.ready = false;
            window.error = null;
            window.nextFrame = 0;
            window.Show();
            window.Focus();
        }

        void OnEnable()
        {
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += ModeChanged;
        }

        void OnDisable()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= ModeChanged;
            Release();
        }

        void ModeChanged(PlayModeStateChange state) => Release();

        void Tick()
        {
            if (!paused && EditorApplication.timeSinceStartup >= nextFrame) Repaint();
        }

        void Release()
        {
            if (preview) DestroyImmediate(preview.gameObject);
            if (original) DestroyImmediate(original);
            if (styled) DestroyImmediate(styled);
            ready = false;
        }

        static RenderTexture Buffer(int width,int height,string label)
        {
            var rt = new RenderTexture(width,height,24,RenderTextureFormat.ARGB32)
            {
                name = label, hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear
            };
            rt.Create();
            return rt;
        }

        Camera Source => gameView ? gameCamera : SceneView.lastActiveSceneView?.camera;

        void Capture(Camera source,Rect image)
        {
            int w = Mathf.Clamp(Mathf.RoundToInt(image.width*EditorGUIUtility.pixelsPerPoint),16,1920);
            int h = Mathf.Clamp(Mathf.RoundToInt(w/image.width*image.height),16,1920);
            if (!original || !styled || original.width != w || original.height != h)
            {
                Release();
                original = Buffer(w,h,"VRL Before");
                styled = Buffer(w,h,"VRL After");
            }
            if (!preview)
            {
                var go = EditorUtility.CreateGameObjectWithHideFlags("VRL Comparison Camera",
                    HideFlags.HideAndDontSave,typeof(Camera),typeof(UniversalAdditionalCameraData),typeof(StylizedDepthOfField));
                preview = go.GetComponent<Camera>();
                preview.enabled = false;
            }
            preview.CopyFrom(source);
            preview.targetTexture = null;
            preview.enabled = false;
            preview.cameraType = CameraType.Game;
            preview.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);
            preview.rect = new Rect(0,0,1,1);
            preview.aspect = image.width/image.height;
            preview.ResetProjectionMatrix();
            var urp = preview.GetComponent<UniversalAdditionalCameraData>();
            var settings = source.GetComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = settings && settings.renderPostProcessing;
            urp.renderShadows = !settings || settings.renderShadows;
            urp.volumeLayerMask = settings ? settings.volumeLayerMask : 1;
            urp.volumeTrigger = settings ? settings.volumeTrigger : null;
            int index = -1;
            if (settings)
            {
                using var serialized = new SerializedObject(settings);
                index = serialized.FindProperty("m_RendererIndex")?.intValue ?? -1;
            }
            urp.SetRenderer(index);
            var focus = preview.GetComponent<StylizedDepthOfField>();
            var srcFocus = source.GetComponent<StylizedDepthOfField>();
            if (srcFocus) EditorUtility.CopySerialized(srcFocus,focus);
            focus.enabled = srcFocus && srcFocus.enabled;
            ready = RenderPair(preview,targets,original,styled);
            error = ready ? null : "No matching material backups. Choose the character root, apply Toon and reopen Before / After.";
        }

        // Snapshot every renderer before changing any slots. Restore even when a camera callback fails.
        internal static bool RenderPair(Camera camera, Renderer[] renderers, RenderTexture before, RenderTexture after)
        {
            var entries = new List<(StylizedMaterialBackup.Entry entry, Material[] current)>();
            if (renderers == null) return false;
            foreach (var r in renderers)
            {
                if (!r || !r.TryGetComponent<StylizedMaterialBackup>(out var backup)) continue;
                var entry = backup.entries.Find(e => e.renderer == r);
                if (entry?.originals == null || entry.applied == null) continue;
                var current = r.sharedMaterials;
                if (entry.originals.Length != current.Length || entry.applied.Length != current.Length) continue;
                entries.Add((entry,current));
            }
            if (entries.Count == 0) return false;
            var previous = RenderTexture.active;
            var output = camera.targetTexture;
            try
            {
                foreach (var item in entries) item.entry.renderer.sharedMaterials = item.entry.originals;
                camera.targetTexture = before;
                camera.Render();
                foreach (var item in entries) item.entry.renderer.sharedMaterials = item.entry.applied;
                camera.targetTexture = after;
                camera.Render();
                return true;
            }
            finally
            {
                camera.targetTexture = output;
                RenderTexture.active = previous;
                foreach (var item in entries)
                    if (item.entry.renderer) item.entry.renderer.sharedMaterials = item.current;
            }
        }

        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginChangeCheck();
                gameView = GUILayout.Toolbar(gameView ? 1 : 0,new[]{"Scene","Camera"},EditorStyles.toolbarButton,GUILayout.Width(116)) == 1;
                if (EditorGUI.EndChangeCheck()) { ready = false; nextFrame = 0; paused = false; }
                if (GUILayout.Button("Swap",EditorStyles.toolbarButton)) swapped = !swapped;
                if (GUILayout.Button(horizontal ? "Horizontal" : "Vertical",EditorStyles.toolbarButton)) horizontal = !horizontal;
                labels = GUILayout.Toggle(labels,"Labels",EditorStyles.toolbarButton);
                if (GUILayout.Button(paused ? "Resume" : "Pause",EditorStyles.toolbarButton)) { paused = !paused; nextFrame = 0; }
            }
            if (gameView)
            {
                EditorGUI.BeginChangeCheck();
                gameCamera = (Camera)EditorGUILayout.ObjectField("Source Camera",gameCamera,typeof(Camera),true);
                if (EditorGUI.EndChangeCheck()) { ready = false; nextFrame = 0; paused = false; }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                split = GUILayout.HorizontalSlider(split,0,1);
                GUILayout.Label(Mathf.RoundToInt(split*100)+"%",GUILayout.Width(40));
                if (GUILayout.Button("Center",GUILayout.Width(62))) split = 0.5f;
            }
            Rect bounds = GUILayoutUtility.GetRect(1,10000,1,10000,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
            EditorGUI.DrawRect(bounds,new Color(0.065f,0.07f,0.085f));
            if (Event.current.type == EventType.Layout) return;
            Camera source = Source;
            if (!source || EditorUtility.IsPersistent(source))
            {
                EditorGUI.HelpBox(bounds,"Open Scene view or assign a scene camera under Camera.",MessageType.Info);
                return;
            }
            float aspect = paused && ready ? (float)original.width/original.height : source.aspect;
            float width = Mathf.Min(bounds.width,bounds.height*aspect);
            if (width < 1 || aspect <= 0) return;
            Rect image = new Rect(0,0,width,width/aspect) { center = bounds.center };
            if (Event.current.type == EventType.Repaint && !paused && EditorApplication.timeSinceStartup >= nextFrame &&
                !EditorApplication.isCompiling && !EditorApplication.isUpdating)
            {
                nextFrame = EditorApplication.timeSinceStartup + Interval;
                try { Capture(source,image); }
                catch (Exception ex) { ready = false; paused = true; error = ex.Message; Debug.LogException(ex); }
            }
            if (!ready)
            {
                EditorGUI.HelpBox(bounds,error ?? "Waiting for the first frame. Press Resume if paused.",MessageType.Info);
                return;
            }
            DrawSplit(image);
        }

        void DrawSplit(Rect area)
        {
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            EditorGUIUtility.AddCursorRect(area,horizontal ? MouseCursor.ResizeVertical : MouseCursor.ResizeHorizontal);
            if (e.type == EventType.MouseDown && e.button == 0 && area.Contains(e.mousePosition)) GUIUtility.hotControl = id;
            if (GUIUtility.hotControl == id && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                split = Mathf.Clamp01(horizontal ? (e.mousePosition.y-area.y)/area.height : (e.mousePosition.x-area.x)/area.width);
                if (e.type == EventType.MouseUp) GUIUtility.hotControl = 0;
                e.Use();
                Repaint();
            }
            if (e.type != EventType.Repaint) return;
            GUI.DrawTexture(area,swapped ? original : styled,ScaleMode.StretchToFill,false);
            Rect first = new Rect(area.x,area.y,area.width*(horizontal ? 1 : split),area.height*(horizontal ? split : 1));
            if (split > 0)
            {
                GUI.BeginGroup(first);
                GUI.DrawTexture(new Rect(0,0,area.width,area.height),swapped ? styled : original,ScaleMode.StretchToFill,false);
                GUI.EndGroup();
            }
            var line = horizontal ? new Rect(area.x,first.yMax-1,area.width,2) : new Rect(first.xMax-1,area.y,2,area.height);
            if (split > 0 && split < 1)
            {
                EditorGUI.DrawRect(line,Color.white);
                var grip = new Rect(0,0,horizontal ? 38 : 18,horizontal ? 18 : 38) {center = line.center};
                EditorGUI.DrawRect(grip,new Color(.08f,.1f,.14f,.88f));
                GUI.Label(grip,horizontal ? "↕" : "↔",EditorStyles.centeredGreyMiniLabel);
            }
            if (!labels) return;
            if ((horizontal ? first.height > 40 : first.width > 96))
                GUI.Box(new Rect(area.x+10,area.y+10,80,22),swapped ? "AFTER" : "BEFORE");
            if ((horizontal ? area.yMax-first.yMax > 40 : area.xMax-first.xMax > 96))
                GUI.Box(new Rect(area.xMax-90,horizontal ? area.yMax-32 : area.y+10,80,22),swapped ? "BEFORE" : "AFTER");
        }
    }
}

