using UnityEngine;

namespace PopAndProfit
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class ContainerOpeningAudio : MonoBehaviour
    {
        [SerializeField] private Bottle container;
        [SerializeField] private AudioSource openingAudio;

        private void OnEnable()
        {
            container.OnOpened += PlayOpening;
        }

        private void OnDisable()
        {
            container.OnOpened -= PlayOpening;
        }

        private void PlayOpening()
        {
            if (container.ContainerType == ContainerType.TinCan)
            {
                openingAudio.Play();
            }
        }
    }
}
