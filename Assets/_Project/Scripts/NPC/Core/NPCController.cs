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
        [Tooltip("Checkpoint'e dönünce NPC'nin oyuncuyu kaç saniye görmezden geleceği")]
        [SerializeField] private float resetGracePeriod = 3f;
        private float ignorePlayerUntil;   // bu zamana kadar oyuncu "görünmez"

        public NavMeshAgent Agent { get; private set; }
        public VisionSensor Vision { get; private set; }
        public HearingSensor Hearing { get; private set; }
        public NPCBehaviourSettings Settings => settings;
        public Vector3 HomePosition { get; private set; }
        public NPCStateMachine StateMachine { get; private set; }

        public bool CanSeePlayer => Vision != null && Vision.CanSeeTarget && Time.time >= ignorePlayerUntil;

        // Konuk durumları (sadece konuk NPC'de dolu, personelde null)
        public IdleState Idle { get; private set; }
        public WanderState Wander { get; private set; }
        public ObserveState Observe { get; private set; }

        private Quaternion homeRotation;
        private NPCState initialState;

        private void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Vision = GetComponent<VisionSensor>();
            Hearing = GetComponent<HearingSensor>();
            HomePosition = transform.position;
            homeRotation = transform.rotation;

            StateMachine = new NPCStateMachine();
            StateMachine.OnStateChanged += HandleStateChanged;

            initialState = CreateStates();   // S4c: her NPC tipi kendi durumlarını kurar
        }

        // S4c: Konuk NPC'nin durumları. Personel/Güvenlik bunu override eder.
        // Geri dönen durum = NPC'nin başlangıç durumu.
        protected virtual NPCState CreateStates()
        {
            Idle = new IdleState(this);
            Wander = new WanderState(this);
            Observe = new ObserveState(this);
            return Idle;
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

        // S4c: NavMesh'te hedefe en yakın noktayı bul ve oraya yürü.
        // Hedef NavMesh dışındaysa (duvarın içi vb.) 2 m içindeki en yakın noktaya gider.
        public bool MoveTo(Vector3 target)
        {
            if (!NavMesh.SamplePosition(target, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                return false;
            return Agent.SetDestination(hit.position);
        }

        // S4c: Hedefe vardım mı? (yükseklik farkını yok sayar)
        public bool HasReachedDestination()
        {
            if (Agent.pathPending) return false;
            Vector3 toTarget = Agent.destination - transform.position;
            toTarget.y = 0f;
            return toTarget.magnitude <= settings.arriveDistance;
        }
        // S4c: Yerinde durup bir noktaya yumuşakça dön (oyuncuya bakmak için)
        public void FaceTowards(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) return;
            Quaternion look = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, settings.turnSpeed * Time.deltaTime);
        }
        // S4e: YENİ – Başka bir NPC "oyuncuyu şurada gördüm" dediğinde çağrılır.
        // Varsayılan: bir şey yapma (konuk). Güvenlik bunu override eder.
        public virtual void ReceiveAlert(Vector3 playerPosition, NPCController sender) { }
        // CheckpointManager oyuncu yakalanınca bunu çağırır
        [ContextMenu("Test: Checkpoint'e sıfırla")]
        public virtual void ResetToCheckpoint()
        {
            if (StateMachine == null || initialState == null) return;

            Agent.Warp(HomePosition);
            transform.rotation = homeRotation;
            Agent.ResetPath();
            if (Hearing != null) Hearing.ClearNoise();
            ignorePlayerUntil = Time.time + resetGracePeriod;   // koruma süresi
            StateMachine.Restart(initialState);
        }

        private void HandleStateChanged(NPCState newState)
        {
            currentStateName = newState.Name;
            if (logStateChanges) Debug.Log($"[{name}] → {newState.Name}", this);
        }
    }
}