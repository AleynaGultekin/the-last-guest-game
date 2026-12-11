using UnityEngine;

namespace TheLastGuest.NPC
{
    // Personel: sesin geldiği yere gider, orada 5 sn dönerek etrafa bakar, sonra → Patrol.
    // Yolda yeni ses duyarsa o sese yönelir. (S4c-2: oyuncuyu görürse → PlayerDetected)
    public class InvestigateState : NPCState
    {
        private readonly StaffController staff;
        private readonly StuckDetector stuck = new StuckDetector();
        private bool arrived;
        private float lookTimer;

        // Nereye bakılacak? Bu duruma geçmeden önce ayarlanır (ses konumu / son görülen yer)
        public Vector3 Target { get; set; }

        public InvestigateState(StaffController staff) : base(staff)
        {
            this.staff = staff;
        }

        public override string Name => "Investigate";

        public override void Enter()
        {
            npc.Agent.speed = npc.Settings.walkSpeed;
            GoToTarget();
        }

        public override void Tick()
        {
            // Yeni ses: hedefi güncelle
            if (npc.Hearing != null && npc.Hearing.HasHeardNoise)
            {
                Target = npc.Hearing.LastNoisePosition;
                npc.Hearing.ClearNoise();
                GoToTarget();
                return;
            }

            if (!arrived)
            {
                // Vardım ya da takıldım → olduğum yerden etrafa bakmaya başla
                bool stuckNow = stuck.IsStuck(npc.transform.position, npc.Settings.stuckCheckInterval, npc.Settings.stuckMinProgress);
                if (npc.HasReachedDestination() || stuckNow) StartLooking();
                return;
            }

            // Etrafa bak: yerinde yavaşça dön
            npc.transform.Rotate(0f, npc.Settings.investigateTurnSpeed * Time.deltaTime, 0f);

            lookTimer -= Time.deltaTime;
            if (lookTimer <= 0f)
                npc.StateMachine.ChangeState(staff.Patrol);   // bir şey yok, devriyeye dön
        }

        private void GoToTarget()
        {
            arrived = false;
            stuck.Reset(npc.transform.position);
            if (!npc.MoveTo(Target)) StartLooking();   // ulaşılamıyorsa buradan bak
        }

        private void StartLooking()
        {
            arrived = true;
            lookTimer = npc.Settings.investigateTime;
            npc.Agent.ResetPath();
        }
    }
}