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
            npc.Agent.ResetPath();
            timer = Random.Range(npc.Settings.idleMinTime, npc.Settings.idleMaxTime);
        }

        public override void Tick()
        {
            // S2: YENİ – oyuncuyu görürsem her şeyi bırak, izle
            if (npc.CanSeePlayer)
            {
                npc.StateMachine.ChangeState(npc.Observe);
                return;
            }

            timer -= Time.deltaTime;
            if (timer <= 0f)
                npc.StateMachine.ChangeState(npc.Wander);
        }
    }
}