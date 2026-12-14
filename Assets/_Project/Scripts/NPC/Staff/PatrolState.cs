using UnityEngine;

namespace TheLastGuest.NPC
{
    // Personel: waypoint'leri sırayla dolaşır, her noktada 2–4 sn bekler.
    // Oyuncuyu görürse → PlayerDetected. Ses duyarsa → Investigate.
    public class PatrolState : NPCState
    {
        private readonly StaffController staff;
        private readonly StuckDetector stuck = new StuckDetector();
        private int pointIndex;
        private bool waiting;
        private float waitTimer;

        public PatrolState(StaffController staff) : base(staff)
        {
            this.staff = staff;
        }

        public override string Name => "Patrol";

        public override void Enter()
        {
            npc.Agent.speed = npc.Settings.walkSpeed;
            staff.Suspicion = 0f;   // S4c-2: devriyeye dönünce şüphe sıfırlanır
            GoToCurrentPoint();     // rotaya kaldığı yerden devam
        }

        public override void Tick()
        {
            // 0) S4c-2: Oyuncuyu gördüysem dur ve ona dön (görme, duymadan önemli)
            if (staff.NoticesPlayer)   // S5: masum oyuncuyu bir süre görmezden gelir
            {
                npc.StateMachine.ChangeState(staff.PlayerDetected);
                return;
            }

            // 1) Ses duyduysam her şeyi bırak, bakmaya git
            if (npc.Hearing != null && npc.Hearing.HasHeardNoise)
            {
                staff.Investigate.Target = npc.Hearing.LastNoisePosition;
                npc.Hearing.ClearNoise();
                npc.StateMachine.ChangeState(staff.Investigate);
                return;
            }

            // 2) Rota yoksa yerinde dur
            if (staff.PatrolPoints == null || staff.PatrolPoints.Length == 0) return;

            // 3) Noktada bekliyorsam süreyi say
            if (waiting)
            {
                waitTimer -= Time.deltaTime;
                if (waitTimer <= 0f) NextPoint();
                return;
            }

            // 4) Vardıysam beklemeye başla
            if (npc.HasReachedDestination())
            {
                waiting = true;
                waitTimer = Random.Range(npc.Settings.patrolWaitMin, npc.Settings.patrolWaitMax);
                return;
            }

            // 5) Takıldıysam bu noktayı atla (NPC asla sonsuza kadar takılmasın)
            if (stuck.IsStuck(npc.transform.position, npc.Settings.stuckCheckInterval, npc.Settings.stuckMinProgress))
            {
                Debug.LogWarning($"[{npc.name}] Patrol: takıldı, sonraki noktaya geçiyor.", npc);
                NextPoint();
            }
        }

        private void NextPoint()
        {
            pointIndex = (pointIndex + 1) % staff.PatrolPoints.Length;   // sondan başa dön
            GoToCurrentPoint();
        }

        private void GoToCurrentPoint()
        {
            waiting = false;
            stuck.Reset(npc.transform.position);

            if (staff.PatrolPoints == null || staff.PatrolPoints.Length == 0)
            {
                npc.Agent.ResetPath();
                return;
            }

            Transform point = staff.PatrolPoints[pointIndex];
            if (point == null || !npc.MoveTo(point.position))
            {
                // Nokta boş veya NavMesh dışında: kısa bekle, sonra sonrakine geç
                Debug.LogWarning($"[{npc.name}] Patrol: {pointIndex}. noktaya gidilemiyor.", npc);
                waiting = true;
                waitTimer = 0.5f;
            }
        }
    }
}