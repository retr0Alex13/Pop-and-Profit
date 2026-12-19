using UnityEngine;

namespace PopAndProfit
{
    // Sample after machine Updates so a handoff silences the upstream motor this frame.
    [DisallowMultipleComponent]
    public sealed class MachineAudio : MonoBehaviour
    {
        private IMachineStatus machine;
        private AudioSource motor;
        private float level;
        private float gain = 1f;

        private void Awake()
        {
            machine = GetComponent<IMachineStatus>();
            string clipName = machine switch
            {
                ConveyorSegment => "Conveyor",
                BottleHopper or AutoSupplier => "Hopper",
                ContainerOpeningMachine => "Opener",
                CodeScanner => "Scanner",
                BottleRecycler => "Recycler",
                _ => null
            };
            if (clipName == null) { enabled = false; return; }
            var point = new GameObject("Motor");
            point.transform.SetParent(transform, false);
            point.transform.localPosition = Vector3.up * 1.02f;
            motor = point.AddComponent<AudioSource>();
            motor.playOnAwake = false;
            motor.loop = machine is not CodeScanner;
            motor.spatialBlend = 1f;
            motor.dopplerLevel = 0f;
            motor.rolloffMode = AudioRolloffMode.Linear;
            motor.minDistance = .8f;
            motor.maxDistance = machine is ConveyorSegment ? 5f : 8f;
            motor.priority = 175;
            level = machine switch
            {
                ConveyorSegment => .135f,
                BottleHopper => .185f,
                ContainerOpeningMachine => .078f,
                CodeScanner => .32f,
                BottleRecycler => .14f,
                _ => .1f
            };
            motor.clip = Resources.Load<AudioClip>("Audio/Machinery/" + clipName);
        }

        private void LateUpdate()
        {
            var state = machine.Status;
            if (machine is ConveyorSegment belt && belt.DistanceMoved <= 0f)
            {
                if (motor.isPlaying) motor.Stop();
                return;
            }
            CodeScanner scanner = machine as CodeScanner;
            if (scanner && (scanner.ScanProgress <= 0f || scanner.ScanProgress >= 1f))
            {
                if (motor.isPlaying) motor.Stop();
                return;
            }
            // Full hoppers and recyclers still process their first item.
            if (!((Behaviour)machine).isActiveAndEnabled || (state != MachineStatus.Working && state != MachineStatus.StorageFull))
            {
                if (motor.isPlaying) motor.Stop();
                return;
            }
            if (!motor.isPlaying && motor.clip)
            {
                motor.volume = 0;
                if (scanner)
                {
                    motor.pitch = Mathf.Min(3f, motor.clip.length / scanner.Duration);
                    motor.time = scanner.ScanProgress * motor.clip.length;
                }
                else motor.timeSamples = (GetEntityId().GetHashCode() & int.MaxValue) % motor.clip.samples;
                motor.Play();
            }
            float target = ContainerOpeningAudio.MotorGain(motor.transform.position);
            gain = Mathf.MoveTowards(gain, target, Time.deltaTime * (target < gain ? 14f : 2.5f));
            motor.volume = Mathf.MoveTowards(motor.volume, level * gain, level * Time.deltaTime * 20f);
        }

        private void OnDisable() { if (motor) motor.Stop(); }
    }
}
