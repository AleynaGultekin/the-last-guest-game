using UnityEngine;

namespace TheLastGuest.NPC
{
    public class IdleState : NPCState
    {
        private float timer;

        public IdleState(NPCController npc) : base(npc) { }

        public override string Name => "Idle";

        public override void Enter()
        {
            npc.Agent.ResetPath();   // Olduğu yerde dur
            timer = Random.Range(npc.Settings.idleMinTime, npc.Settings.idleMaxTime);
        }

        public override void Tick()
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
                npc.StateMachine.ChangeState(npc.Wander);
        }
    }
}
