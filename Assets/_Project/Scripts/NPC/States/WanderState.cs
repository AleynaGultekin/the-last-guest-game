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
            // S2: YENİ – oyuncuyu görürsem her şeyi bırak, izle
            if (npc.CanSeePlayer)
            {
                npc.StateMachine.ChangeState(npc.Observe);
                return;
            }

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

                if (!NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                    continue;

                NavMeshPath path = new NavMeshPath();
                if (npc.Agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete)
                {
                    npc.Agent.SetPath(path);
                    targetPoint = hit.position;
                    return true;
                }
            }
            return false;
        }
    }
}