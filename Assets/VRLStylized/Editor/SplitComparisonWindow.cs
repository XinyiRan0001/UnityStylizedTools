using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VRL.Stylized
{
    public sealed partial class SplitComparisonWindow : EditorWindow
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
        bool ready, bufferHDR, postEnabled;
        enum PostMode { MatchSource, On, Off }
        PostMode postMode;
        const double Interval = 1.0 / 24;

        internal static void Open(List<Renderer> renderers,GameObject root=null)
        {
            var window = GetWindow<SplitComparisonWindow>("Before / After");
            window.minSize = new Vector2(460,390);
            window.StopAnimationPreview();
            window.ClearPose();
            window.ResetLight();
            window.warning=null;
            window.targets = renderers.ToArray();
            window.ChooseRoot(root);
            window.gameCamera = Camera.main;
            window.gameView = SceneView.lastActiveSceneView == null;
            window.postMode = PostMode.MatchSource;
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
            StopAnimationPreview();
            ClearPose();
            Release();
        }

        void ModeChanged(PlayModeStateChange state)
        {
            StopAnimationPreview();
            ClearPose();
            Release();
            autoRotate=overrideLight=paused=false;
            key=null;
        }

        void Tick()
        {
            double now=EditorApplication.timeSinceStartup;
            UpdateAnimation(now);
            if (autoRotate && !paused && key)
                yaw=Mathf.Repeat(yaw+speed*(float)Math.Min(.1,now-lastTick)+180,360)-180;
            lastTick=now;
            if (!paused && now>=nextFrame) Repaint();
        }

        void Release()
        {
            if (preview) DestroyImmediate(preview.gameObject);
            if (original) DestroyImmediate(original);
            if (styled) DestroyImmediate(styled);
            ready = false;
        }

        static RenderTexture Buffer(int width,int height,string label,bool hdr)
        {
            var rt = new RenderTexture(width,height,24,
                hdr ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32,
                hdr ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.Default)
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
            // URP inherits the off-screen target format. Keep highlights until tonemapping.
            bool hdr=source.allowHDR && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline &&
                pipeline.supportsHDR && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
            if (!original || !styled || bufferHDR!=hdr || original.width != w || original.height != h)
            {
                Release();
                bufferHDR=hdr;
                original = Buffer(w,h,"VRL Before",hdr);
                styled = Buffer(w,h,"VRL After",hdr);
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
            bool scene=source.cameraType==CameraType.SceneView;
            var settings=scene ? null : source.GetComponent<UniversalAdditionalCameraData>();
            // Scene uses its own Effects switch and the main camera's volume settings.
            var volumes=scene && Camera.main ? Camera.main.GetComponent<UniversalAdditionalCameraData>() : settings;
            bool sourcePost=scene ? CoreUtils.ArePostProcessesEnabled(source) : settings && settings.renderPostProcessing;
            postEnabled=postMode==PostMode.MatchSource ? sourcePost : postMode==PostMode.On;
            urp.renderPostProcessing=postEnabled;
            urp.renderShadows=!settings || settings.renderShadows;
            urp.volumeLayerMask=volumes ? volumes.volumeLayerMask : 1;
            urp.volumeTrigger=volumes && volumes.volumeTrigger ? volumes.volumeTrigger : source.transform;
            preview.SetVolumeFrameworkUpdateMode(VolumeFrameworkUpdateMode.EveryFrame);
            preview.allowHDR=hdr;
            urp.allowHDROutput=false;
            urp.stopNaN=settings && settings.stopNaN;
            urp.dithering=settings && settings.dithering;
            urp.requiresDepthOption=settings ? settings.requiresDepthOption : CameraOverrideOption.UsePipelineSettings;
            urp.requiresColorOption=settings ? settings.requiresColorOption : CameraOverrideOption.UsePipelineSettings;
            // Different images cannot share temporal history.
            urp.antialiasing=settings && settings.antialiasing!=AntialiasingMode.TemporalAntiAliasing
                ? settings.antialiasing : AntialiasingMode.None;
            urp.antialiasingQuality=settings ? settings.antialiasingQuality : AntialiasingQuality.High;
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
            RenderLive();
        }

        bool shadowMode, autoRotate, overrideLight;
        Light key;
        float yaw, elevation, roll, speed=22;
        double lastTick;
        ComparisonPose pose;
        string warning;

        void ResetLight()
        {
            autoRotate=overrideLight=false;
            key=StylizedModelWindow.FindKey();
            ReadLight();
        }

        void ReadLight()
        {
            if (!key) return;
            var angles=key.transform.eulerAngles;
            yaw=Mathf.DeltaAngle(0,angles.y);
            elevation=Mathf.DeltaAngle(0,angles.x);
            roll=angles.z;
        }

        void ClearPose()
        {
            pose?.Dispose();
            pose=null;
        }

        void Live()
        {
            paused=false;
            nextFrame=0;
            error=null;
            Repaint();
        }

        void Controls()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                bool next=GUILayout.Toolbar(shadowMode ? 1 : 0,new[]{"Before / After","Shadow Comparison"})==1;
                if (next!=shadowMode) { shadowMode=next; ready=false; warning=null; Live(); }
                if (GUILayout.Toggle(Frozen,new GUIContent("Freeze Pose","Hold mesh geometry while lighting and the camera stay live."),"Button",GUILayout.Width(102))!=Frozen)
                {
                    Live();
                    try
                    {
                        if (animatedPose!=null) ToggleClipFreeze();
                        else if (pose!=null) ClearPose();
                        else if (targets!=null) pose=new ComparisonPose(targets);
                    }
                    catch (Exception ex) { error=ex.Message; ready=false; paused=true; }
                }
            }
            if (paused) EditorGUILayout.HelpBox("Pause holds both images. Resume to update lighting.",MessageType.None);
            if (!key || !key.isActiveAndEnabled || key.type!=LightType.Directional) ResetLight();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(key ? "Main Light · "+key.name : "No active directional light",EditorStyles.miniLabel);
                if (GUILayout.Button("Reset Light",EditorStyles.miniButton,GUILayout.Width(92))) { ResetLight(); Live(); }
            }
            if (key)
            {
                if (!overrideLight) ReadLight();
                using (new EditorGUI.DisabledScope(paused))
                {
                    float old=EditorGUIUtility.labelWidth;
                    EditorGUIUtility.labelWidth=105;
                    EditorGUI.BeginChangeCheck();
                    yaw=EditorGUILayout.Slider("Light Yaw",yaw,-180,180);
                    elevation=EditorGUILayout.Slider("Light Elevation",elevation,-90,90);
                    if (EditorGUI.EndChangeCheck()) { overrideLight=true; autoRotate=false; Live(); }
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        bool spin=GUILayout.Toggle(autoRotate,"Auto Light Rotation",GUILayout.Width(146));
                        if (spin!=autoRotate)
                        {
                            autoRotate=spin;
                            overrideLight=true;
                            lastTick=EditorApplication.timeSinceStartup;
                            Live();
                        }
                        EditorGUIUtility.labelWidth=78;
                        speed=EditorGUILayout.Slider("Speed (°/s)",speed,-90,90);
                    }
                    EditorGUIUtility.labelWidth=old;
                }
            }
            if (shadowMode && !string.IsNullOrEmpty(warning)) EditorGUILayout.HelpBox(warning,MessageType.Warning);
        }

        void RenderLive()
        {
            var activePose=animatedPose ?? pose;
            var light=overrideLight && key ? key.transform : null;
            Quaternion rotation=light ? light.localRotation : Quaternion.identity;
            try
            {
                if (light) light.rotation=Quaternion.Euler(elevation,yaw,roll);
                activePose?.Show();
                var meshes=activePose?.meshes ?? targets;
                warning=null;
                ready=shadowMode ? RenderShadows(preview,meshes,original,styled,out warning)
                                 : RenderPair(preview,meshes,original,styled);
                error=ready ? null : shadowMode ? "Choose the full character root and calibrate Face shading on a Toon face material."
                    : "No matching material backups. Choose the character root, apply Toon and reopen Before / After.";
            }
            finally
            {
                if (light) light.localRotation=rotation;
                activePose?.Hide();
            }
        }

        // Only the fringe contribution is removed in the first pass. Both sides
        // use the same Toon slots, face calibration and scene shadow settings.
        internal static bool RenderShadows(Camera camera,Renderer[] renderers,RenderTexture before,RenderTexture after,out string message)
        {
            message=null;
            if (renderers==null) return false;
            var saved=new List<(Renderer r,Material[] slots)>();
            var faces=new List<(Renderer r,FaceFrame frame,int slot,MaterialPropertyBlock prior)>();
            var output=camera.targetTexture;
            var active=RenderTexture.active;
            try
            {
                foreach (var r in renderers)
                {
                    if (!r || !r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff) continue;
                    var current=r.sharedMaterials;
                    var slots=current;
                    if (r.TryGetComponent<StylizedMaterialBackup>(out var backup))
                    {
                        var entry=backup.entries.Find(e=>e.renderer==r);
                        if (entry?.applied!=null && entry.applied.Length==current.Length)
                        {
                            saved.Add((r,current));
                            slots=entry.applied;
                            r.sharedMaterials=slots;
                        }
                    }
                    if (!r.TryGetComponent<FaceFrame>(out var frame) || !frame.isActiveAndEnabled || !frame.head) continue;
                    var m=frame.faceMaterial;
                    int slot=Array.IndexOf(slots,m);
                    if (slot<0 || !m || !m.HasProperty("_FringeEnabled")) continue;
                    if (m.GetFloat("_FaceEnabled")<.5f || !m.GetTexture("_FaceSDF") || m.GetFloat("_FaceStrength")<=0)
                        message="Enable Face SDF, assign its texture and raise Face Strength in Character > Face shading.";
                    else if (m.GetFloat("_FringeEnabled")<.5f || m.GetFloat("_FringeStrength")<=0 ||
                        (frame.dynamicHair ? !frame.hairShader || !frame.hairSource || frame.hairRenderers==null ||
                            !Array.Exists(frame.hairRenderers,h=>h && h.enabled && h.gameObject.activeInHierarchy && Array.IndexOf(h.sharedMaterials,frame.hairSource)>=0)
                            : !m.GetTexture("_FringeMap")))
                        message="Enable Bangs Shadow and raise its strength. Bind Dynamic Hair or assign a baked mask.";
                    else if (m.GetFloat("_ArtPreview")>.5f || Shader.GetGlobalFloat("_VRLDebugView")>.5f)
                        message="Switch Material Preview and Rendering Debug View to Final to see the composite.";
                    var prior=new MaterialPropertyBlock();
                    r.GetPropertyBlock(prior,slot);
                    faces.Add((r,frame,slot,prior));
                    frame.Refresh();
                    var block=new MaterialPropertyBlock();
                    r.GetPropertyBlock(block,slot);
                    block.SetFloat("_FringeEnabled",0);
                    r.SetPropertyBlock(block,slot);
                }
                if (faces.Count==0) return false;
                camera.targetTexture=before;
                camera.Render();
                foreach (var f in faces)
                {
                    f.r.SetPropertyBlock(f.prior.isEmpty ? null : f.prior,f.slot);
                    f.frame.Refresh();
                }
                camera.targetTexture=after;
                camera.Render();
                return true;
            }
            finally
            {
                camera.targetTexture=output;
                RenderTexture.active=active;
                foreach (var f in faces)
                    if (f.r) f.r.SetPropertyBlock(f.prior.isEmpty ? null : f.prior,f.slot);
                foreach (var item in saved) if (item.r) item.r.sharedMaterials=item.slots;
            }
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
                foreach (var item in entries)
                {
                    item.entry.renderer.sharedMaterials = item.entry.applied;
                    if (item.entry.renderer.TryGetComponent<FaceFrame>(out var frame)) frame.Refresh();
                }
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
                gameView = GUILayout.Toolbar(gameView ? 1 : 0,new[]{"Scene","Game"},EditorStyles.toolbarButton,GUILayout.Width(116)) == 1;
                if (EditorGUI.EndChangeCheck()) { ready = false; nextFrame = 0; paused = false; }
                if (GUILayout.Button("Swap",EditorStyles.toolbarButton)) swapped = !swapped;
                if (GUILayout.Button(horizontal ? "Horizontal" : "Vertical",EditorStyles.toolbarButton)) horizontal = !horizontal;
                labels = GUILayout.Toggle(labels,"Labels",EditorStyles.toolbarButton);
                if (GUILayout.Button(paused ? "Resume" : "Pause View",EditorStyles.toolbarButton)) { paused = !paused; nextFrame = 0; }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent("Post Processing","Match Source follows Scene Effects or the selected Game camera. Overrides only affect this preview."),GUILayout.Width(105));
                EditorGUI.BeginChangeCheck();
                postMode=(PostMode)EditorGUILayout.EnumPopup(postMode,GUILayout.Width(118));
                if (EditorGUI.EndChangeCheck()) { ready=false; Live(); }
                if (ready) GUILayout.Label((postEnabled ? "Post On" : "Post Off")+"  /  "+(bufferHDR ? "HDR" : "LDR"),EditorStyles.miniLabel);
            }
            DrawAnimationPreview();
            Controls();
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
                EditorGUI.HelpBox(bounds,"Open Scene view or assign the Game view camera.",MessageType.Info);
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
            string left=shadowMode ? "Face SDF" : "BEFORE";
            string right=shadowMode ? "SDF + Bangs" : "AFTER";
            float size=shadowMode ? 112 : 80;
            if (horizontal ? first.height>40 : first.width>size+16)
                GUI.Box(new Rect(area.x+8,area.y+10,size,22),swapped ? right : left);
            if (horizontal ? area.yMax-first.yMax>40 : area.xMax-first.xMax>size+16)
                GUI.Box(new Rect(area.xMax-size-8,horizontal ? area.yMax-32 : area.y+10,size,22),swapped ? left : right);
        }
    }
}
