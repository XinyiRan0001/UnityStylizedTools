using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VRL.Stylized
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Light))]
    public sealed class StylizedLightingController : MonoBehaviour
    {
        public bool fillEnabled = true, rimEnabled = true;
        public Color fillColor = new Color(0.78f,0.86f,1f);
        public Color rimColor = new Color(1f,0.84f,0.72f);
        [Range(0,2)] public float fillIntensity = 0.24f;
        [Range(0,3)] public float rimIntensity = 0.65f;
        [Range(-180,180)] public float fillYaw = 65, rimYaw = -120;
        [Range(-90,90)] public float fillElevation = 15, rimElevation = 25;
        [Range(0.02f,1)] public float rimWidth = 0.32f;
        [Range(0,1)] public float rimSoftness = 0.45f;
        [HideInInspector] public bool hasOriginal;
        [HideInInspector] public Color originalColor;
        [HideInInspector] public float originalIntensity, originalShadow;
        [HideInInspector] public Quaternion originalRotation;

        static readonly List<StylizedLightingController> rigs = new List<StylizedLightingController>();
        static readonly int Fill = Shader.PropertyToID("_VRLRigFill");
        static readonly int Rim = Shader.PropertyToID("_VRLRigRim");
        static readonly int FillAxis = Shader.PropertyToID("_VRLRigFillAxis");
        static readonly int RimAxis = Shader.PropertyToID("_VRLRigRimAxis");
        Light key;

        public void CaptureKey()
        {
            var light = GetComponent<Light>();
            originalColor = light.color;
            originalIntensity = light.intensity;
            originalShadow = light.shadowStrength;
            originalRotation = transform.localRotation;
            hasOriginal = true;
        }

        public void RestoreKey()
        {
            if (!hasOriginal) return;
            var light = GetComponent<Light>();
            light.color = originalColor;
            light.intensity = originalIntensity;
            light.shadowStrength = originalShadow;
            transform.localRotation = originalRotation;
        }

        void OnEnable()
        {
            key = GetComponent<Light>();
            if (rigs.Count == 0) RenderPipelineManager.beginCameraRendering += BeforeCamera;
            if (!rigs.Contains(this)) rigs.Add(this);
            Refresh();
        }

        void OnDisable()
        {
            rigs.Remove(this);
            if (rigs.Count == 0) RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            Refresh();
        }

        static void BeforeCamera(ScriptableRenderContext context, Camera camera) => Refresh();

        static Vector4 Radiance(Color color, float power)
        {
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
            return new Vector4(color.r*power,color.g*power,color.b*power,power);
        }

        static Vector4 Axis(Quaternion heading,float yaw,float elevation,float shape)
        {
            Vector3 d = heading * Quaternion.Euler(elevation,yaw,0) * Vector3.back;
            return new Vector4(d.x,d.y,d.z,shape);
        }

        static void Refresh()
        {
            StylizedLightingController active = null;
            var sun = RenderSettings.sun;
            foreach (var rig in rigs)
            {
                if (!rig || !rig.key || !rig.key.isActiveAndEnabled || rig.key.type != LightType.Directional) continue;
                if (sun && sun.isActiveAndEnabled && rig.key != sun) continue;
                if (!active || rig.key.intensity > active.key.intensity) active = rig;
            }
            if (!active)
            {
                Shader.SetGlobalVector(Fill,Vector4.zero);
                Shader.SetGlobalVector(Rim,Vector4.zero);
                return;
            }
            var heading = Quaternion.AngleAxis(active.transform.eulerAngles.y,Vector3.up);
            Shader.SetGlobalVector(Fill,Radiance(active.fillColor,active.fillEnabled ? active.fillIntensity : 0));
            Shader.SetGlobalVector(Rim,Radiance(active.rimColor,active.rimEnabled ? active.rimIntensity : 0));
            Shader.SetGlobalVector(FillAxis,Axis(heading,active.fillYaw,active.fillElevation,active.rimSoftness));
            Shader.SetGlobalVector(RimAxis,Axis(heading,active.rimYaw,active.rimElevation,active.rimWidth));
        }
    }
}
