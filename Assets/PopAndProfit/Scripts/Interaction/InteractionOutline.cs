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
        private MonoBehaviour outlinedTarget;
        private Mesh outlineMesh;

        private void LateUpdate()
        {
            MonoBehaviour target = interaction.enabled ? interaction.CurrentTarget : null;
            if (target != outlinedTarget || (target == null && outlineMesh != null))
            {
                Clear();
                outlinedTarget = target;
                if (target != null)
                {
                    CreateMesh(target);
                }
            }
            if (outlinedTarget == null || outlineMesh == null)
            {
                return;
            }
            Matrix4x4 matrix = outlinedTarget.transform.localToWorldMatrix;
            Graphics.DrawMesh(outlineMesh, matrix, maskMaterial, gameObject.layer, null, 0, null, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
            Graphics.DrawMesh(outlineMesh, matrix, outlineMaterial, gameObject.layer, null, 0, null, ShadowCastingMode.Off, false, null, LightProbeUsage.Off);
        }

        private void CreateMesh(MonoBehaviour target)
        {
            InteractableVisuals visuals = target.GetComponent<InteractableVisuals>();
            MeshRenderer[] renderers = visuals != null ? visuals.Renderers : target.GetComponentsInChildren<MeshRenderer>();
            var meshes = new List<CombineInstance>();
            if (visuals != null && visuals.SilhouetteMesh != null)
            {
                meshes.Add(new CombineInstance
                {
                    mesh = visuals.SilhouetteMesh,
                    transform = Matrix4x4.identity
                });
            }
            if (renderers == null)
            {
                return;
            }
            foreach (MeshRenderer renderer in renderers)
            {
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.GetComponent<TMP_Text>() != null)
                {
                    continue;
                }
                if (target is Bottle && !renderer.transform.IsChildOf(target.transform))
                {
                    continue;
                }
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                {
                    continue;
                }
                for (int submesh = 0; submesh < filter.sharedMesh.subMeshCount; submesh++)
                {
                    meshes.Add(new CombineInstance
                    {
                        mesh = filter.sharedMesh,
                        subMeshIndex = submesh,
                        transform = target.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix
                    });
                }
            }
            if (meshes.Count == 0)
            {
                return;
            }
            outlineMesh = new Mesh { name = "Interaction silhouette", indexFormat = IndexFormat.UInt32 };
            outlineMesh.CombineMeshes(meshes.ToArray(), true, true);
            SmoothNormals();
        }

        private void SmoothNormals()
        {
            Vector3[] vertices = outlineMesh.vertices;
            Vector3[] normals = outlineMesh.normals;
            var sums = new Dictionary<Vector3, Vector3>();
            for (int i = 0; i < vertices.Length; i++)
            {
                sums.TryGetValue(vertices[i], out Vector3 sum);
                sums[vertices[i]] = sum + normals[i];
            }
            for (int i = 0; i < vertices.Length; i++)
            {
                normals[i] = sums[vertices[i]].normalized;
            }
            outlineMesh.normals = normals;
        }

        private void Clear()
        {
            if (outlineMesh != null)
            {
                Destroy(outlineMesh);
            }
            outlineMesh = null;
            outlinedTarget = null;
        }

        private void OnDisable()
        {
            Clear();
        }
    }
}
