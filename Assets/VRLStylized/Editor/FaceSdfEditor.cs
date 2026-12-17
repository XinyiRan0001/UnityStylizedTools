using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace VRL.Stylized
{
    [System.Serializable]
    internal sealed class FaceSdfEditor
    {
        [SerializeField] bool expanded;
        [SerializeField] BangsShadowEditor bangs = new BangsShadowEditor();
        [SerializeField] AnimationCurve boundary = new AnimationCurve(
            new Keyframe(0,0.5f), new Keyframe(0.32f,0.51f), new Keyframe(0.43f,0.41f),
            new Keyframe(0.53f,0.49f), new Keyframe(0.72f,0.52f), new Keyframe(1,0.5f));

        // Exact distance to a piecewise linear approximation of the artist's curve.
        internal static Texture2D Generate(AnimationCurve curve)
        {
            const int size = 256, segments = 64;
            var points = new Vector2[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float y = (float)i / segments;
                points[i] = new Vector2(Mathf.Clamp01(curve.Evaluate(y)), y);
            }
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                int row = (int)(v * segments);
                float split = Mathf.Lerp(points[row].x, points[row+1].x, v*segments-row);
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float best = 0.25f;
                    for (int i = 0; i < segments; i++)
                    {
                        float dy = v - points[i].y;
                        float dx = u - points[i].x;
                        float a = points[i+1].x - points[i].x;
                        const float b = 1f / segments;
                        float t = Mathf.Clamp01((dx*a + dy*b) / (a*a + b*b));
                        dx -= t*a;
                        dy -= t*b;
                        best = Mathf.Min(best, dx*dx + dy*dy);
                    }
                    byte value = (byte)Mathf.RoundToInt(255 * (0.5f + (u < split ? -1 : 1) * Mathf.Sqrt(best)));
                    pixels[y*size+x] = new Color32(value,value,value,255);
                }
            }
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false,true)
            {
                name = "Face SDF", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }

        internal void Draw(Material m, List<Renderer> renderers)
        {
            expanded = EditorGUILayout.Foldout(expanded, "Face shading", true);
            if (!expanded) return;
            var skin = renderers.Find(r => r is SkinnedMeshRenderer &&
                System.Array.IndexOf(r.sharedMaterials,m) >= 0) as SkinnedMeshRenderer;
            var frame = skin ? skin.GetComponent<FaceFrame>() : null;
            bool tracked = frame && frame.enabled && frame.head && frame.faceMaterial == m;
            EditorGUI.BeginChangeCheck();
            bool enabled = EditorGUILayout.Toggle("Enable Face SDF", m.GetFloat("_FaceEnabled") > 0.5f);
            bool clean = EditorGUILayout.Toggle(new GUIContent("Clean Face Lighting",
                "Use only the SDF for facial shadows. Excludes real-time cast shadows, highlights, rim light, MatCap and additional lights inside the face mask."),
                m.GetFloat("_FaceClean") > 0.5f);
            var old = m.GetTexture("_FaceSDF");
            var map = (Texture2D)EditorGUILayout.ObjectField("Face SDF texture",old,typeof(Texture2D),false);
            bool match = EditorGUILayout.Toggle("Match material shadows", m.GetFloat("_FaceMatchShadow") > 0.5f);
            Color tint = m.GetColor("_FaceTint");
            float rampPoint = m.GetFloat("_FaceRampPoint");
            if (!match)
                tint = EditorGUILayout.ColorField("Face shadow color",tint);
            else if (m.GetFloat("_Style") < 0.5f && m.GetFloat("_RampStrength") > 0)
                rampPoint = EditorGUILayout.Slider("Shadow ramp position",rampPoint,0,1);
            else
                EditorGUILayout.HelpBox("Uses the material's shadow tint or cool color.",MessageType.Info);
            float strength = EditorGUILayout.Slider("Shadow strength",m.GetFloat("_FaceStrength"),0,1);
            float softness = EditorGUILayout.Slider("Shadow softness",m.GetFloat("_FaceSoftness"),0.001f,0.25f);
            float offset = EditorGUILayout.Slider("Shadow offset",m.GetFloat("_FaceOffset"),-0.5f,0.5f);
            float vertical = EditorGUILayout.Slider(new GUIContent("Vertical Light Influence",
                "Tilt the shadow boundary with the main light. Zero keeps the original side-only response."),
                m.GetFloat("_FaceVertical"),0,1);
            Vector3 forward = m.GetVector("_FaceForward"), right = m.GetVector("_FaceRight");
            if (!tracked)
            {
                forward = EditorGUILayout.Vector3Field("Face forward (local)",forward);
                right = EditorGUILayout.Vector3Field("Face right (local)",right);
            }
            bool changed = EditorGUI.EndChangeCheck();
            EditorGUILayout.LabelField("Face SDF generator", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Curve X runs from chin to forehead. Curve Y sets the shadow boundary from left to right. Generate again after editing.", MessageType.Info);
            boundary = EditorGUILayout.CurveField("Shadow boundary",boundary,Color.cyan,new Rect(0,0,1,1));
            if (GUILayout.Button("Generate and assign Face SDF"))
            {
                string path = EditorUtility.SaveFilePanelInProject("Save Face SDF","FaceSDF","asset","Choose a location for the linear texture.");
                if (path.Length > 0)
                {
                    map = Generate(boundary);
                    AssetDatabase.CreateAsset(map,AssetDatabase.GenerateUniqueAssetPath(path));
                    changed = true;
                }
            }
            if (map != old) enabled = map != null;
            if (changed)
            {
                Undo.RecordObject(m,"Edit face shading");
                m.SetTexture("_FaceSDF",map);
                m.SetFloat("_FaceEnabled",enabled && map ? 1 : 0);
                m.SetFloat("_FaceClean",clean ? 1 : 0);
                m.SetColor("_FaceTint",tint);
                m.SetFloat("_FaceMatchShadow",match ? 1 : 0);
                m.SetFloat("_FaceRampPoint",rampPoint);
                m.SetFloat("_FaceStrength",strength);
                m.SetFloat("_FaceSoftness",softness);
                m.SetFloat("_FaceOffset",offset);
                m.SetFloat("_FaceVertical",vertical);
                m.SetVector("_FaceForward",forward);
                m.SetVector("_FaceRight",right);
                EditorUtility.SetDirty(m);
                SceneView.RepaintAll();
            }
            if (map && map.isDataSRGB) EditorGUILayout.HelpBox("Disable sRGB on the SDF texture.",MessageType.Warning);
            if (tracked)
                EditorGUILayout.ObjectField("Tracked head",frame.head,typeof(Transform),true);
            else if (m.GetVector("_SocketArea").z > 0 && m.GetVector("_SocketAreaB").z > 0)
                EditorGUILayout.HelpBox("Socket atlas detected. Select the character root and calibrate in a neutral pose to activate face shading.",MessageType.Info);
            else
                EditorGUILayout.HelpBox("Using material UVs. Use a dedicated face material with non-overlapping UVs.",MessageType.Info);
            if (skin && GUILayout.Button("Calibrate from eye sockets · " + skin.name))
                Calibrate(skin,m);
            bangs.Draw(m, tracked ? frame : null);
        }

        static bool Inside(Vector2 uv, Vector4 region)
        {
            float x = Mathf.Abs(uv.x-region.x), y = Mathf.Abs(uv.y-region.y);
            return x < region.z && y < region.w && x*region.w + y*region.z < 1.54f*region.z*region.w;
        }

        static void Calibrate(SkinnedMeshRenderer skin, Material m)
        {
            Transform head = System.Array.Find(skin.bones,b => b && string.Equals(b.name,"Head",System.StringComparison.OrdinalIgnoreCase));
            if (!head) head = skin.rootBone ? skin.rootBone : skin.transform;
            var baked = new Mesh();
            try
            {
                skin.BakeMesh(baked,false);
                var points = baked.vertices;
                var uv = baked.uv;
                var a = m.GetVector("_SocketArea");
                var b = m.GetVector("_SocketAreaB");
                var scale = m.GetTextureScale("_BaseMap");
                var shift = m.GetTextureOffset("_BaseMap");
                Vector3 left = Vector3.zero, right = Vector3.zero;
                int countA = 0, countB = 0;
                foreach (int i in new HashSet<int>(baked.GetIndices(System.Array.IndexOf(skin.sharedMaterials,m))))
                {
                    if (i >= uv.Length) continue;
                    Vector2 p = Vector2.Scale(uv[i],scale) + shift;
                    p -= new Vector2(Mathf.Floor(p.x),Mathf.Floor(p.y));
                    if (Inside(p,a)) { left += points[i]; countA++; }
                    if (Inside(p,b)) { right += points[i]; countB++; }
                }
                if (countA < 3 || countB < 3)
                {
                    EditorUtility.DisplayDialog("Face calibration","Configure both socket UV regions on the face material first.","OK");
                    return;
                }
                left = skin.transform.TransformPoint(left/countA);
                right = skin.transform.TransformPoint(right/countB);
                Vector3 r = (right-left).normalized;
                Vector3 f = Vector3.Cross(r,skin.transform.up).normalized;
                float span = Vector3.Distance(left,right);
                if (span < 0.00001f || f.sqrMagnitude < 0.5f)
                {
                    EditorUtility.DisplayDialog("Face calibration","Check the socket centers and use a neutral pose.","OK");
                    return;
                }
                var frame = skin.GetComponent<FaceFrame>();
                if (!frame) frame = Undo.AddComponent<FaceFrame>(skin.gameObject);
                Undo.RecordObject(frame,"Calibrate face frame");
                frame.head = head;
                frame.faceMaterial = m;
                frame.center = head.InverseTransformPoint((left+right)*0.5f);
                frame.forward = head.InverseTransformDirection(f);
                frame.right = head.InverseTransformDirection(r);
                frame.width = head.InverseTransformVector(r*span).magnitude * 2.65f;
                frame.height = head.InverseTransformVector(Vector3.Cross(f,r)*span).magnitude * 3;
                frame.enabled = true;
                frame.Refresh();
                PrefabUtility.RecordPrefabInstancePropertyModifications(frame);
                EditorUtility.SetDirty(frame);
                SceneView.RepaintAll();
            }
            finally { Object.DestroyImmediate(baked); }
        }
    }
}
