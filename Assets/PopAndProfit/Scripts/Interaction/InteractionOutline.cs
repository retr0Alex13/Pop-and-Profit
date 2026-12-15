using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace PopAndProfit
{
    public sealed class InteractionOutline : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction interaction;
        [SerializeField] private Material maskMaterial;
        [SerializeField] private Material outlineMaterial;
        private readonly List<MeshFilter> parts = new List<MeshFilter>();
        private readonly MaterialPropertyBlock[] offsets = new MaterialPropertyBlock[12];
        private MonoBehaviour outlinedTarget;
        private readonly List<MeshFilter> hopperParts = new List<MeshFilter>();

        private void Awake()
        {
            for (int i = 0; i < offsets.Length; i++)
            {
                float angle = i * 2f * Mathf.PI / offsets.Length;
                offsets[i] = new MaterialPropertyBlock();
                offsets[i].SetVector("_OutlineOffset", new Vector4(Mathf.Cos(angle), Mathf.Sin(angle), 0f, 0f));
            }
        }

        private void LateUpdate()
        {
            MonoBehaviour target = interaction.enabled ? interaction.CurrentTarget : null;
            if (target == null) { outlinedTarget = null; return; }
            if (target != outlinedTarget)
            {
                outlinedTarget = target;
                parts.Clear();
                var visuals = target.GetComponent<InteractableVisuals>();
                var renderers = visuals != null ? visuals.Renderers : target.GetComponentsInChildren<MeshRenderer>();
                if (renderers == null) { return; }
                foreach (var renderer in renderers)
                {
                    if (!renderer || !renderer.enabled || renderer.GetComponent<TMP_Text>() != null) { continue; }
                    if (renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh) { parts.Add(filter); }
                }
            }
            if (target.TryGetComponent(out BottleHopper hopper) && hopper.Count > 0)
            {
                hopper.GetComponentsInChildren(false, hopperParts);
                foreach (var part in hopperParts)
                {
                    if (!part.sharedMesh || !part.GetComponentInParent<Bottle>() || part.GetComponent<TMP_Text>()) { continue; }
                    for (int i = 0; i < part.sharedMesh.subMeshCount; i++)
                    {
                        Graphics.DrawMesh(part.sharedMesh, part.transform.localToWorldMatrix, maskMaterial, gameObject.layer, null, i, null, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
                    }
                }
            }
            // The mask queue runs before every shifted copy, covering all internal part boundaries.
            foreach (var filter in parts)
            {
                if (!filter || !filter.gameObject.activeInHierarchy) { continue; }
                if (target is Bottle && !filter.transform.IsChildOf(target.transform)) { continue; }
                Mesh mesh = filter.sharedMesh;
                Matrix4x4 matrix = filter.transform.localToWorldMatrix;
                for (int index = 0; index < mesh.subMeshCount; index++)
                {
                    Graphics.DrawMesh(mesh, matrix, maskMaterial, gameObject.layer, null, index, null, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
                    foreach (var offset in offsets)
                    {
                        Graphics.DrawMesh(mesh, matrix, outlineMaterial, gameObject.layer, null, index, offset, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
                    }
                }
            }
        }
    }
}
