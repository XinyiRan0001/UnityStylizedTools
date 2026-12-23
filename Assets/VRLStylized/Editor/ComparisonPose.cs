using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine;

namespace VRL.Stylized
{
    // A static freeze bakes once. Clip preview builds an isolated skeleton instead.
    internal sealed class ComparisonPose : IDisposable
    {
        readonly Dictionary<Transform,Transform> nodes = new Dictionary<Transform,Transform>();
        readonly Dictionary<Renderer,Renderer> copies = new Dictionary<Renderer,Renderer>();
        readonly List<Mesh> baked = new List<Mesh>();
        readonly List<GameObject> roots = new List<GameObject>();
        readonly Dictionary<Renderer,bool> visibility = new Dictionary<Renderer,bool>();
        internal readonly Renderer[] meshes;

        Transform animationRoot;
        AnimationClip clip;
        PlayableGraph graph;
        AnimationClipPlayable playable;

        Transform Snapshot(Transform t)
        {
            if (!t) return null;
            if (nodes.TryGetValue(t,out var found)) return found;
            var parent=Snapshot(t.parent);
            var go=EditorUtility.CreateGameObjectWithHideFlags(t.name,HideFlags.HideAndDontSave);
            if (parent) go.transform.SetParent(parent,false);
            else roots.Add(go);
            var copy=go.transform;
            copy.SetLocalPositionAndRotation(t.localPosition,t.localRotation);
            copy.localScale=t.localScale;
            go.layer=t.gameObject.layer;
            nodes.Add(t,copy);
            return copy;
        }

        internal ComparisonPose(Renderer[] targets) : this(targets,null,null) {}

        internal ComparisonPose(Renderer[] targets,Transform root,AnimationClip source)
        {
            try
            {
                clip=source;
                if (source)
                {
                    if (!root || !root.gameObject.scene.IsValid())
                        throw new InvalidOperationException("Choose the character root in the scene.");
                    animationRoot=Snapshot(root);
                    // Preserve bone names, sibling order and intermediate paths for binding.
                    foreach (var child in root.GetComponentsInChildren<Transform>(true)) Snapshot(child);
                }
                foreach (var r in targets)
                {
                    if (!r || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy || copies.ContainsKey(r)) continue;
                    Mesh mesh=UVRegionGeometry.MeshOf(r);
                    if (!mesh) continue;
                    if (source && !r.transform.IsChildOf(root)) continue;
                    if (!source && r is SkinnedMeshRenderer skin)
                    {
                        mesh=new Mesh { hideFlags=HideFlags.HideAndDontSave };
                        baked.Add(mesh);
                        skin.BakeMesh(mesh,false);
                    }
                    var go=Snapshot(r.transform).gameObject;
                    Renderer copy;
                    if (source && r is SkinnedMeshRenderer animated)
                    {
                        var skinned=go.AddComponent<SkinnedMeshRenderer>();
                        skinned.sharedMesh=mesh;
                        skinned.bones=Array.ConvertAll(animated.bones,Snapshot);
                        skinned.rootBone=Snapshot(animated.rootBone);
                        skinned.localBounds=animated.localBounds;
                        skinned.updateWhenOffscreen=true;
                        skinned.quality=animated.quality;
                        for (int i=0;i<mesh.blendShapeCount;i++)
                            skinned.SetBlendShapeWeight(i,animated.GetBlendShapeWeight(i));
                        copy=skinned;
                    }
                    else
                    {
                        go.AddComponent<MeshFilter>().sharedMesh=mesh;
                        copy=go.AddComponent<MeshRenderer>();
                    }
                    copy.forceRenderingOff=true;
                    copy.shadowCastingMode=r.shadowCastingMode;
                    copy.receiveShadows=r.receiveShadows;
                    copy.renderingLayerMask=r.renderingLayerMask;
                    copy.lightProbeUsage=r.lightProbeUsage;
                    copy.reflectionProbeUsage=r.reflectionProbeUsage;
                    copy.sharedMaterials=r.sharedMaterials;
                    copies.Add(r,copy);
                    if (r.TryGetComponent<StylizedMaterialBackup>(out var backup))
                    {
                        var entry=backup.entries.Find(x=>x.renderer==r);
                        if (entry!=null) go.AddComponent<StylizedMaterialBackup>().entries.Add(
                            new StylizedMaterialBackup.Entry{renderer=copy,originals=entry.originals,applied=entry.applied});
                    }
                }
                if (copies.Count==0) throw new InvalidOperationException("Select an active character mesh first.");
                foreach (var pair in copies)
                {
                    if (!pair.Key.TryGetComponent<FaceFrame>(out var src) || !src.isActiveAndEnabled) continue;
                    var dst=pair.Value.gameObject.AddComponent<FaceFrame>();
                    dst.enabled=false;
                    dst.head=Snapshot(src.head);
                    dst.center=src.center;
                    dst.right=src.right;
                    dst.forward=src.forward;
                    dst.width=src.width;
                    dst.height=src.height;
                    dst.faceMaterial=src.faceMaterial;
                    dst.dynamicHair=src.dynamicHair;
                    dst.hairShader=src.hairShader;
                    dst.hairSource=src.hairSource;
                    if (src.hairRenderers!=null)
                        dst.hairRenderers=Array.ConvertAll(src.hairRenderers,r=>r && copies.TryGetValue(r,out var hair) ? hair : null);
                }
                meshes=new List<Renderer>(copies.Values).ToArray();
                if (source && source.humanMotion)
                {
                    var original=root.GetComponent<Animator>();
                    if (!original || !original.avatar || !original.avatar.isValid || !original.avatar.isHuman)
                        throw new InvalidOperationException("Humanoid clips need a root with a valid Humanoid Animator avatar.");
                    var animator=animationRoot.gameObject.AddComponent<Animator>();
                    animator.avatar=original.avatar;
                    animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                    animator.fireEvents=false;
                    animator.applyRootMotion=false;
                    graph=PlayableGraph.Create("VRL Clip Preview");
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    playable=AnimationClipPlayable.Create(graph,source);
                    playable.SetSpeed(0);
                    AnimationPlayableOutput.Create(graph,"Pose",animator).SetSourcePlayable(playable);
                    graph.Play();
                }
            }
            catch { Dispose(); throw; }
        }

