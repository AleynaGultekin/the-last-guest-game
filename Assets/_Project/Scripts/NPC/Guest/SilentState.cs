namespace TheLastGuest.NPC
{
    // Konuk: sessiz, oyuncuya döner ve bakar.
    // Oyuncu leaveDistance dışına çıkarsa → PlayerLeaving.
    public class SilentState : NPCState
    {
        private readonly GuestController guest;

        public SilentState(GuestController guest) : base(guest)
        {
            this.guest = guest;
        }

        public override string Name => "Silent";

        public override void Tick()
        {
            if (guest.Group == null || guest.Group.Player == null) return;

            npc.FaceTowards(guest.Group.Player.position);

            if (guest.Group.PlayerDistance > guest.Group.LeaveDistance)
                npc.StateMachine.ChangeState(guest.Leaving);
        }
    }
}