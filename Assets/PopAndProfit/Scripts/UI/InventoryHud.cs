using TMPro;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class InventoryHud : MonoBehaviour
    {
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text feedback;
        [SerializeField] private TMP_Text openingHint;
        [SerializeField] private PlayerTools tools;
        [SerializeField] private TMP_Text toolHint;

        private void LateUpdate()
        {
            status.text = $"{inventory.Count} / {inventory.Capacity}";
            if (toolHint != null)
            {
                toolHint.text = tools.Hint;
                toolHint.transform.parent.gameObject.SetActive(tools.CanAct);
            }
            feedback.text = tools.OccupiesHands ? "Carried items are stowed while using tools."
                : inventory.OpeningProgress > 0f
                ? $"OPENING  {inventory.OpeningProgress:P0}"
                : inventory.Feedback;
            if (openingHint != null)
            {
                Bottle container = inventory.ActiveBottle;
                openingHint.text = tools.OccupiesHands ? "Q  SCANNER / B  BUILD" :
                    inventory.HeldCap != null ? "G  DROP CAP" : container == null ? "E  INTERACT" : container.IsOpened ? "EMPTY" :
                    container.ContainerType == ContainerType.TinCan ? "LMB  POP" : "HOLD LMB  OPEN";
            }
        }
    }
}
