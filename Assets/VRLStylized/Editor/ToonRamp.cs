using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace VRL.Stylized
{
    public sealed class ToonRamp : ScriptableObject
    {
        // Existing assets keep their original Gradient and texture until explicitly copied.
        [SerializeField, HideInInspector] Gradient gradient = new Gradient();
        [SerializeField, HideInInspector] Texture2D texture;
        [SerializeField, HideInInspector] List<Stop> stops = new List<Stop>();
        [System.NonSerialized] int selected;
        [System.NonSerialized] int dragGroup;

        internal enum Edge { Linear, Smooth, Hard }
        [System.Serializable]
        internal struct Stop
        {
            public float position, width;
            public Color color;
            public Edge edge;
            public Stop(float x, Color c, Edge e = Edge.Linear, float w = 1)
            {
                position=x; color=c; edge=e; width=w;
            }
        }

        internal static Color Sample(List<Stop> keys, float u)
        {
            Stop left = keys[0];
            if (u<=left.position) return left.color;
            for (int i=1;i<keys.Count;i++)
            {
                Stop right = keys[i];
                if (u<right.position)
                {
                    if (right.edge==Edge.Hard || right.width<=0) return left.color;
                    float t = Mathf.Clamp01(1-(right.position-u)/((right.position-left.position)*right.width));
                    if (right.edge==Edge.Smooth) t=t*t*(3-2*t);
                    return Color.Lerp(left.color,right.color,t);
                }
                left=right;
            }
            return left.color;
        }

        void Bake()
        {
            var pixels = new Color32[texture.width];
            bool custom = stops.Count>=2;
            for (int i=0;i<pixels.Length;i++)
            {
                float u = i/(pixels.Length-1f);
                pixels[i] = custom ? Sample(stops,u) : gradient.Evaluate(u);
            }
            texture.SetPixels32(pixels);
            bool hard = custom ? stops.Exists(s => s.edge==Edge.Hard || s.width<=0) : gradient.mode==GradientMode.Fixed;
            texture.filterMode = hard ? FilterMode.Point : FilterMode.Bilinear;
            texture.Apply(false);
            EditorUtility.SetDirty(texture);
            EditorUtility.SetDirty(this);
            SceneView.RepaintAll();
            EditorApplication.QueuePlayerLoopUpdate();
        }

        internal static ToonRamp CreateRamp(string path, ToonRamp source=null)
        {
            var ramp = CreateInstance<ToonRamp>();
            if (!source)
            {
                ramp.stops.Add(new Stop(0,new Color(.36f,.31f,.56f)));
                ramp.stops.Add(new Stop(.48f,new Color(.58f,.45f,.63f)));
                ramp.stops.Add(new Stop(.56f,new Color(1,.88f,.72f),Edge.Smooth));
                ramp.stops.Add(new Stop(1,Color.white));
            }
            else if (source.stops.Count>=2) ramp.stops.AddRange(source.stops);
            else
            {
                // Approximate legacy keys without touching the original asset.
                var keys=source.gradient.colorKeys;
                bool fixedMode=source.gradient.mode==GradientMode.Fixed;
                ramp.stops.Add(new Stop(0,source.gradient.Evaluate(0)));
                for (int i=0;i<keys.Length;i++)
                {
                    float x=keys[i].time;
                    if (fixedMode && i+1<keys.Length) x+=1f/512;
                    if (x<=ramp.stops[ramp.stops.Count-1].position || x>=1) continue;
                    ramp.stops.Add(new Stop(x,source.gradient.Evaluate(x),fixedMode ? Edge.Hard : Edge.Linear));
                }
                ramp.stops.Add(new Stop(1,source.gradient.Evaluate(1),fixedMode ? Edge.Hard : Edge.Linear));
            }
            ramp.texture = new Texture2D(512,1,TextureFormat.RGBA32,false,false)
            {
                name=System.IO.Path.GetFileNameWithoutExtension(path)+" LUT",
                wrapMode=TextureWrapMode.Clamp
            };
            AssetDatabase.CreateAsset(ramp,path);
            AssetDatabase.AddObjectToAsset(ramp.texture,ramp);
            ramp.Bake();
            AssetDatabase.SaveAssetIfDirty(ramp);
            return ramp;
        }

        static ToonRamp Owner(Texture2D map)
        {
            if (!map) return null;
            var owner = AssetDatabase.LoadAssetAtPath<ToonRamp>(AssetDatabase.GetAssetPath(map));
            return owner && owner.texture==map ? owner : null;
        }

        internal static void Draw(Material material)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Custom Toon Ramp Editor",EditorStyles.boldLabel);
            var current=material.GetTexture("_RampMap") as Texture2D;
            var map=(Texture2D)EditorGUILayout.ObjectField("Ramp texture",current,typeof(Texture2D),false);
            var owner=Owner(map);
            var preset=(ToonRamp)EditorGUILayout.ObjectField("Ramp preset",owner,typeof(ToonRamp),false);
            if (preset!=owner) map=preset ? preset.texture : null;
            owner=Owner(map);
            EditorGUILayout.BeginHorizontal();
            bool create=GUILayout.Button("New Ramp");
            bool copy=owner && GUILayout.Button(owner.stops.Count>=2 ? "Make Unique" : "Copy to Nodes");
            EditorGUILayout.EndHorizontal();
            if (create || copy)
            {
                string path=EditorUtility.SaveFilePanelInProject("Save editable ramp","ToonRamp","asset","Choose a new ramp asset.");
                if (!string.IsNullOrEmpty(path))
                {
                    owner=CreateRamp(AssetDatabase.GenerateUniqueAssetPath(path),copy ? owner : null);
                    map=owner.texture;
                }
            }
            float old=material.GetFloat("_RampStrength");
            float strength=map==current ? old : (map ? 1 : 0);
            if (map) strength=EditorGUILayout.Slider("Ramp strength",strength,0,1);
            if (map!=current || strength!=old)
            {
                Undo.RecordObject(material,"Assign Toon ramp");
                material.SetTexture("_RampMap",map);
                material.SetFloat("_RampStrength",strength);
                EditorUtility.SetDirty(material);
                SceneView.RepaintAll();
            }
            if (!map) return;
            if (!owner)
            {
                EditorGUILayout.HelpBox("External texture. Use Clamp and select New Ramp to start editing nodes.",MessageType.Info);
                return;
            }
            owner.DrawEditor(material);
        }

        void BeginEdit()
        {
            Undo.RegisterCompleteObjectUndo(new Object[]{this,texture},"Edit Toon ramp");
        }

        const float Step=1f/511;
        void Insert(float x)
        {
            int next=stops.FindIndex(s=>s.position>=x);
            if (next<=0 || x-stops[next-1].position<Step || stops[next].position-x<Step) return;
            BeginEdit();
            stops.Insert(next,new Stop(x,Sample(stops,x),stops[next].edge));
            selected=next;
            Bake();
        }

        void DrawBar()
        {
            Rect bar=GUILayoutUtility.GetRect(40,10000,58,58);
            bar.xMin+=7; bar.xMax-=7; bar.height=36;
            GUI.DrawTexture(bar,texture,ScaleMode.StretchToFill,false);
            Event e=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive);
            int hit=-1;
            float closest=float.MaxValue;
            for (int i=0;i<stops.Count;i++)
            {
                float x=bar.x+stops[i].position*bar.width;
                Rect handle=new Rect(x-6,bar.yMax,12,16);
                if (handle.Contains(e.mousePosition) && Mathf.Abs(e.mousePosition.x-x)<closest)
                {
                    hit=i;
                    closest=Mathf.Abs(e.mousePosition.x-x);
                }
                EditorGUIUtility.AddCursorRect(handle,MouseCursor.SlideArrow);
                EditorGUI.DrawRect(handle,i==selected ? Color.white : Color.black);
                EditorGUI.DrawRect(new Rect(handle.x+2,handle.y+2,8,12),stops[i].color);
            }
            float u=Mathf.InverseLerp(bar.x,bar.xMax,e.mousePosition.x);
            if (e.type==EventType.MouseDown && e.button==0 && (hit>=0 || bar.Contains(e.mousePosition)))
            {
                if (hit<0 && e.clickCount==2) Insert(u);
                else
                {
                    if (hit<0)
                        for (int i=0;i<stops.Count;i++)
                            if (Mathf.Abs(stops[i].position-u)<closest) { closest=Mathf.Abs(stops[i].position-u); hit=i; }
                    selected=hit;
                    GUIUtility.keyboardControl=0;
                    if (selected>0 && selected<stops.Count-1)
                    {
                        GUIUtility.hotControl=id;
                        dragGroup=Undo.GetCurrentGroup();
                    }
                }
                e.Use();
            }
            else if (GUIUtility.hotControl==id && e.type==EventType.MouseDrag)
            {
                if (selected>0 && selected<stops.Count-1)
                {
                    var stop=stops[selected];
                    stop.position=Mathf.Clamp(u,stops[selected-1].position+Step,stops[selected+1].position-Step);
                    BeginEdit();
                    stops[selected]=stop;
                    Bake();
                }
                e.Use();
            }
            else if (GUIUtility.hotControl==id && e.type==EventType.MouseUp)
            {
                GUIUtility.hotControl=0;
                Undo.CollapseUndoOperations(dragGroup);
                e.Use();
            }
        }

        internal void DrawEditor(Material material)
        {
            if (!texture) return;
            if (stops.Count<2)
            {
                EditorGUILayout.HelpBox("Legacy gradient. Copy to Nodes creates an editable approximation on a separate asset.",MessageType.Info);
                using (var data=new SerializedObject(this))
                {
                    EditorGUILayout.PropertyField(data.FindProperty("gradient"));
                    if (data.ApplyModifiedProperties())
                    {
                        Undo.RegisterCompleteObjectUndo(texture,"Bake Toon ramp");
                        Bake();
                    }
                }
                return;
            }
            EditorGUILayout.HelpBox("Shadow to light, left to right. Double-click the strip to add a stop. Drag a handle to move it. Edits affect all users of this preset.",MessageType.Info);
            selected=Mathf.Clamp(selected,0,stops.Count-1);
            DrawBar();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Previous")) selected=(selected+stops.Count-1)%stops.Count;
            GUILayout.Label($"Stop {selected+1} of {stops.Count}",EditorStyles.centeredGreyMiniLabel);
            if (GUILayout.Button("Next")) selected=(selected+1)%stops.Count;
            EditorGUILayout.EndHorizontal();
            bool movable=selected>0 && selected<stops.Count-1;
            var stop=stops[selected];
            EditorGUI.BeginChangeCheck();
            stop.color=EditorGUILayout.ColorField(new GUIContent("Color"),stop.color,true,false,false);
            if (movable) stop.position=EditorGUILayout.Slider("Position",stop.position,stops[selected-1].position+Step,stops[selected+1].position-Step);
            if (selected>0)
            {
                stop.edge=(Edge)EditorGUILayout.EnumPopup("Incoming edge",stop.edge);
                if (stop.edge!=Edge.Hard)
                    stop.width=EditorGUILayout.Slider(new GUIContent("Softness","Fraction of the preceding interval used for blending. Zero makes a hard edge."),stop.width,0,1);
            }
            if (EditorGUI.EndChangeCheck())
            {
                BeginEdit();
                stops[selected]=stop;
                Bake();
            }
            using (new EditorGUI.DisabledScope(!movable))
            {
                if (GUILayout.Button("Remove Stop"))
                {
                    BeginEdit();
                    stops.RemoveAt(selected);
                    selected--;
                    Bake();
                }
                if (material && GUILayout.Button("Set Ramp Boundary to Stop"))
                {
                    Undo.RecordObject(material,"Align ramp boundary");
                    material.SetFloat("_TerminatorRamp",stop.position);
                    EditorUtility.SetDirty(material);
                    SceneView.RepaintAll();
                }
            }
            if (GUILayout.Button("Save Ramp")) AssetDatabase.SaveAssetIfDirty(this);
        }
    }

    [CustomEditor(typeof(ToonRamp))]
    internal sealed class ToonRampInspector : Editor
    {
        public override void OnInspectorGUI() => ((ToonRamp)target).DrawEditor(null);
    }
}
