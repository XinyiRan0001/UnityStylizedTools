using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace VRL.Stylized
{
    [System.Serializable]
    internal sealed class BangsShadowEditor
    {
        [System.NonSerialized] Material hair;
        [System.NonSerialized] FaceFrame activeFrame;
        [SerializeField] bool expanded;
        internal void Open(bool show) => expanded=show;
        const int Size = 512;

        internal static List<Renderer> CharacterMeshes(FaceFrame frame)
        {
            var animator = frame.GetComponentInParent<Animator>();
            var prefab = PrefabUtility.GetNearestPrefabInstanceRoot(frame.gameObject);
            Transform root = animator ? animator.transform : prefab ? prefab.transform : frame.transform;
            // Mesh and bone hierarchies are often siblings in imported characters.
            while (root.parent && frame.head && !frame.head.IsChildOf(root)) root = root.parent;

            return new List<Renderer>(root.GetComponentsInChildren<Renderer>(true)).FindAll(r => r is MeshRenderer || r is SkinnedMeshRenderer);
        }

        static bool IsHair(Material m) => m && m.HasProperty("_HairEnabled") && m.GetFloat("_HairEnabled") > 0.5f;

        internal void Draw(Material face, FaceFrame frame, List<Renderer> renderers)
        {
            expanded = EditorGUILayout.Foldout(expanded, "Bangs Shadow", true);
            if (!expanded) return;
            if (!frame)
            {
                EditorGUILayout.HelpBox("Select the character root and its face material. Calibrate from eye anchors or sockets above to attach a head frame.",MessageType.Info);
                return;
            }
            if (renderers.Count == 1 && renderers[0].gameObject == frame.gameObject) renderers = CharacterMeshes(frame);
            bool live = GUILayout.Toolbar(frame.dynamicHair ? 1 : 0,new[]{"Baked","Dynamic"})==1;
            if (live!=frame.dynamicHair)
            {
                Undo.RecordObject(frame,"Change hair shadow mode");
                frame.dynamicHair=live;
                PrefabUtility.RecordPrefabInstancePropertyModifications(frame);
                EditorUtility.SetDirty(frame);
                frame.Refresh();
                SceneView.RepaintAll();
            }
            if (live) EditorGUILayout.HelpBox("Choose the fringe material and click Bind Dynamic Hair. Animate the hair or rotate the main directional light to preview. The baked mask stays intact.",MessageType.Info);
            else EditorGUILayout.HelpBox("Choose the hair mesh material, not the eyelash slot on the head. Bake in a neutral pose. Changing the source does not update an existing mask until you bake again.",MessageType.Info);
            var choices = new List<Material>();
            foreach (var renderer in renderers)
                if (renderer is SkinnedMeshRenderer || renderer is MeshRenderer)
                    foreach (var m in renderer.sharedMaterials)
                        if (m && m != face && !choices.Contains(m)) choices.Add(m);
            if (activeFrame != frame || (hair && !choices.Contains(hair)))
            {
                activeFrame = frame;
                hair = choices.Contains(frame.hairSource) && frame.hairSource ? frame.hairSource : choices.Find(IsHair);
            }
            var names = new List<string>();
            foreach (var m in choices)
            {
                var mesh = renderers.Find(r => System.Array.IndexOf(r.sharedMaterials,m) >= 0);
                names.Add(($"{names.Count+1}. {m.name} - {mesh.name}" + (IsHair(m) ? " (Hair Shading)" : "")).Replace('/', '-'));
            }
            if (choices.Count == 0) EditorGUILayout.HelpBox("Choose the full character root as Target model to include separate hair meshes.", MessageType.Info);
            names.Insert(0,"Select hair material...");
            int index = EditorGUILayout.Popup("Bangs material", choices.IndexOf(hair)+1,names.ToArray());
            hair = index > 0 ? choices[index-1] : null;
            if (hair)
            {
                var sources = renderers.FindAll(r => System.Array.IndexOf(r.sharedMaterials,hair) >= 0);
                bool headOnly = sources.TrueForAll(r => r.gameObject == frame.gameObject);
                EditorGUILayout.HelpBox("Source meshes: " + string.Join(", ",sources.ConvertAll(r => r.name)) +
                    (headOnly ? "\nOnly the face mesh is selected. This may select eyelashes instead of bangs." : ""),
                    headOnly ? MessageType.Warning : MessageType.None);
            }
            var old = face.GetTexture("_FringeMap") as Texture2D;
            var map = old;
            if (live)
            {
                var shader = Shader.Find("Hidden/VRL/Hair Silhouette");
                if (!shader) EditorGUILayout.HelpBox("Hair Silhouette shader missing.",MessageType.Error);
                EditorGUILayout.LabelField("Bound source",frame.hairSource ? frame.hairSource.name : "None");
                using (new EditorGUI.DisabledScope(!hair || !shader))
                {
                    if (GUILayout.Button("Bind Dynamic Hair"))
                    {
                        Undo.RecordObjects(new UnityEngine.Object[]{frame,face},"Bind Dynamic Hair");
                        frame.hairSource=hair;
                        frame.hairRenderers=renderers.FindAll(r => System.Array.IndexOf(r.sharedMaterials,hair)>=0).ToArray();
                        frame.hairShader=shader;
                        face.SetFloat("_FringeEnabled",1);
                        PrefabUtility.RecordPrefabInstancePropertyModifications(frame);
                        EditorUtility.SetDirty(frame);
                        EditorUtility.SetDirty(face);
                        frame.Refresh();
                        SceneView.RepaintAll();
                    }
                }
            }
            else using (new EditorGUI.DisabledScope(!hair))
            {
                if (GUILayout.Button("Bake and Assign Bangs Mask"))
                {
                    string path = EditorUtility.SaveFilePanelInProject("Save Bangs Mask","BangsMask","asset","Save a new head-space mask.");
                    if (!string.IsNullOrEmpty(path))
                    {
                        var baked = Bake(frame,hair,renderers);
                        if (baked)
                        {
                            AssetDatabase.CreateAsset(baked,AssetDatabase.GenerateUniqueAssetPath(path));
                            map = baked;
                        }
                        else EditorUtility.DisplayDialog("Bangs Shadow","No hair was found in front of the forehead. Check the hair material and head frame.","OK");
                    }
                }
            }
            EditorGUI.BeginChangeCheck();
            if (!live) map = (Texture2D)EditorGUILayout.ObjectField("Bangs mask",map,typeof(Texture2D),false);
            bool enabled = EditorGUILayout.Toggle("Enable Bangs Shadow",map != old ? map != null : face.GetFloat("_FringeEnabled") > 0.5f);
            int mode = EditorGUILayout.Popup("Shadow Blending",Mathf.RoundToInt(face.GetFloat("_FringeBlend")),
                new[]{"Multiply","Min","Unified Shadow","Artistic Blend"});
            float protection = face.GetFloat("_FringeProtection");
            if (mode==3) protection = EditorGUILayout.Slider("Overlap Protection",protection,0,1);
            string hint = mode==0 ? "Multiply stacks the fringe tint over the finished face."
                : mode==1 ? "Min keeps the darker tint factor per channel, reducing double shadows."
                : mode==2 ? "Unified Shadow combines the masks before face coloring. The face palette or ramp sets the shadow color. Tint applies outside the face."
                : "Overlap Protection blends from Multiply (0) to Min (1). Try 0.75 for a softer overlap.";
            bool missing = mode!=0 && (face.GetFloat("_FaceEnabled")<.5f || face.GetFloat("_FaceStrength")<=0);
            EditorGUILayout.HelpBox(missing ? "Enable Face SDF and raise Face Strength to blend shadows." : hint,
                missing ? MessageType.Warning : MessageType.None);
            var tint = EditorGUILayout.ColorField(mode==2 ? "Fallback Tint" : "Shadow Tint",face.GetColor("_FringeTint"));
            float strength = EditorGUILayout.Slider("Shadow Strength",face.GetFloat("_FringeStrength"),0,1);
            float travel = EditorGUILayout.Slider("Light Travel",face.GetFloat("_FringeDistance"),0,0.25f);
            float drop = EditorGUILayout.Slider("Vertical Drop",face.GetFloat("_FringeDrop"),-0.1f,0.2f);
            float blur = EditorGUILayout.Slider("Edge Softness",face.GetFloat("_FringeSoftness"),0,4);
            EditorGUILayout.HelpBox("Increase Vertical Drop to reveal the shadow below the bangs. Light Travel controls movement. Softness needs mipmaps. Dynamic follows mesh animation. Bind again after changing the source meshes.",MessageType.None);
            if (!EditorGUI.EndChangeCheck() && map == old) return;
            Undo.RecordObject(face,"Edit bangs shadow");
            face.SetTexture("_FringeMap",map);
            face.SetFloat("_FringeEnabled",enabled && (live || map) ? 1 : 0);
            face.SetFloat("_FringeBlend",mode);
            face.SetFloat("_FringeProtection",protection);
            face.SetColor("_FringeTint",tint);
            face.SetFloat("_FringeStrength",strength);
            face.SetFloat("_FringeDistance",travel);
            face.SetFloat("_FringeDrop",drop);
            face.SetFloat("_FringeSoftness",blur);
            EditorUtility.SetDirty(face);
            SceneView.RepaintAll();
        }

        static Texture2D Bake(FaceFrame frame, Material source, List<Renderer> renderers)
        {
            Transform head = frame.head;
            Vector3 f = head.TransformDirection(frame.forward).normalized;
            Vector3 r = Vector3.ProjectOnPlane(head.TransformDirection(frame.right),f).normalized;
            Vector3 up = Vector3.Cross(f,r);
            Vector3 origin = head.TransformPoint(frame.center);
            float width = frame.width * head.TransformVector(head.InverseTransformDirection(r)).magnitude;
            float height = frame.height * head.TransformVector(head.InverseTransformDirection(up)).magnitude;
            if (width <= 0 || height <= 0) return null;
            var pixels = new byte[Size*Size];
            var baked = new Mesh();
            try
            {
                foreach (var renderer in renderers)
                {
                    var slots = renderer.sharedMaterials;
                    if (System.Array.IndexOf(slots,source) < 0) continue;
                    Mesh mesh;
                    if (renderer is SkinnedMeshRenderer skin && skin.sharedMesh)
                    {
                        skin.BakeMesh(baked,false);
                        mesh = baked;
                    }
                    else
                    {
                        mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                        if (!mesh) continue;
                        if (!mesh.isReadable)
                        {
                            EditorUtility.DisplayDialog("Bangs Shadow","Enable Read/Write on the hair mesh importer before baking " + renderer.name,"OK");
                            return null;
                        }
                    }
                    var points = mesh.vertices;
                    for (int i=0; i<points.Length; i++)
                    {
                        Vector3 d = renderer.transform.TransformPoint(points[i]) - origin;
                        points[i] = new Vector3((Vector3.Dot(d,r)/width+0.5f)*Size,
                            (Vector3.Dot(d,up)/height+0.5f)*Size,Vector3.Dot(d,f)/width);
                    }
                    for (int slot=0; slot<slots.Length && slot<mesh.subMeshCount; slot++)
                    {
                        if (slots[slot] != source || mesh.GetTopology(slot) != MeshTopology.Triangles) continue;
                        var indices = mesh.GetTriangles(slot);
                        for (int i=0; i<indices.Length; i+=3)
                            Raster(pixels,points[indices[i]],points[indices[i+1]],points[indices[i+2]]);
                    }
                }
            }
            finally { Object.DestroyImmediate(baked); }
            if (System.Array.IndexOf(pixels,(byte)255) < 0) return null;
            var texture = new Texture2D(Size,Size,TextureFormat.R8,true,true)
                { name = "Bangs Mask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            texture.SetPixelData(pixels,0);
            texture.Apply(true);
            return texture;
        }

        internal static void Raster(byte[] pixels, Vector3 a, Vector3 b, Vector3 c)
        {
            if (Mathf.Max(a.z,Mathf.Max(b.z,c.z)) < 0) return;
            Vector3 ab = b-a, ac = c-a;
            float det = ab.x*ac.y - ab.y*ac.x;
            if (Mathf.Abs(det)<0.00001f) return;
            Vector3 lo = Vector3.Min(a,Vector3.Min(b,c));
            Vector3 hi = Vector3.Max(a,Vector3.Max(b,c));
            int x0 = Mathf.Max(0,Mathf.FloorToInt(lo.x)), x1 = Mathf.Min(Size,Mathf.CeilToInt(hi.x));
            int y0 = Mathf.Max(0,Mathf.FloorToInt(lo.y)), y1 = Mathf.Min(Size,Mathf.CeilToInt(hi.y));
            for (int y=y0; y<y1; y++)
            for (int x=x0; x<x1; x++)
            {
                float dx=x+0.5f-a.x, dy=y+0.5f-a.y;
                float u=(dx*ac.y-dy*ac.x)/det, v=(ab.x*dy-ab.y*dx)/det;
                if (u>=0 && v>=0 && u+v<=1 && a.z+ab.z*u+ac.z*v>=0)
                    pixels[y*Size+x]=255;
            }
        }
    }
}
