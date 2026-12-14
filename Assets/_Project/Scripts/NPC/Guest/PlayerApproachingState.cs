using UnityEngine;

namespace TheLastGuest.NPC
{
    // Konuk: oyuncu yaklaştı. Konuşma kesilir (S6-2: ses durur), kısa bir tepki anından sonra → Silent.
    public class PlayerApproachingState : NPCState
    {
        private const float ReactionTime = 0.5f;   // "biri geldi" fark etme anı

        private readonly GuestController guest;
        private float timer;

        public PlayerApproachingState(GuestController guest) : base(guest)
        {
            this.guest = guest;
        }

        public override string Name => "PlayerApproaching";

        public override void Enter()
        {
            timer = ReactionTime;
        }

        public override void Tick()
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
                npc.StateMachine.ChangeState(guest.Silent);
        }
    }
}