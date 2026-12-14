using UnityEngine;
using TheLastGuest.Core;

namespace TheLastGuest.NPC
{
    // Güvenlik: oyuncuyu yakaladı. CaptureSystem.CatchPlayer() → Aleyna'nın Game Over'ı
    // ("Malikaneden atıldın", bölüm başından tekrar). Kısa süre sonra → Guard.
    public class EscortState : NPCState
    {
        private readonly SecurityController security;
        private float timer;

        public EscortState(SecurityController security) : base(security)
        {
            this.security = security;
        }

        public override string Name => "Escort";

        public override void Enter()
        {
            npc.Agent.ResetPath();
            timer = npc.Settings.alertDuration;

            if (CaptureSystem.Instance == null)
            {
                Debug.LogWarning($"[{npc.name}] Sahnede CaptureSystem yok, yakalama yapılamadı.", npc);
                return;
            }

            Debug.Log($"[{npc.name}] OYUNCUYU YAKALADI!", npc);
            CaptureSystem.Instance.CatchPlayer();   // varsayılan sonuç: FO_Ejected
        }

        public override void Tick()
        {
            npc.FaceTowards(npc.Vision.LastSeenPosition);

            timer -= Time.deltaTime;
            if (timer <= 0f)
                npc.StateMachine.ChangeState(security.Guard);
        }
    }
}