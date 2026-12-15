using UnityEngine;

namespace PopAndProfit
{
    public sealed class InteractableVisuals : MonoBehaviour
    {
        [SerializeField] private MeshRenderer[] renderers;
        [SerializeField] private Mesh silhouetteMesh;
        public MeshRenderer[] Renderers => renderers;
        public void SetRenderers(MeshRenderer[] parts) { renderers = parts; }
        public Mesh SilhouetteMesh => silhouetteMesh;
    }
}
