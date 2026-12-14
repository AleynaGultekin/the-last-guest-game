using UnityEngine;
using TheLastGuest.Core;

namespace TheLastGuest.NPC
{
    // Güvenlik: oyuncuyu KOŞARAK kovalar. 1,2 m'ye girerse → Escort.
    // 4 sn göremezse son gördüğü yerde → Search.
    // Kovalama başlarken alarm yoksa alarm verir → diğer güvenlikler de gelir.
    public class ChaseState : NPCState
    {
        private const float RepathInterval = 0.2f;   // hedefi saniyede 5 kez güncelle (her karede değil)

        private readonly SecurityController security;
        private float lostTimer;
        private float repathTimer;

        public ChaseState(SecurityController security) : base(security)
        {
            this.security = security;
        }

        public override string Name => "Chase";

        public override void Enter()
        {
            npc.Agent.speed = npc.Settings.runSpeed;
            lostTimer = 0f;
            repathTimer = 0f;

            Vector3 lastSeen = npc.Vision.LastSeenPosition;
            npc.MoveTo(lastSeen);

            // Diğer güvenliği uyar (S4e'de NPCAlertBroadcaster ile de yapılacak).
            // Not: Bu alarm bize de gelir ama Chase'teyken HandleAlarm görmezden gelir.
            if (CaptureSystem.Instance != null && !CaptureSystem.Instance.AlarmActive)
                CaptureSystem.Instance.RaiseAlarm(lastSeen, null);
        }

        public override void Tick()
        {
            Vector3 lastSeen = npc.Vision.LastSeenPosition;

            if (npc.CanSeePlayer)
            {
                lostTimer = 0f;

                // Yeterince yakın mıyım? (yükseklik farkını yok say)
                Vector3 toPlayer = lastSeen - npc.transform.position;
                toPlayer.y = 0f;
                if (toPlayer.magnitude <= npc.Settings.catchDistance)
                {
                    npc.StateMachine.ChangeState(security.Escort);
                    return;
                }

                // Oyuncu hareket ediyor: hedefi aralıklarla güncelle
                repathTimer -= Time.deltaTime;
                if (repathTimer <= 0f)
                {
                    npc.MoveTo(lastSeen);
                    repathTimer = RepathInterval;
                }
                return;
            }

            // Göremiyorum: son gördüğüm yere koşmaya devam et, süreyi say
            lostTimer += Time.deltaTime;
            if (lostTimer >= npc.Settings.chaseLoseSightTime)
            {
                security.Search.Center = lastSeen;
                npc.StateMachine.ChangeState(security.Search);
            }
        }
    }
}