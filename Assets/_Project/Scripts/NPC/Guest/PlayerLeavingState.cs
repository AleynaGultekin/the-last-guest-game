using UnityEngine;

namespace TheLastGuest.NPC
{
    // Konuk: oyuncu uzaklaştı. resumeDelay kadar bekler (hâlâ oyuncuya bakar) → Talking.
    // Oyuncu bu sırada geri gelirse → Silent.
    public class PlayerLeavingState : NPCState
    {
        private readonly GuestController guest;
        private float timer;

        public PlayerLeavingState(GuestController guest) : base(guest)
        {
            this.guest = guest;
        }

        public override string Name => "PlayerLeaving";

        public override void Enter()
        {
            timer = guest.Group != null ? guest.Group.ResumeDelay : 0f;
        }

        public override void Tick()
        {
            if (guest.Group == null) return;

            if (guest.Group.Player != null)
                npc.FaceTowards(guest.Group.Player.position);

            // Geri geldi mi?
            if (guest.Group.PlayerDistance <= guest.Group.ApproachDistance)
            {
                npc.StateMachine.ChangeState(guest.Silent);
                return;
            }

            timer -= Time.deltaTime;
            if (timer <= 0f)
                npc.StateMachine.ChangeState(guest.Talking);
        }
    }
}