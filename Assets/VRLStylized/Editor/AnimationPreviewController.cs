using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace VRL.Stylized
{
    public sealed partial class SplitComparisonWindow
    {
        bool animationOpen, playing, locked, loop=true, resumePlayback;
        Transform clipRoot;
        AnimationClip currentClip;
        ComparisonPose animatedPose;
        readonly List<AnimationClip> available=new List<AnimationClip>();
        float time, playbackSpeed=1;
        double lastSample;
        string animationError;
        bool Frozen => pose!=null || locked;
        float Rate => currentClip ? Mathf.Max(1,currentClip.frameRate) : 1;
        int EndFrame => currentClip ? Mathf.CeilToInt(currentClip.length*Rate-.0001f) : 0;
        int Frame => currentClip && time>=currentClip.length ? EndFrame : Mathf.RoundToInt(time*Rate);

        void ChooseRoot(GameObject root)
        {
            clipRoot=root ? root.transform : null;
            if (targets!=null)
                foreach (var r in targets)
                {
                    if (!r) continue;
                    var animator=r.GetComponentInParent<Animator>();
                    if (animator) { clipRoot=animator.transform; break; }
                    if (!clipRoot) clipRoot=r.transform;
                }
            LoadClips();
        }

        void LoadClips()
        {
            available.Clear();
            if (!clipRoot) return;
            void Add(AnimationClip clip)
            {
                if (clip && !clip.name.StartsWith("__preview__") && !available.Contains(clip)) available.Add(clip);
            }
            foreach (var clip in AnimationUtility.GetAnimationClips(clipRoot.gameObject)) Add(clip);
            var path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(clipRoot.gameObject);
            if (!string.IsNullOrEmpty(path))
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (asset is AnimationClip clip) Add(clip);
        }

        void StopAnimationPreview()
        {
            animatedPose?.Dispose();
            animatedPose=null;
            currentClip=null;
            time=0;
            playing=locked=resumePlayback=false;
            animationError=null;
        }

        void SelectClip(AnimationClip clip)
        {
            StopAnimationPreview();
            ClearPose();
            Live();
            if (!clip) return;
            try
            {
                if (!clipRoot || targets==null || !Array.Exists(targets,r=>r && r.transform.IsChildOf(clipRoot)))
                    throw new InvalidOperationException("Choose the animation root of the character opened in this window.");
                currentClip=clip;
                animatedPose=new ComparisonPose(targets,clipRoot,clip);
                animatedPose.Sample(0);
                if (!clip.humanMotion)
                {
                    var bindings=AnimationUtility.GetCurveBindings(clip);
                    if (!Array.Exists(bindings,b=>(b.type==typeof(Transform) || b.type==typeof(SkinnedMeshRenderer)) &&
                        (string.IsNullOrEmpty(b.path) || clipRoot.Find(b.path))))
                        animationError="No matching transform or blend shape paths. Check the root and clip rig.";
                }
            }
            catch (Exception ex) { StopAnimationPreview(); animationError=ex.Message; }
        }

        void Seek(float seconds)
        {
            if (!currentClip || locked) return;
            time=Mathf.Clamp(seconds,0,currentClip.length);
            try { animatedPose.Sample(time); }
            catch (Exception ex) { StopAnimationPreview(); animationError=ex.Message; }
        }

        void Step(int delta)
        {
            playing=false;
            Seek(Mathf.Clamp(Frame+delta,0,EndFrame)/Rate);
            Live();
        }

        void ToggleClipFreeze()
        {
            locked=!locked;
            if (locked) { resumePlayback=playing; playing=false; }
            else { playing=resumePlayback; lastSample=EditorApplication.timeSinceStartup; }
        }

        void UpdateAnimation(double now)
        {
            if (animatedPose==null) return;
            if (!clipRoot || !currentClip)
            {
                StopAnimationPreview();
                animationError="The animation root or clip was removed. Reopen the character.";
                return;
            }
            if (paused || locked || !playing) { lastSample=now; return; }
            if (now<nextFrame || now-lastSample<Interval) return;
            float next=time+(float)(now-lastSample)*playbackSpeed;
            lastSample=now;
            if (next>=currentClip.length)
            {
                if (loop && currentClip.length>0) next=Mathf.Repeat(next,currentClip.length);
                else { playing=false; next=currentClip.length; }
            }
            Seek(next);
        }

        void DrawAnimationPreview()
        {
            string suffix=locked ? "  /  Frozen" : playing ? "  /  Playing" : animatedPose!=null ? "  /  Paused" : "";
            animationOpen=EditorGUILayout.Foldout(animationOpen,"Animation Preview Controller"+suffix,true,EditorStyles.foldoutHeader);
            if (!animationOpen) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("Use Edit Mode for clip playback. Freeze Pose can capture the running game.",MessageType.Info);
                return;
            }
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUI.DisabledScope(locked))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label("Animation Root",GUILayout.Width(102));
                        var root=(Transform)EditorGUILayout.ObjectField(clipRoot,typeof(Transform),true);
                        if (root!=clipRoot) { StopAnimationPreview(); clipRoot=root; LoadClips(); Live(); }
                        if (GUILayout.Button("Refresh",GUILayout.Width(67))) LoadClips();
                    }
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label("Animation Clip",GUILayout.Width(102));
                        var clip=(AnimationClip)EditorGUILayout.ObjectField(currentClip,typeof(AnimationClip),false);
                        if (clip!=currentClip) SelectClip(clip);
                        using (new EditorGUI.DisabledScope(available.Count==0))
                            if (GUILayout.Button("Clips ("+available.Count+")",GUILayout.Width(78)))
                            {
                                var menu=new GenericMenu();
                                foreach (var item in available)
                                {
                                    var choice=item;
                                    if (choice) menu.AddItem(new GUIContent((available.IndexOf(item)+1)+". "+item.name.Replace('/','-')),
                                        item==currentClip,()=>SelectClip(choice));
                                }
                                menu.ShowAsContext();
                            }
                    }
                }
                if (!string.IsNullOrEmpty(animationError)) EditorGUILayout.HelpBox(animationError,MessageType.Warning);
                if (!currentClip)
                {
                    EditorGUILayout.HelpBox("Drag a clip from Project or choose Clips. The preview animates a copy. Pick the root that matches the clip paths.",MessageType.None);
                    return;
                }
                using (new EditorGUI.DisabledScope(locked || paused))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Prev Frame")) Step(-1);
                        if (GUILayout.Button(playing ? "Pause Clip" : "Play Clip"))
                        {
                            if (!playing && time>=currentClip.length) Seek(0);
                            playing=!playing;
                            lastSample=EditorApplication.timeSinceStartup;
                            Live();
                        }
                        if (GUILayout.Button("Next Frame")) Step(1);
                        loop=GUILayout.Toggle(loop,"Loop",GUILayout.Width(54));
                    }
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUI.BeginChangeCheck();
                        float seconds=GUILayout.HorizontalSlider(time,0,Mathf.Max(.0001f,currentClip.length));
                        if (EditorGUI.EndChangeCheck()) { playing=false; Seek(seconds); Live(); }
                        GUILayout.Label($"{time:0.00} / {currentClip.length:0.00} s",GUILayout.Width(100));
                    }
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label($"Frame {Frame}/{EndFrame} · {Rate:0.##} fps",GUILayout.Width(160));
                        GUILayout.Label("Speed",GUILayout.Width(42));
                        playbackSpeed=EditorGUILayout.Slider(playbackSpeed,.1f,2);
                    }
                }
                if (GUILayout.Button("Stop & Return to Scene Pose")) { StopAnimationPreview(); Live(); }
            }
        }
    }
}
