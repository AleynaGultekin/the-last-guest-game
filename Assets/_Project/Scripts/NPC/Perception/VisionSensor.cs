using UnityEngine;
using TheLastGuest.Core;   // S4a: CaptureSystem için

namespace TheLastGuest.NPC
{
    // NPC'nin gözü: oyuncuyu görüyor mu? (1. menzil, 2. açı, 3. Raycast ile görüş hattı)
    public class VisionSensor : MonoBehaviour
    {
        [SerializeField] private string targetTag = "Player";
        [SerializeField] private bool showGizmo = true;

        private NPCController npc;
        private Transform target;
        private Collider targetCollider;

        public bool CanSeeTarget { get; private set; }
        public Vector3 LastSeenPosition { get; private set; }

        private void Awake()
        {
            npc = GetComponent<NPCController>();
        }

        private void Start()
        {
            GameObject player = GameObject.FindWithTag(targetTag);
            if (player == null)
            {
                Debug.LogWarning($"[{name}] '{targetTag}' tag'li nesne bulunamadı, görüş kapalı.", this);
                return;
            }
            target = player.transform;
            targetCollider = player.GetComponent<Collider>();
        }

        private void Update()
        {
            if (target == null || npc == null || npc.Settings == null)
            {
                CanSeeTarget = false;
                return;
            }

            // S4a: YENİ – Oyuncu saklanıyorsa (dolap, perde arkası…) kimse göremez
            if (IsTargetHidden())
            {
                CanSeeTarget = false;
                return;
            }

            CanSeeTarget = CanSee(GetTargetPoint());
            if (CanSeeTarget) LastSeenPosition = target.position;
        }

        // S4a: YENİ – Sahnede CaptureSystem yoksa (ör. test sahnesi) saklanma yok sayılır
        private bool IsTargetHidden()
        {
            return CaptureSystem.Instance != null && CaptureSystem.Instance.IsPlayerHidden;
        }

        private Vector3 GetEyePosition(NPCBehaviourSettings s)
        {
            return transform.position + Vector3.up * s.eyeHeight;
        }

        private Vector3 GetTargetPoint()
        {
            return targetCollider != null ? targetCollider.bounds.center : target.position;
        }

        private bool CanSee(Vector3 point)
        {
            NPCBehaviourSettings s = npc.Settings;
            Vector3 eye = GetEyePosition(s);
            Vector3 toTarget = point - eye;
            float distance = toTarget.magnitude;
            if (distance < 0.01f) return true;

            // 1) Menzil
            if (distance > s.viewDistance) return false;

            // 2) Açı: sadece yatay düzlemde, NPC'nin önüne göre
            Vector3 flat = toTarget;
            flat.y = 0f;
            if (Vector3.Angle(transform.forward, flat) > s.viewAngle * 0.5f) return false;

            // 3) Görüş hattı: gözden oyuncuya ışın at, arada Environment varsa göremez
            bool blocked = Physics.Raycast(eye, toTarget / distance, distance,
                                           s.obstacleMask, QueryTriggerInteraction.Ignore);
            return !blocked;
        }

        private void OnDrawGizmos()
        {
            if (!showGizmo) return;
            NPCController controller = GetComponent<NPCController>();
            if (controller == null || controller.Settings == null) return;

            NPCBehaviourSettings s = controller.Settings;
            Vector3 eye = GetEyePosition(s);
            float half = s.viewAngle * 0.5f;
            const int segments = 20;

            Gizmos.color = CanSeeTarget ? Color.red : Color.yellow;

            Vector3 previous = eye + Quaternion.Euler(0f, -half, 0f) * transform.forward * s.viewDistance;
            Gizmos.DrawLine(eye, previous);
            for (int i = 1; i <= segments; i++)
            {
                float angle = -half + s.viewAngle * i / segments;
                Vector3 point = eye + Quaternion.Euler(0f, angle, 0f) * transform.forward * s.viewDistance;
                Gizmos.DrawLine(previous, point);
                previous = point;
            }
            Gizmos.DrawLine(eye, previous);

            if (CanSeeTarget && target != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(eye, GetTargetPoint());
            }
        }
    }
}