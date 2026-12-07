using UnityEngine;
using UnityEngine.AI;

namespace TheLastGuest.NPC
{
    public class WanderState : NPCState
    {
        private readonly StuckDetector stuckDetector = new StuckDetector();
        private Vector3 targetPoint;
        private bool hasTarget;

        public WanderState(NPCController npc) : base(npc) { }

        public override string Name => "Wander";

        public override void Enter()
        {
            npc.Agent.speed = npc.Settings.walkSpeed;
            hasTarget = TrySetRandomDestination();
            stuckDetector.Reset(npc.transform.position);
        }

        public override void Tick()
        {
            // Geçişi Enter'da değil Tick'te yapıyoruz; Enter içinden durum değiştirmek karışıklık yaratır.
            if (!hasTarget || HasArrived())
            {
                npc.StateMachine.ChangeState(npc.Idle);
                return;
            }

            if (stuckDetector.IsStuck(npc.transform.position,
                                      npc.Settings.stuckCheckInterval,
                                      npc.Settings.stuckMinProgress))
            {
                Debug.LogWarning($"[{npc.name}] Takıldı, yeni hedef seçiliyor.", npc);
                hasTarget = TrySetRandomDestination();
            }
        }

        private bool HasArrived()
        {
            // Y eksenini yok sayıyoruz; sadece yatay mesafe önemli
            Vector3 a = npc.transform.position;
            Vector3 b = targetPoint;
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b) <= npc.Agent.stoppingDistance + npc.Settings.arriveDistance;
        }

        private bool TrySetRandomDestination()
        {
            for (int i = 0; i < npc.Settings.wanderPointAttempts; i++)
            {
                Vector3 randomPoint = npc.HomePosition + Random.insideUnitSphere * npc.Settings.wanderRadius;

                // 1) Rastgele noktaya en yakın NavMesh noktasını bul
                if (!NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    continue;

                // 2) Oraya gerçekten tam bir yol var mı? (Kapalı odalara hedef seçmeyi engeller)
                NavMeshPath path = new NavMeshPath();
                if (npc.Agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete)
                {
                    npc.Agent.SetPath(path);
                    targetPoint = hit.position;
                    return true;
                }
            }
            return false;   // Bulunamazsa Tick bizi Idle'a geri gönderir, Idle sonra tekrar dener
        }
    }
}
