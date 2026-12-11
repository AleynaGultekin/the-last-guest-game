using UnityEngine;
using UnityEngine.AI;
using TheLastGuest.Core;   // S4a: IResettable için

namespace TheLastGuest.NPC
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class NPCController : MonoBehaviour, IResettable   // S4a: IResettable
    {
        [SerializeField] private NPCBehaviourSettings settings;
        [SerializeField] private bool logStateChanges = true;
        [SerializeField] private string currentStateName;

        public NavMeshAgent Agent { get; private set; }
        public VisionSensor Vision { get; private set; }
        public NPCBehaviourSettings Settings => settings;
        public Vector3 HomePosition { get; private set; }
        public NPCStateMachine StateMachine { get; private set; }

        public bool CanSeePlayer => Vision != null && Vision.CanSeeTarget;

        public IdleState Idle { get; private set; }
        public WanderState Wander { get; private set; }
        public ObserveState Observe { get; private set; }

        private Quaternion homeRotation;   // S4a: başlangıçta hangi yöne baktığı
        private NPCState initialState;     // S4a: checkpoint'te dönülecek ilk durum

        private void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Vision = GetComponent<VisionSensor>();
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
            if (Vision == null)
                Debug.LogWarning($"[{name}] VisionSensor yok, NPC oyuncuyu göremez.", this);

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

        // S4a: YENİ – Game Over → "Bölüm başından tekrar" denince CheckpointManager çağırır.
        // ContextMenu sayesinde Inspector'dan elle de test edilebilir.
        [ContextMenu("Test: Checkpoint'e sıfırla")]
        public void ResetToCheckpoint()
        {
            if (StateMachine == null || initialState == null) return;   // Henüz Start çalışmadıysa

            Agent.Warp(HomePosition);          // NavMesh'te ışınlan (transform.position yerine Warp!)
            transform.rotation = homeRotation;
            Agent.ResetPath();                 // Eski hedefi unut
            StateMachine.Restart(initialState);
        }

        private void HandleStateChanged(NPCState newState)
        {
            currentStateName = newState.Name;
            if (logStateChanges) Debug.Log($"[{name}] → {newState.Name}", this);
        }
    }
}