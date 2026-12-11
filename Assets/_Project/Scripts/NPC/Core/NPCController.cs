using UnityEngine;
using UnityEngine.AI;
using TheLastGuest.Core;

namespace TheLastGuest.NPC
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class NPCController : MonoBehaviour, IResettable
    {
        [SerializeField] private NPCBehaviourSettings settings;
        [SerializeField] private bool logStateChanges = true;
        [SerializeField] private string currentStateName;   // Inspector'da görmek için

        public NavMeshAgent Agent { get; private set; }
        public VisionSensor Vision { get; private set; }
        public HearingSensor Hearing { get; private set; }   // S4b
        public NPCBehaviourSettings Settings => settings;
        public Vector3 HomePosition { get; private set; }
        public NPCStateMachine StateMachine { get; private set; }

        public bool CanSeePlayer => Vision != null && Vision.CanSeeTarget;

        public IdleState Idle { get; private set; }
        public WanderState Wander { get; private set; }
        public ObserveState Observe { get; private set; }

        private Quaternion homeRotation;
        private NPCState initialState;

        private void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Vision = GetComponent<VisionSensor>();
            Hearing = GetComponent<HearingSensor>();   // S4b: yoksa null kalır, sorun değil
            HomePosition = transform.position;
            homeRotation = transform.rotation;

            StateMachine = new NPCStateMachine();
            StateMachine.OnStateChanged += HandleStateChanged;

            Idle = new IdleState(this);
            Wander = new WanderState(this);
            Observe = new ObserveState(this);
        }

        private void Start()
        {
            if (settings == null)
            {
                Debug.LogError($"[{name}] NPCBehaviourSettings atanmamış!", this);
                enabled = false;
                return;
            }
            if (Vision == null) Debug.LogWarning($"[{name}] VisionSensor yok, NPC göremeyecek.", this);

            initialState = Idle;
            StateMachine.ChangeState(initialState);
        }

        private void Update()
        {
            StateMachine.Tick();
        }

        private void OnDestroy()
        {
            StateMachine.OnStateChanged -= HandleStateChanged;
        }

        // CheckpointManager oyuncu yakalanınca bunu çağırır
        [ContextMenu("Test: Checkpoint'e sıfırla")]
        public void ResetToCheckpoint()
        {
            if (StateMachine == null || initialState == null) return;

            Agent.Warp(HomePosition);
            transform.rotation = homeRotation;
            Agent.ResetPath();
            if (Hearing != null) Hearing.ClearNoise();   // S4b: eski gürültüyü unut
            StateMachine.Restart(initialState);
        }

        private void HandleStateChanged(NPCState newState)
        {
            currentStateName = newState.Name;
            if (logStateChanges) Debug.Log($"[{name}] → {newState.Name}", this);
        }
    }
}