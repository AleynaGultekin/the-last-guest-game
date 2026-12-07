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
        public NPCBehaviourSettings Settings => settings;
        public Vector3 HomePosition { get; private set; }
        public NPCStateMachine StateMachine { get; private set; }

        // Durumlar bir kez oluşturulur ve tekrar tekrar kullanılır
        public IdleState Idle { get; private set; }
        public WanderState Wander { get; private set; }

        private void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            HomePosition = transform.position;

            StateMachine = new NPCStateMachine();
            StateMachine.OnStateChanged += HandleStateChanged;

            Idle = new IdleState(this);
            Wander = new WanderState(this);
        }

        private void Start()
        {
            if (settings == null)
            {
                Debug.LogError($"[{name}] NPCBehaviourSettings atanmamış!", this);
                enabled = false;
                return;
            }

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
