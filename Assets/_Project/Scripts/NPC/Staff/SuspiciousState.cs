using UnityEngine;

namespace TheLastGuest.NPC
{
    // Personel: oyuncuyu izler, şüphe 0'dan 1'e dolar.
    // Koşan oyuncu ×runningMultiplier, yasak alan ×restrictedAreaMultiplier hızlandırır.
    // Şüphe dolarsa → AlertSecurity. Görüş kaybolursa → Investigate.
    public class SuspiciousState : NPCState
    {
        private readonly StaffController staff;
        private float lostTimer;
        private Vector3 lastPlayerPosition;

        public SuspiciousState(StaffController staff) : base(staff)
        {
            this.staff = staff;
        }

        public override string Name => "Suspicious";

        public override void Enter()
        {
            npc.Agent.ResetPath();
            lostTimer = 0f;
            lastPlayerPosition = npc.Vision.LastSeenPosition;
        }

        public override void Tick()
        {
            if (Time.deltaTime <= 0f) return;   // oyun durdurulmuşsa (diyalog/pause) hesaplama

            if (npc.CanSeePlayer)
            {
                lostTimer = 0f;
                Vector3 playerPosition = npc.Vision.LastSeenPosition;
                npc.FaceTowards(playerPosition);

                // Oyuncunun hızı = bu karede aldığı yol / geçen süre
                float playerSpeed = Vector3.Distance(playerPosition, lastPlayerPosition) / Time.deltaTime;
                lastPlayerPosition = playerPosition;

                float fillRate = npc.Settings.suspicionFillRate;
                if (playerSpeed > npc.Settings.playerRunSpeedThreshold) fillRate *= npc.Settings.runningMultiplier;
                if (staff.IsPlayerInRestrictedArea) fillRate *= npc.Settings.restrictedAreaMultiplier;

                staff.Suspicion += fillRate * Time.deltaTime;
                if (staff.Suspicion >= 1f)
                    npc.StateMachine.ChangeState(staff.AlertSecurity);
                return;
            }

            lostTimer += Time.deltaTime;
            if (lostTimer >= npc.Settings.loseSightTime)
            {
                staff.Investigate.Target = npc.Vision.LastSeenPosition;
                npc.StateMachine.ChangeState(staff.Investigate);
            }
        }
    }
}