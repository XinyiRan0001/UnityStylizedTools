using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VRL.Stylized
{
    public sealed partial class StylizedModelWindow
    {
        enum Tab { Setup, Material, Character, Lighting, Rendering, Performance, Presets }
        static readonly string[] Pages=Enum.GetNames(typeof(Tab));
        readonly Vector2[] scroll=new Vector2[Pages.Length];
        [SerializeField] Tab workspace;
        [SerializeField] int effect;
        string query="";
        bool favorites;
        Vector2 resultsScroll;
        static readonly string[] Effects={"All effects","Hair Transparency","Contact Shadow","Color Grading","Stylized Bloom","Screen Space Rim Light","Inner Outline"};
        static readonly string[] Help={
            "Check the model, convert materials and compare the original.",
            "Edit one shared Toon material. Use Ctrl+Z to undo.",
            "Calibrate the face, set eye regions and bind animated bangs.",
            "Adjust the scene key light and VRL fill and rim lights.",
            "Inspect shader output and configure camera and renderer effects.",
            "Estimate model costs and preview quality changes before applying.",
            "Save and transfer material styles or a complete character look."
        };

        sealed class Shortcut
        {
            public Tab page;
            public string title, keywords;
            public Action open;
            public string Key => "VRL.Favorite."+page+"."+title;
        }
        List<Shortcut> shortcuts;
        void BuildShortcuts()
        {
            shortcuts=new List<Shortcut>();
            void Add(Tab tab,string label,string words,Action open=null) =>
                shortcuts.Add(new Shortcut{page=tab,title=label,keywords=words,open=open});
            Add(Tab.Setup,"Model Compatibility Checker","UV mesh normals missing bones scan",()=>checkerOpen=true);
            Add(Tab.Setup,"Apply Toon","convert model import original",()=>checkerOpen=false);
            Add(Tab.Setup,"Before / After","compare split restore freeze pose shadow comparison light rotation animation preview controller timeline clip",()=>checkerOpen=false);
            Add(Tab.Setup,"Create Toon demo","sphere sample",()=>{checkerOpen=false;extras=true;});
            Add(Tab.Material,"Base Shading","color texture toon cool warm",()=>basic=true);
            Add(Tab.Material,"Shadow Mask","paint",()=>paintPanel=true);
            Add(Tab.Material,"Normal Editing","normals",()=>normalsPanel=true);
            Add(Tab.Material,"Shadows & Boundary","custom toon ramp editor gradient terminator",()=>shadows=true);
            Add(Tab.Material,"Emission","glow",()=>emissionPanel=true);
            Add(Tab.Material,"Stylized Specular","highlights",()=>specPanel=true);
            Add(Tab.Material,"Skin Shading","skin scatter",()=>skinPanel=true);
            Add(Tab.Material,"Cloth Shading","fabric",()=>clothPanel=true);
            Add(Tab.Material,"Hair Transparency","UV region picker eyebrows bangs",()=>revealPanel=true);
            Add(Tab.Material,"Hair Shading","flow highlights ring",()=>hairExpanded=true);
            Add(Tab.Material,"MatCap","reflection",()=>capPanel=true);
            Add(Tab.Material,"Rim Light","fresnel",()=>rimPanel=true);
            Add(Tab.Material,"Outline","width silhouette",()=>outlinePanel=true);
            Add(Tab.Character,"Eye Socket Lighting","UV region picker pupil",()=>{eyes=true;faceSdf.Open(false,false);});
            Add(Tab.Character,"Face shading","SDF calibration head anchors",()=>{eyes=false;faceSdf.Open(true,false);});
            Add(Tab.Character,"Bangs Shadow","dynamic hair shadow bake shadow blending unified artistic blend overlap protection",()=>{eyes=false;faceSdf.Open(true,true);});
            Add(Tab.Character,"Animation-driven outlines","deformation",()=>{eyes=false;faceSdf.Open(false,false);});
            Add(Tab.Lighting,"Lighting Controller","directional sun key fill rim studio");
            Add(Tab.Rendering,"Rendering Debug View","normal UV checker shadow emission final",()=>effect=0);
            Add(Tab.Rendering,"Depth of Field","camera focus blur",()=>focusOpen=true);
            for(int i=1;i<Effects.Length;i++)
            {
                int index=i;
                Add(Tab.Rendering,Effects[i],i==6 ? "smooth normal outline" : "URP",()=>{effect=index;focusOpen=false;});
            }
            Add(Tab.Performance,"Shader Performance Analyzer","memory textures slots",()=>{analyzerOpen=true;optimizationOpen=false;});
            Add(Tab.Performance,"Shader Feature Optimization","mobile standard high quality keywords",()=>{analyzerOpen=false;optimizationOpen=true;});
            Add(Tab.Presets,"Character Preset Manager","role mapping",()=>{managerOpen=true;presets=false;});
            Add(Tab.Presets,"Material Presets","style batch actions",()=>{managerOpen=false;presets=true;});
        }

        void Navigate(Tab tab,Shortcut tool=null)
        {
            workspace=tab;
            query="";
            favorites=false;
            GUI.FocusControl(null);
            message="";
            if (tool!=null)
            {
                scroll[(int)tab]=Vector2.zero;
                if (tab==Tab.Material)
                    basic=paintPanel=normalsPanel=shadows=emissionPanel=specPanel=skinPanel=revealPanel=clothPanel=capPanel=hairExpanded=rimPanel=outlinePanel=false;
                tool.open?.Invoke();
            }
            Repaint();
        }

        void Navigation()
        {
            if (shortcuts==null) BuildShortcuts();
            int columns=position.width>=660 ? 7 : position.width>=380 ? 4 : 3;
            for (int i=0;i<Pages.Length;i++)
            {
                if (i%columns==0) EditorGUILayout.BeginHorizontal();
                bool active=(int)workspace==i;
                if (GUILayout.Toggle(active,new GUIContent(Pages[i],Help[i]),EditorStyles.miniButton,GUILayout.Height(23))!=active)
                    Navigate((Tab)i);
                if (i%columns==columns-1 || i==Pages.Length-1) EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUI.SetNextControlName("VRLSearch");
            EditorGUI.BeginChangeCheck();
            query=EditorGUILayout.TextField(query,EditorStyles.toolbarSearchField);
            if (query.Length==0 && Event.current.type==EventType.Repaint && GUI.GetNameOfFocusedControl()!="VRLSearch") GUI.Label(GUILayoutUtility.GetLastRect(),"     Find a tool…",EditorStyles.centeredGreyMiniLabel);
            if (EditorGUI.EndChangeCheck()) resultsScroll=Vector2.zero;
            favorites=GUILayout.Toggle(favorites,new GUIContent("Favorites","Show pinned tools. Search for a tool and click Pin to add it."),EditorStyles.toolbarButton);
            if (GUILayout.Button(new GUIContent("Reset","Clear search and reset navigation without changing assets or favorites."),EditorStyles.toolbarButton))
            {
                Array.Clear(scroll,0,scroll.Length);
                effect=0;
                Navigate(Tab.Setup);
            }
            EditorGUILayout.EndHorizontal();
            if (Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.Escape && (query.Length>0 || favorites))
            {
                Navigate(workspace);
                Event.current.Use();
            }
        }

        void Results()
        {
            resultsScroll=EditorGUILayout.BeginScrollView(resultsScroll);
            Shortcut chosen=null;
            int count=0;
            foreach (var link in shortcuts)
            {
                bool pinned=EditorPrefs.GetBool(link.Key,false);
                if (favorites && !pinned) continue;
                string source=link.page+" "+link.title+" "+link.keywords;
                if (Array.Exists(query.Split(' '),word=>source.IndexOf(word,StringComparison.OrdinalIgnoreCase)<0)) continue;
                count++;
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button(link.page+"  /  "+link.title,EditorStyles.linkLabel)) chosen=link;
                if (GUILayout.Button(pinned?"Unpin":"Pin",EditorStyles.miniButton,GUILayout.Width(52))) EditorPrefs.SetBool(link.Key,!pinned);
                EditorGUILayout.EndHorizontal();
            }
            if (count==0) EditorGUILayout.HelpBox(favorites ? "Turn off Favorites, search for a tool and click Pin." : "No matching tools. Try hair, UV or ramp.",MessageType.Info);
            if (GUILayout.Button("Back to "+workspace)) chosen=new Shortcut{page=workspace};
            EditorGUILayout.EndScrollView();
            if (chosen!=null) Navigate(chosen.page,chosen.title==null ? null : chosen);
        }

        void DrawSetupStatus()
        {
            var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            bool ready=pipeline && Shader.Find("VRL/Stylized Toon");
            if (!ready)
                EditorGUILayout.HelpBox("Select an active Universal Render Pipeline asset in Graphics or Quality settings and check the Toon shader import.",MessageType.Warning);
            else
                EditorGUILayout.LabelField(Features().Count>0 ? "URP ready  /  VRL effects installed" : "URP ready  /  Optional effects available in Rendering",EditorStyles.miniLabel);
        }
    }
}
