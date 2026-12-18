using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace VRL.Stylized
{
    public sealed class UVRegionPicker : EditorWindow
    {
        [SerializeField] Material target;
        [SerializeField] List<Renderer> sources;
        [SerializeField] bool sockets;
        int region, tool, filter;
        bool texture = true, wire = true, dragging;
        Vector2 start, end, pan, scale, offset;
        float zoom = 1;
        string notice;
        UVRegionGeometry geometry;
        Vector3[] lines;
        string[] names;
        Rect checkedRect;
        string coverage;
        int hits;

        internal static void Open(Material material,List<Renderer> renderers,bool eye)
        {
            var w = GetWindow<UVRegionPicker>("UV Region Picker");
            w.minSize = new Vector2(410,420);
            w.target = material;
            w.sources = new List<Renderer>(renderers);
            w.sockets = eye;
            w.region = w.filter = w.tool = 0;
            w.geometry = null;
            w.dragging = false;
            w.Fit();
            w.Show();
        }

        void OnEnable() => Undo.undoRedoPerformed += Repaint;
        void OnDisable() => Undo.undoRedoPerformed -= Repaint;
        void Fit() { zoom = 1; pan = Vector2.zero; notice = null; }
        string Property(int i) => sockets ? (i==0 ? "_SocketArea" : "_SocketAreaB") : "_BrowUV"+i;
        internal static Rect Decode(Vector4 v,bool eye) => eye
            ? new Rect(v.x-v.z,v.y-v.w,2*v.z,2*v.w)
            : Rect.MinMaxRect(v.x,v.y,v.z,v.w);
        internal static Vector4 Encode(Rect r,bool eye) => eye
            ? new Vector4(r.center.x,r.center.y,r.width/2,r.height/2)
            : new Vector4(r.xMin,r.yMin,r.xMax,r.yMax);
        Rect Read(int i) => Decode(target.GetVector(Property(i)),sockets);
        void Apply(Rect box)
        {
            Undo.RecordObject(target,"Edit UV region");
            target.SetVector(Property(region),Encode(box,sockets));
            EditorUtility.SetDirty(target);
            notice = null;
            SceneView.RepaintAll();
            Repaint();
        }

        void Build()
        {
            scale = target.GetTextureScale("_BaseMap");
            offset = target.GetTextureOffset("_BaseMap");
            geometry = new UVRegionGeometry();
            coverage = notice = null;
            var labels = new List<string>{"All matching meshes"};
            var points = new List<Vector3>();
            foreach (var renderer in sources)
            {
                var slots = UVRegionGeometry.Slots(renderer,target);
                if (slots.Count==0) continue;
                labels.Add(labels.Count+" · "+renderer.name);
                if (filter!=0 && filter!=labels.Count-1) continue;
                try { geometry.Add(UVRegionGeometry.MeshOf(renderer),slots,scale,offset); }
                catch (System.Exception e) { geometry.skipped++; Debug.LogWarning(e.Message,renderer); }
            }
            names = labels.ToArray();
            if (filter>=names.Length) { filter=0; Build(); return; }
            foreach (var t in geometry.triangles)
            {
                points.Add(t.a); points.Add(t.b); points.Add(t.b);
                points.Add(t.c); points.Add(t.c); points.Add(t.a);
            }
            lines = points.ToArray();
        }

        void OnGUI()
        {
            if (!target || !target.HasProperty(Property(0)) || !target.HasProperty("_BaseMap"))
            {
                EditorGUILayout.HelpBox("Open the picker from a VRL Toon material.",MessageType.Info);
                return;
            }
            if (geometry==null || scale!=target.GetTextureScale("_BaseMap") || offset!=target.GetTextureOffset("_BaseMap")) Build();
            GUILayout.Label((sockets ? "Eye Socket Lighting" : "Hair Transparency")+"  /  "+target.name,EditorStyles.boldLabel);
            GUILayout.BeginHorizontal();
            int selected = EditorGUILayout.Popup(filter,names);
            if (GUILayout.Button("Refresh",GUILayout.Width(75)) || filter!=selected) { filter=selected; Build(); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            region = GUILayout.Toolbar(region,new[]{"Region A","Region B"});
            tool = GUILayout.Toolbar(tool,new[]{"Box","Island"});
            GUILayout.EndHorizontal();
            Rect box = Read(region);
            var map = target.GetTexture("_BaseMap") as Texture2D;
            GUILayout.BeginHorizontal();
            texture = GUILayout.Toggle(texture,"Texture");
            wire = GUILayout.Toggle(wire,"UVs");
            if (GUILayout.Button("Fit")) Fit();
            bool frame = GUILayout.Button("Frame region");
            if (GUILayout.Button("Clear")) { Apply(default); box=default; }
            GUILayout.EndHorizontal();
            GUILayout.Label("Drag a box or click an island to apply. Scroll to zoom. Right-drag to pan.",EditorStyles.wordWrappedMiniLabel);
            if (coverage==null || box!=checkedRect)
            {
                checkedRect = box;
                hits = geometry.Count(box,out int faces);
                coverage = $"{hits} islands · {faces} triangles in bounds   |   {box.xMin:F4}, {box.yMin:F4} — {box.xMax:F4}, {box.yMax:F4}";
            }
            GUILayout.Label(coverage,EditorStyles.miniLabel);
            string warning = notice;
            if (lines.Length==0) warning += " No usable UV0 geometry. Box mode still works.";
            if (!map) warning += " No 2D base texture.";
            if (geometry.limited || geometry.skipped>0) warning += " Incomplete preview. Check UVs, topology or tiling.";
            if (hits>1) warning += " Multiple islands in bounds. Check for unwanted features.";
            if (filter!=0) warning += " Mesh filter affects preview only.";
            EditorGUILayout.HelpBox(string.IsNullOrEmpty(warning)
                ? (sockets ? "Socket corners are clipped in the shader. " : "Islands use rectangular bounds. ")+"Shared UVs affect all matching pixels."
                : warning, string.IsNullOrEmpty(warning)?MessageType.Info:MessageType.Warning);
            Rect canvas = GUILayoutUtility.GetRect(10,10000,10,10000,GUILayout.ExpandHeight(true));
            if (Event.current.type==EventType.Layout) return;
            float aspect = map ? (float)map.width/map.height : 1;
            Vector2 size = new Vector2(aspect,1)*Mathf.Min(canvas.width/aspect,canvas.height);
            if (frame && box.width>0 && box.height>0)
            {
                zoom = Mathf.Clamp(.8f*Mathf.Min(canvas.width/(box.width*size.x),canvas.height/(box.height*size.y)),1,512);
                pan = Vector2.Scale(new Vector2(.5f-box.center.x,box.center.y-.5f),size)*zoom;
            }
            EditorGUI.DrawRect(canvas,new Color(.08f,.08f,.08f));
            GUI.BeginGroup(canvas);
            Rect tile = new Rect(canvas.size/2+pan-size*zoom/2,size*zoom);
            InputEvents(tile,new Rect(Vector2.zero,canvas.size));
            if (Event.current.type==EventType.Repaint)
            {
                GUI.BeginGroup(tile);
                Rect bounds = new Rect(Vector2.zero,tile.size);
                EditorGUI.DrawRect(bounds,Color.gray);
                if (texture && map) EditorGUI.DrawPreviewTexture(bounds,map);
                if (wire && lines.Length>0)
                {
                    using (new Handles.DrawingScope(new Color(.3f,1,1,.46f),
                        Matrix4x4.TRS(Vector3.up*tile.height,Quaternion.identity,new Vector3(tile.width,-tile.height,1))))
                        Handles.DrawLines(lines);
                }
                DrawBox(Read(1-region),tile.size,new Color(1,.45f,.15f));
                DrawBox(dragging ? DragBox() : box,tile.size,Color.green);
                GUI.EndGroup();
            }
            GUI.EndGroup();
        }

        static void DrawBox(Rect r,Vector2 size,Color color)
        {
            if (r.width<=0 || r.height<=0) return;
            Rect b = new Rect(r.x*size.x,(1-r.yMax)*size.y,r.width*size.x,r.height*size.y);
            EditorGUI.DrawRect(b,new Color(color.r,color.g,color.b,.2f));
            foreach (float x in new[]{b.xMin,b.xMax}) EditorGUI.DrawRect(new Rect(x,b.y,2,b.height),color);
            foreach (float y in new[]{b.yMin,b.yMax}) EditorGUI.DrawRect(new Rect(b.x,y,b.width,2),color);
        }

        Rect DragBox() => new Rect(Vector2.Min(start,end),Vector2.Max(start,end)-Vector2.Min(start,end));
        void InputEvents(Rect tile,Rect canvas)
        {
            Event e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            Vector2 p = e.mousePosition;
            Vector2 uv = Rect.PointToNormalized(tile,p);
            uv.y = 1-uv.y;
            if (e.type==EventType.ScrollWheel && canvas.Contains(p) && !dragging)
            {
                float old = zoom;
                zoom = Mathf.Clamp(zoom*Mathf.Pow(1.12f,-e.delta.y),1,512);
                pan += (p-tile.center)*(1-zoom/old);
            }
            else if (e.type==EventType.MouseDown && canvas.Contains(p))
            {
                if (e.button==0)
                {
                    if (!tile.Contains(p)) return;
                    if (tool==1)
                    {
                        var found = geometry.Hits(uv);
                        if (found.Count!=1) notice = found.Count==0 ? "No island here." : "Overlapping islands. Try filtering by mesh.";
                        else foreach (int i in found) Apply(geometry.islands[i]);
                    }
                    else { start=end=uv; dragging=true; GUIUtility.hotControl=id; }
                }
                else GUIUtility.hotControl=id;
            }
            else if (GUIUtility.hotControl!=id) return;
            else if (e.type==EventType.MouseDrag)
            {
                if (dragging) end=uv;
                else pan+=e.delta;
            }
            else if (e.type==EventType.MouseUp || (e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape))
            {
                GUIUtility.hotControl=0;
                if (dragging && e.type==EventType.MouseUp)
                {
                    end=uv;
                    Rect r=DragBox();
                    if (r.width>0 && r.height>0) Apply(r);
                }
                dragging=false;
            }
            else return;
            e.Use();
            Repaint();
        }
    }
}
