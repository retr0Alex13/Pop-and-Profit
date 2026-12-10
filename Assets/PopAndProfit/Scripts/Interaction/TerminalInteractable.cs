using UnityEngine;
namespace PopAndProfit
{
    public sealed class TerminalInteractable : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private TerminalScreen screen;
        public string Prompt => "Use terminal";
        public void Interact()
        {
            screen.Open();
        }
    }
}
