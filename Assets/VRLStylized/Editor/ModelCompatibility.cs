using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace VRL.Stylized
{
    internal static class ModelCompatibility
    {
        internal struct Finding
        {
            public Object target;
            public string text;
            public MessageType level;
        }

        // Sample interior texels only. Shared edges do not count as UV overlaps.
        internal static bool Overlap(UVRegionGeometry g,out bool limited)
        {
            const int size=128;
            var seen=new bool[size*size];
            int budget=2000000;
            limited=false;
            foreach (var t in g.triangles)
            {
                Vector2 lo=Vector2.Max(Vector2.zero,Vector2.Min(t.a,Vector2.Min(t.b,t.c)))*size;
                Vector2 hi=Vector2.Min(Vector2.one,Vector2.Max(t.a,Vector2.Max(t.b,t.c)))*size;
                for (int y=(int)lo.y;y<hi.y;y++)
                for (int x=(int)lo.x;x<hi.x;x++)
                {
                    if (--budget<0) { limited=true; return false; }
                    Vector2 p=new Vector2(x+.417f,y+.623f)/size;
                    if (!t.Contains(p)) continue;
                    int pixel=x+y*size;
                    if (seen[pixel]) return true;
                    seen[pixel]=true;
                }
            }
            return false;
        }

        internal static List<Finding> Scan(List<Renderer> meshes,bool deep)
        {
            var result=new List<Finding>();
            void Add(Object obj,string msg,MessageType level=MessageType.Warning) =>
                result.Add(new Finding{target=obj,text=obj.name+" · "+msg,level=level});
            var uses=new Dictionary<Material,List<Renderer>>();
            var animators=new HashSet<Animator>();
            bool head=false,skinned=false;
            foreach (var r in meshes)
            {
                var mesh=UVRegionGeometry.MeshOf(r);
                if (!mesh || mesh.vertexCount==0) { Add(r,"Missing or empty mesh. Assign geometry.",MessageType.Error); continue; }
                if (!mesh.HasVertexAttribute(VertexAttribute.TexCoord0)) Add(r,"No UV0. Unwrap before using textures or masks.");
                if (!mesh.HasVertexAttribute(VertexAttribute.Normal)) Add(r,"No normals. Import or calculate normals for lighting.",MessageType.Error);
                if (!mesh.HasVertexAttribute(VertexAttribute.Tangent)) Add(r,"No tangents. Generate them for tangent-based shading.",MessageType.Info);
                if (!mesh.isReadable && r is MeshRenderer) Add(r,"Read/Write is off. Use Dynamic hair or enable it for static bangs baking.",MessageType.Info);
                if (r is SkinnedMeshRenderer skin)
                {
                    skinned=true;
                    var bones=skin.bones;
                    if (bones.Length!=mesh.bindposeCount || System.Array.Exists(bones,b=>!b))
                        Add(r,"Bone bindings are incomplete. Check the skeleton and bind poses.");
                    if (!skin.rootBone) Add(r,"No root bone. Check animated bounds.",MessageType.Info);
                    foreach (var b in bones)
                        if (b && (b.name.ToLowerInvariant().Contains("head") || b.name.Contains("頭") || b.name.Contains("头")))
                        {
                            if (!head) Add(b,"Possible head bone. Verify before calibration.",MessageType.Info);
                            head=true; break;
                        }
                }
                var animator=r.GetComponentInParent<Animator>();
                if (animator && animators.Add(animator) && animator.avatar && animator.avatar.isValid && animator.isHuman)
                {
                    var bone=animator.GetBoneTransform(HumanBodyBones.Head);
                    if (bone) { head=true; Add(bone,"Humanoid head bone.",MessageType.Info); }
                }
                var frame=r.GetComponent<FaceFrame>();
                if (frame && frame.head) head=true;
                var slots=r.sharedMaterials;
                if (slots.Length!=mesh.subMeshCount) Add(r,"Slot and submesh counts differ. Check material assignments.");
                foreach (var m in slots)
                {
                    if (!m) { Add(r,"Empty material slot. Assign a material.",MessageType.Error); continue; }
                    if (!uses.TryGetValue(m,out var list)) uses.Add(m,list=new List<Renderer>());
                    list.Add(r);
                }
            }
            if (skinned && !head && meshes.Count>0) Add(meshes[0],"Head not identified. Set a head anchor manually for face shading.",MessageType.Info);
            foreach (var pair in uses)
            {
                var m=pair.Key;
                if (!m.shader || !m.shader.isSupported || m.shader.name=="Hidden/InternalErrorShader")
                    Add(m,"Missing or unsupported shader. Assign a compatible shader.",MessageType.Error);
                else if (m.shader.name!="VRL/Stylized Toon")
                    Add(m,m.renderQueue>=3000 ? "Transparent material. Review manually before conversion." : "Use Apply Toon to enable VRL controls.",MessageType.Info);
                if (pair.Value.Count>1) Add(m,$"Shared by {pair.Value.Count} slots. Changes affect all users.",MessageType.Info);
                if (!deep) continue;
                var geo=new UVRegionGeometry();
                string key=m.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
                Vector2 scale=m.HasProperty(key) ? m.GetTextureScale(key) : Vector2.one;
                Vector2 offset=m.HasProperty(key) ? m.GetTextureOffset(key) : Vector2.zero;
                foreach (var r in new HashSet<Renderer>(pair.Value))
                {
                    var indices=new List<int>();
                    var slots=r.sharedMaterials;
                    var mesh=UVRegionGeometry.MeshOf(r);
                    for (int i=0;i<slots.Length && i<mesh.subMeshCount;i++) if (slots[i]==m) indices.Add(i);
                    try { geo.Add(mesh,indices,scale,offset); }
                    catch (System.Exception ex) { Add(r,"UV scan unavailable. "+ex.Message); }
                }
                if (Overlap(geo,out bool capped)) Add(m,"Possible UV overlap. Check mirrored or tiled islands in UV Region Picker before painting.");
                if (geo.skipped>0 || geo.limited || capped || geo.triangles.Count==0)
                    Add(m,"Incomplete UV scan. Check UV0, triangle topology and tiling manually.",MessageType.Info);
            }
            return result;
        }
    }
}
