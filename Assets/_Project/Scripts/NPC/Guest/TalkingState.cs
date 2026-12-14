namespace TheLastGuest.NPC
{
    // Konuk: grubun ortasına dönük sohbet eder (S6-2b'de ses ve replikler eklenecek).
    // Oyuncu approachDistance içine girerse → PlayerApproaching.
    // S6-2a: Bir ses duyarsa → LookAtNoise.
    public class TalkingState : NPCState
    {
        private readonly GuestController guest;

        public TalkingState(GuestController guest) : base(guest)
        {
            this.guest = guest;
        }

        public override string Name => "Talking";

        public override void Enter()
        {
            npc.Agent.ResetPath();   // konuşurken yürümez

            // S6-2a: Sessizken duyulan eski sesleri unut, yoksa sohbete döner dönmez eski sese bakar
            if (npc.Hearing != null) npc.Hearing.ClearNoise();
        }

        public override void Tick()
        {
            if (guest.Group == null) return;

            // Herkes grubun ortasına bakarsa birbirlerine dönük görünürler
            npc.FaceTowards(guest.Group.Center);

            // Öncelik 1: oyuncu yaklaştı
            if (guest.Group.PlayerDistance <= guest.Group.ApproachDistance)
            {
                npc.StateMachine.ChangeState(guest.Approaching);
                return;
            }

            // Öncelik 2: bir ses duyuldu
            if (npc.Hearing != null && npc.Hearing.HasHeardNoise)
            {
                guest.LookAtNoise.Target = npc.Hearing.LastNoisePosition;
                npc.Hearing.ClearNoise();
                npc.StateMachine.ChangeState(guest.LookAtNoise);
            }
        }
    }
}