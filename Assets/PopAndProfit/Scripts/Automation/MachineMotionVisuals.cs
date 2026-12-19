using UnityEngine;

namespace PopAndProfit
{
    public sealed class MachineMotionVisuals : MonoBehaviour
    {
        [SerializeField] private Transform[] beltTreads = new Transform[0];
        [SerializeField] private Transform[] rollers = new Transform[0];
        [SerializeField] private Transform[] spindle = new Transform[0];
        [SerializeField] private Transform scanLight;
        [SerializeField] private Transform crusherPanel;
        [SerializeField] private Transform hopperGate;
        private Vector3[] treadPositions;
        private Quaternion[] treadRotations;
        private Vector3[] spindlePositions;
        private Quaternion[] spindleRotations;
        private Vector3 lightPosition;
        private Vector3 panelPosition;
        private Vector3 gatePosition;
        private IMachineStatus machine;
        private ConveyorSegment conveyor;
        private float phase;
        private float travel;
        private void Awake()
        {
            machine=GetComponent<IMachineStatus>(); conveyor=GetComponent<ConveyorSegment>();
            if (machine != null && !TryGetComponent<MachineAudio>(out _)) gameObject.AddComponent<MachineAudio>();
            CacheTreads();
            spindlePositions=new Vector3[spindle.Length]; spindleRotations=new Quaternion[spindle.Length];
            for(int i=0;i<spindle.Length;i++) { spindlePositions[i]=transform.InverseTransformPoint(spindle[i].position); spindleRotations[i]=Quaternion.Inverse(transform.rotation)*spindle[i].rotation; }
            if(scanLight!=null) lightPosition=transform.InverseTransformPoint(scanLight.position);
            if(crusherPanel!=null) panelPosition=transform.InverseTransformPoint(crusherPanel.position);
            if(hopperGate!=null) gatePosition=transform.InverseTransformPoint(hopperGate.position);
        }
        private void CacheTreads()
        {
            travel = 0;
            treadPositions = new Vector3[beltTreads.Length];
            treadRotations = new Quaternion[beltTreads.Length];
            for (int i=0; i<beltTreads.Length; i++)
            {
                treadRotations[i] = beltTreads[i].localRotation;
                treadPositions[i] = transform.InverseTransformPoint(beltTreads[i].position);
            }
        }
        public void ResetTreads()
        {
            if (treadPositions == null) return;
            for (int i=0; i<beltTreads.Length; i++)
            {
                beltTreads[i].localRotation = treadRotations[i];
                beltTreads[i].position = transform.TransformPoint(treadPositions[i]);
            }
        }
        public void UseTreads(Transform[] parts)
        {
            beltTreads = parts;
            CacheTreads();
        }
        private void LateUpdate()
        {
            if (machine == null || !((Behaviour)machine).isActiveAndEnabled) return;
            bool working=machine.Status==MachineStatus.Working || machine.Status==MachineStatus.StorageFull;
            if(conveyor!=null)
            {
                if (!conveyor.isActiveAndEnabled || conveyor.DistanceMoved <= 0f) return;
                if (conveyor.Shape != ConveyorShape.Straight)
                {
                    float sign = conveyor.Shape == ConveyorShape.RightCorner ? 1f : -1f;
                    Vector3 pivot = new Vector3(.5f * sign, 1.068f, -.5f);
                    travel = Mathf.Repeat(travel + conveyor.DistanceMoved * 2f * Mathf.Rad2Deg, 90f);
                    for (int i = 0; i < beltTreads.Length; i++)
                    {
                        Vector3 offset = treadPositions[i] - pivot;
                        float start = Mathf.Atan2(offset.z, -sign * offset.x) * Mathf.Rad2Deg;
                        float delta = Mathf.Repeat(start + travel, 90f) - start;
                        beltTreads[i].position = transform.TransformPoint(pivot + Quaternion.Euler(0,sign * delta,0) * offset);
                        beltTreads[i].localRotation = Quaternion.Euler(0,delta,0) * treadRotations[i];
                    }
                    return;
                }
                travel=Mathf.Repeat(travel+conveyor.DistanceMoved,.975f);
                for(int i=0;i<beltTreads.Length;i++)
                {
                    Vector3 position=treadPositions[i]; position.z=Mathf.Repeat(position.z+travel+.4875f,.975f)-.4875f;
                    beltTreads[i].position=transform.TransformPoint(position);
                }
                return;
            }
            if(working) phase+=Time.deltaTime/Mathf.Max(.05f,machine.Upgrades!=null?machine.Upgrades.Duration:1f);
            else phase=0f;
            if (working && beltTreads.Length > 0)
            {
                travel = Mathf.Repeat(travel + Time.deltaTime * .8f, 2f);
                for (int i = 0; i < beltTreads.Length; i++)
                {
                    Vector3 position = treadPositions[i];
                    position.x = Mathf.Repeat(position.x + travel + 1f, 2f) - 1f;
                    float fraction = Mathf.Clamp01((1f - Mathf.Abs(position.x)) / .1f);
                    position.x = Mathf.Clamp(position.x, -.9f, .9f);
                    beltTreads[i].position = transform.TransformPoint(position);
                    beltTreads[i].localScale = new Vector3(fraction, 1f, 1f);
                }
            }
            float pulse=working?Mathf.Sin(Mathf.Repeat(phase,1f)*Mathf.PI):0f;
            foreach(Transform roller in rollers) if(working) roller.Rotate(transform.forward,Time.deltaTime*180f,Space.World);
            for(int i=0;i<spindle.Length;i++)
            {
                spindle[i].position=transform.TransformPoint(spindlePositions[i]-Vector3.up*(pulse*.07f));
                spindle[i].rotation=transform.rotation*Quaternion.AngleAxis(working?phase*720f:0f,Vector3.up)*spindleRotations[i];
            }
            if(scanLight!=null) scanLight.position=transform.TransformPoint(lightPosition+Vector3.right*(working?Mathf.Sin(phase*Mathf.PI*2f)*.32f:0f));
            if(crusherPanel!=null) crusherPanel.position=transform.TransformPoint(panelPosition+Vector3.up*(pulse*.05f));
            if(hopperGate!=null) hopperGate.position=transform.TransformPoint(gatePosition-Vector3.up*(pulse*.015f));
        }
    }
}
