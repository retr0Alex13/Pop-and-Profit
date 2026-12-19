using UnityEngine;
namespace PopAndProfit
{
    public sealed class RecyclingBin : MonoBehaviour, IPlayerInteractable
    {
        [SerializeField] private GameEconomy economy;
        public string Prompt => $"Здати тару (+{Money.Format(economy.RecycleValue)})";
        public void Interact()
        {
            economy.RecycleActiveBottle();
        }
    }
}
