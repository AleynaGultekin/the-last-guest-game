using UnityEngine;
using UnityEngine.AI;

namespace TheLastGuest.NPC
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class NPCController : MonoBehaviour
    {
        [SerializeField] private NPCBehaviourSettings settings;
        [SerializeField] private bool logStateChanges = true;
        [SerializeField] private string currentStateName;   // Sadece Inspector'da izlemek için

        public NavMeshAgent Agent { get; private set; }
        public VisionSensor Vision { get; private set; }     // S2: YENİ
        public NPCBehaviourSettings Settings => settings;
        public Vector3 HomePosition { get; private set; }
        public NPCStateMachine StateMachine { get; private set; }

        // S2: YENİ – durumlar tek satırla "oyuncuyu görüyor muyum?" diye sorabilsin
        public bool CanSeePlayer => Vision != null && Vision.CanSeeTarget;

        public IdleState Idle { get; private set; }
        public WanderState Wander { get; private set; }
        public ObserveState Observe { get; private set; }   // S2: YENİ

        private void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Vision = GetComponent<VisionSensor>();            // S2: YENİ
            HomePosition = transform.position;

            StateMachine = new NPCStateMachine();
            StateMachine.OnStateChanged += HandleStateChanged;

            Idle = new IdleState(this);
            Wander = new WanderState(this);
            Observe = new ObserveState(this);                 // S2: YENİ
        }

        private void Start()
        {
            if (settings == null)
            {
                Debug.LogError($"[{name}] NPCBehaviourSettings atanmamış!", this);
                enabled = false;
                return;
            }
            if (Vision == null)                               // S2: YENİ
                Debug.LogWarning($"[{name}] VisionSensor yok, NPC oyuncuyu göremez.", this);

            StateMachine.ChangeState(Idle);
        }

        private void Update()
        {
            StateMachine.Tick();
        }

        private void OnDestroy()
        {
            StateMachine.OnStateChanged -= HandleStateChanged;
        }

        private void HandleStateChanged(NPCState newState)
        {
            currentStateName = newState.Name;
            if (logStateChanges) Debug.Log($"[{name}] → {newState.Name}", this);
        }
    }
}