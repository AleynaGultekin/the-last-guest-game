using UnityEngine;

namespace TheLastGuest.NPC
{
    // S7-3: Murat oyuncuyu gizli geçitte gördü. Durur ve oyuncuya döner.
    // Oyuncu CatchTime boyunca hem görüşte hem geçitte kalırsa → yakalanır (FO_MuratCaught).
    // Oyuncu görüşten ya da geçitten çıkarsa kurtulur → Observe.
    public class MuratConfrontState : NPCState
    {
        private const float CatchTime = 3f;

        private readonly MuratController murat;
        private float seenTimer;
        private bool caught;   // yakaladıktan sonra tekrar tekrar çağırmasın

        public MuratConfrontState(MuratController murat) : base(murat)
        {
            this.murat = murat;
        }

        public override string Name => "Confront";

        public override void Enter()
        {
            npc.Agent.ResetPath();
            seenTimer = 0f;
            caught = false;
            Debug.Log($"[{npc.name}] Oyuncuyu GİZLİ GEÇİTTE gördü! {CatchTime} sn içinde kaçmazsa yakalanacak", npc);
        }

        public override void Tick()
        {
            if (caught) return;

            if (!npc.CanSeePlayer || !MuratZone.PlayerInSecretPassage)
            {
                Debug.Log($"[{npc.name}] Oyuncu kaçtı ({seenTimer:0.0} sn)", npc);
                npc.StateMachine.ChangeState(murat.Watch);
                return;
            }

            npc.FaceTowards(npc.Vision.LastSeenPosition);

            seenTimer += Time.deltaTime;
            if (seenTimer >= CatchTime)
            {
                caught = true;
                murat.CatchPlayer();
            }
        }
    }
}
