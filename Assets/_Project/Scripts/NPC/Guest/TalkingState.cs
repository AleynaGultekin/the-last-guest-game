namespace TheLastGuest.NPC
{
    // Konuk: grubun ortasına dönük sohbet eder (S6-2'de ses ve replikler eklenecek).
    // Oyuncu approachDistance içine girerse → PlayerApproaching.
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
        }

        public override void Tick()
        {
            if (guest.Group == null) return;

            // Herkes grubun ortasına bakarsa birbirlerine dönük görünürler
            npc.FaceTowards(guest.Group.Center);

            if (guest.Group.PlayerDistance <= guest.Group.ApproachDistance)
                npc.StateMachine.ChangeState(guest.Approaching);
        }
    }
}