using UnityEngine;

namespace TheLastGuest.NPC
{
    // Murat: durur ve oyuncuyu uzaktan izler (yüzünü ona döner).
    // Konuşma başlarsa → Talk. Tehlikeli alan (gizli geçit) → Confront.
    // Oyuncu yasak alandaysa → Follow. Oyuncuyu loseSightTime boyunca göremezse → Socialize.
    public class MuratObserveState : NPCState
    {
        private readonly MuratController murat;
        private float lostTimer;

        public MuratObserveState(MuratController murat) : base(murat)
        {
            this.murat = murat;
        }

        public override string Name => "Observe";

        public override void Enter()
        {
            npc.Agent.ResetPath();
            lostTimer = 0f;
            Debug.Log($"[{npc.name}] Oyuncuyu izlemeye başladı", npc);
        }

        public override void Tick()
        {
            if (murat.IsTalkingToPlayer)
            {
                npc.StateMachine.ChangeState(murat.Talk);
                return;
            }

            if (murat.CheckDangerZones()) return;   // S7-3

            if (npc.CanSeePlayer)
            {
                lostTimer = 0f;

                // S7-2: Oyuncu yasak alana girdiyse artık sadece bakmak yetmez
                if (RestrictedArea.PlayerInside)
                {
                    npc.StateMachine.ChangeState(murat.Follow);
                    return;
                }

                npc.FaceTowards(npc.Vision.LastSeenPosition);
                return;
            }

            lostTimer += Time.deltaTime;
            if (lostTimer >= npc.Settings.loseSightTime)
                npc.StateMachine.ChangeState(murat.Socialize);
        }
    }
}
