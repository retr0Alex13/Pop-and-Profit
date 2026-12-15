using UnityEngine;

namespace PopAndProfit
{
    public sealed class ContainerOpeningAudio : MonoBehaviour
    {
        private const string CanManual = "Audio/Opening/Can_Manual";
        private const string CanAutomatic = "Audio/Opening/Can_Automatic";
        private const string BottleManual = "Audio/Opening/Bottle_Manual";
        private const string BottleAutomatic = "Audio/Opening/Bottle_Automatic";

        private static readonly System.Collections.Generic.List<ContainerOpeningAudio> active = new();

        private bool isVoice;
        private void OnEnable() { if (isVoice) active.Add(this); }
        private void OnDisable() => active.Remove(this);

        // Openings briefly make room in the nearby mix. Multiple bottles never stack the reduction.
        public static float MotorGain(Vector3 position)
        {
            float nearest = 6f;
            foreach (var opening in active)
                nearest = Mathf.Min(nearest, Vector3.Distance(position, opening.transform.position));
            return Mathf.Lerp(.74f, 1f, Mathf.InverseLerp(2f, 6f, nearest));
        }

        private static AudioSource Create(Bottle container, string path)
        {
            AudioClip clip = Resources.Load<AudioClip>(path);
            if (!clip) return null;
            var point = new GameObject("Container Opening Audio");
            point.transform.position = container.transform.position;
            var source = point.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.volume = path switch
            {
                BottleAutomatic => .315f,
                BottleManual => .23f,
                CanAutomatic => .19f,
                _ => .20f
            };
            var voice = point.AddComponent<ContainerOpeningAudio>();
            voice.isVoice = true;
            active.Add(voice);
            source.priority = 70;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 1.6f;
            source.maxDistance = 18f;
            source.dopplerLevel = 0f;
            return source;
        }

        public static void PlayCan(Bottle container, bool automatic)
        {
            var source = Create(container, automatic ? CanAutomatic : CanManual);
            if (!source) return;
            source.Play();
            Destroy(source.gameObject, source.clip.length);
        }

        public static AudioSource Twist(Bottle container, bool automatic, float duration, float progress)
        {
            var source = Create(container, automatic ? BottleAutomatic : BottleManual);
            if (!source) return null;
            source.transform.SetParent(container.transform, true);
            source.loop = true;
            SyncTwist(source, duration, progress);
            source.Play();
            return source;
        }

        public static void SyncTwist(AudioSource source, float duration, float progress)
        {
            // Fit whole twist strokes into the current upgrade duration.
            float length = source.clip.length;
            int strokes = Mathf.Max(1, Mathf.RoundToInt(duration / length));
            source.pitch = Mathf.Clamp(length * strokes / duration, .7f, 2f);
            source.time = Mathf.Repeat(progress * strokes, 1f) * length;
        }
    }
}