        internal void Sample(float time)
        {
            if (!clip || !animationRoot) throw new InvalidOperationException("Select a valid clip and root.");
            if (graph.IsValid())
            {
                playable.SetTime(time);
                graph.Evaluate(0);
            }
            else clip.SampleAnimation(animationRoot.gameObject,time);
            foreach (var mesh in meshes) mesh.forceRenderingOff=true;
        }

        internal void Show()
        {
            var block=new MaterialPropertyBlock();
            foreach (var pair in copies)
            {
                var r=pair.Key;
                var copy=pair.Value;
                if (!r || !copy) throw new InvalidOperationException("The character changed. Release the pose and reopen the preview.");
                visibility[r]=r.forceRenderingOff;
                r.forceRenderingOff=true;
                copy.forceRenderingOff=false;
                var slots=r.sharedMaterials;
                copy.sharedMaterials=slots;
                r.GetPropertyBlock(block);
                copy.SetPropertyBlock(block.isEmpty ? null : block);
                for (int i=0;i<slots.Length;i++)
                {
                    r.GetPropertyBlock(block,i);
                    copy.SetPropertyBlock(block.isEmpty ? null : block,i);
                }
                if (copy.TryGetComponent<FaceFrame>(out var frame)) frame.enabled=true;
            }
        }

        internal void Hide()
        {
            foreach (var pair in visibility) if (pair.Key) pair.Key.forceRenderingOff=pair.Value;
            visibility.Clear();
            foreach (var copy in meshes)
                if (copy) copy.forceRenderingOff=true;
        }

        public void Dispose()
        {
            if (graph.IsValid()) graph.Destroy();
            if (meshes!=null) Hide();
            foreach (var root in roots) if (root) UnityEngine.Object.DestroyImmediate(root);
            foreach (var mesh in baked) if (mesh) UnityEngine.Object.DestroyImmediate(mesh);
            roots.Clear();
            baked.Clear();
        }
    }
}
