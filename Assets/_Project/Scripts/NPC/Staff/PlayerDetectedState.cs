using UnityEngine;

namespace TheLastGuest.NPC
{
    // Personel: durur, oyuncuya döner ("?" işareti S4c-3'te).
    // Oyuncu şüpheliyse (yasak alanda / davetsiz) kısa tepki süresinden sonra → Suspicious.
    // Görüş kaybolursa → Investigate (oyuncunun son görüldüğü yer).
    public class PlayerDetectedState : NPCState
    {
        private readonly StaffController staff;
        private float seenTimer;
        private float lostTimer;

        public PlayerDetectedState(StaffController staff) : base(staff)
        {
            this.staff = staff;
        }

        public override string Name => "PlayerDetected";

        public override void Enter()
        {
            npc.Agent.ResetPath();   // dur
            seenTimer = 0f;
            lostTimer = 0f;
        }

        public override void Tick()
        {
            if (npc.CanSeePlayer)
            {
                lostTimer = 0f;
                npc.FaceTowards(npc.Vision.LastSeenPosition);

                seenTimer += Time.deltaTime;
                if (seenTimer >= npc.Settings.detectReactionTime && staff.IsPlayerSuspect)
                    npc.StateMachine.ChangeState(staff.Suspicious);
                return;
            }

            // Görmüyorum: biraz bekle, hâlâ yoksa son görüldüğü yere bakmaya git
            lostTimer += Time.deltaTime;
            if (lostTimer >= npc.Settings.loseSightTime)
            {
                staff.Investigate.Target = npc.Vision.LastSeenPosition;
                npc.StateMachine.ChangeState(staff.Investigate);
            }
        }
    }
}