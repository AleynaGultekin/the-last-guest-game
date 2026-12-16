using UnityEngine;

namespace TheLastGuest.NPC
{
    // S7-2: Murat oyuncuyu yasak alanda gördü. Girerken personeli uyarır,
    // sonra yürüyerek mesafeli takip eder (FollowDistance'ta durup bakar).
    // Konuşma başlarsa → Talk. Tehlikeli alan (gizli geçit) → Confront.
    // Oyuncu yasak alandan çıkarsa → Observe. Oyuncuyu loseSightTime boyunca göremezse → Socialize.
    public class MuratFollowState : NPCState
    {
        private const float FollowDistance = 4f;     // oyuncuya bundan fazla yaklaşma
        private const float RepathInterval = 0.3f;   // hedefi saniyede ~3 kez güncelle

        private readonly MuratController murat;
        private float lostTimer;
        private float repathTimer;

        public MuratFollowState(MuratController murat) : base(murat)
        {
            this.murat = murat;
        }

        public override string Name => "Follow";

        public override void Enter()
        {
            npc.Agent.speed = npc.Settings.walkSpeed;   // Murat koşmaz, sakin yürür
            lostTimer = 0f;
            repathTimer = 0f;
            murat.WarnStaff(npc.Vision.LastSeenPosition);
        }

        public override void Tick()
        {
            if (murat.IsTalkingToPlayer)
            {
                npc.StateMachine.ChangeState(murat.Talk);
                return;
            }

            if (murat.CheckDangerZones()) return;   // S7-3

            if (!RestrictedArea.PlayerInside)
            {
                npc.StateMachine.ChangeState(murat.Watch);   // yasak alandan çıktı, sadece izle
                return;
            }

            if (npc.CanSeePlayer)
            {
                lostTimer = 0f;
                Vector3 target = npc.Vision.LastSeenPosition;

                // Aradaki yatay mesafe (yükseklik farkını yok say)
                Vector3 toPlayer = target - npc.transform.position;
                toPlayer.y = 0f;

                if (toPlayer.magnitude > FollowDistance)
                {
                    repathTimer -= Time.deltaTime;
                    if (repathTimer <= 0f)
                    {
                        npc.MoveTo(target);
                        repathTimer = RepathInterval;
                    }
                }
                else
                {
                    npc.Agent.ResetPath();   // yeterince yakın: dur ve bak
                    npc.FaceTowards(target);
                }
                return;
            }

            // Göremiyorum: son gördüğüm yere yürümeye devam et, süreyi say
            lostTimer += Time.deltaTime;
            if (lostTimer >= npc.Settings.loseSightTime)
                npc.StateMachine.ChangeState(murat.Socialize);
        }
    }
}
