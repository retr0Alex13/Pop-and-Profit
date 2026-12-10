using TMPro;
using UnityEngine;

namespace PopAndProfit
{
    public sealed class InteractionHud : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction interaction;
        [SerializeField] private TMP_Text prompt;
        [SerializeField] private GameObject promptContainer;
        private void LateUpdate()
        {
            prompt.text = interaction.Prompt;
            if (promptContainer != null)
            {
                promptContainer.SetActive(!string.IsNullOrEmpty(prompt.text));
            }
        }
    }
}
