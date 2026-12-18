using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace VRL.Stylized
{
    // Editor-only geometry in the same repeated base UV space used by the Toon shader.
    internal sealed class UVRegionGeometry
    {
        internal struct Triangle
        {
            public Vector2 a,b,c;
            public int island;
            public bool Contains(Vector2 p)
            {
                float x = Cross(b-a,p-a), y = Cross(c-b,p-b), z = Cross(a-c,p-c);
                return (x>=0 && y>=0 && z>=0) || (x<=0 && y<=0 && z<=0);
            }

            static bool Separated(Vector2 a,Vector2 b,Vector2 c,Rect box)
            {
                Vector2 edge = b-a;
                float side = Cross(edge,box.center-a);
                float half = (Mathf.Abs(edge.x)*box.height + Mathf.Abs(edge.y)*box.width)*0.5f;
                return Cross(edge,c-a)>0 ? side+half<=0 : side-half>=0;
            }

            public bool Intersects(Rect box)
            {
                if (Mathf.Max(a.x,Mathf.Max(b.x,c.x))<=box.xMin || Mathf.Min(a.x,Mathf.Min(b.x,c.x))>=box.xMax ||
                    Mathf.Max(a.y,Mathf.Max(b.y,c.y))<=box.yMin || Mathf.Min(a.y,Mathf.Min(b.y,c.y))>=box.yMax) return false;
                return !Separated(a,b,c,box) && !Separated(b,c,a,box) && !Separated(c,a,b,box);
            }
        }

        internal readonly List<Triangle> triangles = new List<Triangle>();
        internal readonly List<Rect> islands = new List<Rect>();
        internal int skipped;
        internal bool limited;
        const int Limit = 250000;
        static float Cross(Vector2 a,Vector2 b) => a.x*b.y - a.y*b.x;
        static readonly Rect Tile = new Rect(0,0,1,1);

        internal static Mesh MeshOf(Renderer r)
        {
            if (!r) return null;
            return r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
        }

        internal static List<int> Slots(Renderer renderer,Material material)
        {
            var slots = new List<int>();
            var mesh = MeshOf(renderer);
            if (!mesh || mesh.subMeshCount == 0) return slots;
            var current = renderer.sharedMaterials;
            var backup = renderer.GetComponent<StylizedMaterialBackup>();
            var applied = backup ? backup.entries.Find(e => e.renderer == renderer)?.applied : null;
            for (int i=0;i<current.Length;i++)
            {
                if (current[i]!=material && (applied==null || i>=applied.Length || applied[i]!=material)) continue;
                int slot = Mathf.Min(i,mesh.subMeshCount-1);
                if (!slots.Contains(slot)) slots.Add(slot);
            }
            return slots;
        }

        internal void Add(Mesh mesh,List<int> slots,Vector2 scale,Vector2 offset)
        {
            if (!mesh || !mesh.HasVertexAttribute(VertexAttribute.TexCoord0)) { skipped++; return; }
            // MeshUtility permits imported meshes with Read/Write disabled, without changing importer settings.
            using var snapshot = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);
            var data = snapshot[0];
            using var uv = new NativeArray<Vector2>(data.vertexCount,Allocator.Temp);
            using var pos = new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);
            data.GetUVs(0,uv);
            data.GetVertices(pos);
            var ids = new Dictionary<(Vector3,Vector2),int>();
            var edges = new Dictionary<(int,int),int>();
            var parents = new List<int>();
            var pieces = new List<Triangle>();
            int Root(int id)
            {
                while (parents[id]!=id) { parents[id]=parents[parents[id]]; id=parents[id]; }
                return id;
            }
            int Vertex(int index)
            {
                var key = (pos[index],uv[index]);
                if (!ids.TryGetValue(key,out int id)) ids[key]=id=ids.Count;
                return id;
            }
            void Join(int i,int j,int face)
            {
                var edge = i<j ? (i,j) : (j,i);
                if (edges.TryGetValue(edge,out int prior)) parents[Root(face)] = Root(prior);
                else edges[edge] = face;
            }
            foreach (int sub in slots)
            {
                var desc = data.GetSubMesh(sub);
                if (desc.topology!=MeshTopology.Triangles) { skipped++; continue; }
                using var indices = new NativeArray<int>(desc.indexCount,Allocator.Temp);
                data.GetIndices(indices,sub,true);
                for (int k=0;k+2<indices.Length;k+=3)
                {
                    if (triangles.Count+pieces.Count>=Limit) { limited=true; break; }
                    int i=indices[k],j=indices[k+1],l=indices[k+2];
                    var a=Vector2.Scale(uv[i],scale)+offset;
                    var b=Vector2.Scale(uv[j],scale)+offset;
                    var c=Vector2.Scale(uv[l],scale)+offset;
                    float area=Cross(b-a,c-a);
                    if (float.IsNaN(area) || float.IsInfinity(area) || Mathf.Abs(area)<1e-14f) continue;
                    var lo = Vector2Int.FloorToInt(Vector2.Min(a,Vector2.Min(b,c)));
                    var hi = Vector2Int.CeilToInt(Vector2.Max(a,Vector2.Max(b,c)));
                    if ((long)hi.x-lo.x>16 || (long)hi.y-lo.y>16) { limited=true; continue; }
                    int face=parents.Count;
                    parents.Add(face);
                    int u=Vertex(i),v=Vertex(j),w=Vertex(l);
                    Join(u,v,face); Join(v,w,face); Join(w,u,face);
                    for (int x=lo.x;x<hi.x;x++)
                    for (int y=lo.y;y<hi.y;y++)
                    {
                        var tile = new Vector2(x,y);
                        var t = new Triangle { a=a-tile,b=b-tile,c=c-tile,island=face };
                        if (t.Intersects(Tile)) pieces.Add(t);
                    }
                }
            }
            var groups = new Dictionary<int,int>();
            foreach (var piece in pieces)
            {
                var t=piece;
                int root=Root(t.island);
                Vector2 min=Vector2.Max(Vector2.zero,Vector2.Min(t.a,Vector2.Min(t.b,t.c)));
                Vector2 max=Vector2.Min(Vector2.one,Vector2.Max(t.a,Vector2.Max(t.b,t.c)));
                if (!groups.TryGetValue(root,out int id))
                {
                    groups[root]=id=islands.Count;
                    islands.Add(new Rect(min,max-min));
                }
                else
                {
                    var box=islands[id];
                    min=Vector2.Min(box.min,min); max=Vector2.Max(box.max,max);
                    islands[id]=new Rect(min,max-min);
                }
                t.island=id;
                triangles.Add(t);
            }
        }

        internal HashSet<int> Hits(Vector2 point)
        {
            var ids=new HashSet<int>();
            foreach (var t in triangles) if (t.Contains(point)) ids.Add(t.island);
            return ids;
        }

        internal int Count(Rect box,out int faces)
        {
            faces=0;
            var ids=new HashSet<int>();
            if (box.width>0 && box.height>0)
                foreach (var t in triangles) if (t.Intersects(box)) { faces++; ids.Add(t.island); }
            return ids.Count;
        }
    }
}
