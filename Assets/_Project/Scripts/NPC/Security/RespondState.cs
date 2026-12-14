using UnityEngine;

namespace TheLastGuest.NPC
{
    // Güvenlik: alarmın verildiği yere KOŞAR. Varınca → Search.
    // S4d-2: yolda oyuncuyu görürse → Chase.
    public class RespondState : NPCState
    {
        private readonly SecurityController security;
        private readonly StuckDetector stuck = new StuckDetector();
        private bool canReach;

        public Vector3 Target { get; set; }   // alarm konumu

        public RespondState(SecurityController security) : base(security)
        {
            this.security = security;
        }

        public override string Name => "Respond";

        public override void Enter()
        {
            npc.Agent.speed = npc.Settings.runSpeed;   // koşuyor
            stuck.Reset(npc.transform.position);
            canReach = npc.MoveTo(Target);
            // Not: Enter içinde ChangeState çağırmıyoruz; ulaşılamıyorsa Tick'te Search'e geçer
        }

        public override void Tick()
        {
            // S4d-2: Oyuncuyu gördüm → kovala
            if (npc.CanSeePlayer)
            {
                npc.StateMachine.ChangeState(security.Chase);
                return;
            }

            bool stuckNow = stuck.IsStuck(npc.transform.position, npc.Settings.stuckCheckInterval, npc.Settings.stuckMinProgress);
            if (!canReach || npc.HasReachedDestination() || stuckNow)
            {
                security.Search.Center = Target;
                npc.StateMachine.ChangeState(security.Search);
            }
        }
    }
}