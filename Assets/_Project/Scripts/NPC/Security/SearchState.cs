using UnityEngine;
using TheLastGuest.Core;

namespace TheLastGuest.NPC
{
    // Güvenlik: merkezin çevresinde 3 rastgele NavMesh noktasını kontrol eder.
    // Noktalar bitince yerinde etrafa bakar. 15 sn dolunca alarmı kapatır → Guard.
    // S4d-2: oyuncuyu görürse → Chase.
    public class SearchState : NPCState
    {
        private readonly SecurityController security;
        private readonly StuckDetector stuck = new StuckDetector();
        private float timer;
        private int pointsLeft;
        private bool moving;

        public Vector3 Center { get; set; }   // aramanın merkezi (alarm yeri / son görülen yer)

        public SearchState(SecurityController security) : base(security)
        {
            this.security = security;
        }

        public override string Name => "Search";

        public override void Enter()
        {
            npc.Agent.speed = npc.Settings.walkSpeed;
            timer = npc.Settings.searchDuration;
            pointsLeft = npc.Settings.searchPointCount;
            GoToNextPoint();
        }

        public override void Tick()
        {
            // S4d-2: Oyuncuyu gördüm → kovala
            if (npc.CanSeePlayer)
            {
                npc.StateMachine.ChangeState(security.Chase);
                return;
            }

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                Finish();
                return;
            }

            if (moving)
            {
                bool stuckNow = stuck.IsStuck(npc.transform.position, npc.Settings.stuckCheckInterval, npc.Settings.stuckMinProgress);
                if (npc.HasReachedDestination() || stuckNow) GoToNextPoint();
                return;
            }

            // Noktalar bitti: süre dolana kadar yerinde dönerek bak
            npc.transform.Rotate(0f, npc.Settings.investigateTurnSpeed * Time.deltaTime, 0f);
        }

        private void GoToNextPoint()
        {
            stuck.Reset(npc.transform.position);

            if (pointsLeft <= 0)
            {
                moving = false;
                npc.Agent.ResetPath();
                return;
            }
            pointsLeft--;

            // Merkezin çevresinde rastgele bir nokta (yükseklik merkezle aynı)
            Vector3 point = Center + Random.insideUnitSphere * npc.Settings.searchRadius;
            point.y = Center.y;

            moving = npc.MoveTo(point);
            if (!moving) GoToNextPoint();   // NavMesh dışına düştüyse sıradakini dene
        }

        private void Finish()
        {
            if (CaptureSystem.Instance != null && CaptureSystem.Instance.AlarmActive)
            {
                CaptureSystem.Instance.ClearAlarm();
                Debug.Log($"[{npc.name}] Arama bitti, oyuncu bulunamadı. Alarm kapatıldı.", npc);
            }
            npc.StateMachine.ChangeState(security.Guard);
        }
    }
}