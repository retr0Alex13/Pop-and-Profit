using UnityEngine;
namespace PopAndProfit
{
    public sealed class TerminalInteractable : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private TerminalScreen screen;
        public string Prompt => "Термінал";
        public void Interact()
        {
            screen.Open();
        }
    }
}
