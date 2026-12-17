using UnityEngine;

namespace VRL.Stylized
{
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class StylizedDepthOfField : MonoBehaviour
    {
        public Transform focusTarget;
        public Vector3 localOffset;
        [Min(0.001f)] public float focusDistance = 2;
        [Min(0)] public float focusRange = 0.35f;
        [Min(0.001f)] public float nearTransition = 0.6f, farTransition = 1.5f;
        [Range(0,1)] public float foreground = 0.45f;
        [Range(0,16)] public float radius = 7;
        public bool previewFocus;

        public float TargetDepth => focusTarget ?
            Vector3.Dot(transform.forward,focusTarget.TransformPoint(localOffset)-transform.position) : focusDistance;
        public float Distance => TargetDepth > 0 ? TargetDepth : Mathf.Max(0.001f,focusDistance);
    }
}
