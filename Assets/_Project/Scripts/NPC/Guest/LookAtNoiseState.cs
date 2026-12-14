using UnityEngine;

namespace TheLastGuest.NPC
{
    // S6-2a: Konuk sohbet ederken bir ses duydu → birkaç saniye sese doğru bakar, sonra sohbete döner.
    // Oyuncu yaklaşırsa ses önemsizleşir → PlayerApproaching.
    public class LookAtNoiseState : NPCState
    {
        private const float LookTime = 3f;   // sese kaç saniye bakılsın

        private readonly GuestController guest;
        private float timer;

        // Bakılacak nokta. Duruma girmeden önce TalkingState doldurur.
        public Vector3 Target { get; set; }

        public LookAtNoiseState(GuestController guest) : base(guest)
        {
            this.guest = guest;
        }

        public override string Name => "LookAtNoise";

        public override void Enter()
        {
            npc.Agent.ResetPath();
            timer = LookTime;
            Debug.Log($"[{npc.name}] Ses duydu, o tarafa bakıyor → {Target}", npc);
        }

        public override void Tick()
        {
            if (guest.Group == null) return;

            // Öncelik: oyuncu yaklaştıysa sesi bırak
            if (guest.Group.PlayerDistance <= guest.Group.ApproachDistance)
            {
                npc.StateMachine.ChangeState(guest.Approaching);
                return;
            }

            // Bakarken yeni bir ses gelirse: yeni sese dön, süreyi baştan başlat
            if (npc.Hearing != null && npc.Hearing.HasHeardNoise)
            {
                Target = npc.Hearing.LastNoisePosition;
                npc.Hearing.ClearNoise();
                timer = LookTime;
            }

            npc.FaceTowards(Target);

            timer -= Time.deltaTime;
            if (timer <= 0f)
                npc.StateMachine.ChangeState(guest.Talking);
        }
    }
}