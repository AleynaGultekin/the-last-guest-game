using UnityEngine;

namespace TheLastGuest.NPC
{
    // Güvenlik: nöbet yerine (HomePosition) döner, orada durup yavaşça sağa-sola bakar.
    // Alarm gelirse → Respond (SecurityController yönetir). S4d-2: yasak alanda oyuncuyu görürse → Chase.
    public class GuardState : NPCState
    {
        private readonly SecurityController security;
        private readonly StuckDetector stuck = new StuckDetector();
        private bool atPost;
        private float baseYaw;
        private float scanTimer;

        public GuardState(SecurityController security) : base(security)
        {
            this.security = security;
        }

        public override string Name => "Guard";

        public override void Enter()
        {
            npc.Agent.speed = npc.Settings.walkSpeed;
            atPost = false;
            stuck.Reset(npc.transform.position);
            if (!npc.MoveTo(npc.HomePosition)) ArriveAtPost();   // gidemiyorsa buradan nöbet tut
        }

        public override void Tick()
        {
            // S4d-2: Oyuncuyu yasak alanda (ya da alarm varken) görürsem kovala
            if (npc.CanSeePlayer && (security.IsPlayerInRestrictedArea || security.IsAlarmActive))
            {
                npc.StateMachine.ChangeState(security.Chase);
                return;
            }

            if (!atPost)
            {
                bool stuckNow = stuck.IsStuck(npc.transform.position, npc.Settings.stuckCheckInterval, npc.Settings.stuckMinProgress);
                if (npc.HasReachedDestination() || stuckNow) ArriveAtPost();
                return;
            }

            // Tarama: sinüs dalgası -1..1 arası gidip gelir → sağa-sola bakış
            scanTimer += Time.deltaTime;
            float yaw = baseYaw + Mathf.Sin(scanTimer * npc.Settings.guardScanSpeed) * npc.Settings.guardScanAngle;
            npc.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private void ArriveAtPost()
        {
            atPost = true;
            npc.Agent.ResetPath();
            baseYaw = npc.transform.eulerAngles.y;   // şu an baktığı yön taramanın ortası
            scanTimer = 0f;
        }
    }
}