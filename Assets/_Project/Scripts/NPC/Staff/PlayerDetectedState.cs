using UnityEngine;

namespace TheLastGuest.NPC
{
    // Personel: durur, oyuncuya döner ("?" işareti S4c-3'te).
    // Oyuncu şüpheliyse (yasak alanda / davetsiz) kısa tepki süresinden sonra → Suspicious.
    // S5: Şüpheli değilse (davetli, ortak alanda) bir süre bakar → Patrol.
    // Görüş kaybolursa: şüpheliyse → Investigate, değilse → Patrol.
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

                if (staff.IsPlayerSuspect)
                {
                    if (seenTimer >= npc.Settings.detectReactionTime)
                        npc.StateMachine.ChangeState(staff.Suspicious);
                }
                else if (seenTimer >= npc.Settings.glanceTime)
                {
                    // S5: Masum oyuncu – bir süre baktı, işine dönüyor
                    staff.IgnoreInnocentPlayer();
                    npc.StateMachine.ChangeState(staff.Patrol);
                }
                return;
            }

            // Görmüyorum: biraz bekle
            lostTimer += Time.deltaTime;
            if (lostTimer < npc.Settings.loseSightTime) return;

            if (staff.IsPlayerSuspect)
            {
                // Şüpheli oyuncu kayboldu: son görüldüğü yere bakmaya git
                staff.Investigate.Target = npc.Vision.LastSeenPosition;
                npc.StateMachine.ChangeState(staff.Investigate);
            }
            else
            {
                // S5: Masum oyuncu gitti, peşine düşmeye gerek yok
                staff.IgnoreInnocentPlayer();
                npc.StateMachine.ChangeState(staff.Patrol);
            }
        }
    }
}