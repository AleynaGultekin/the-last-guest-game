using UnityEngine;

namespace TheLastGuest.NPC
{
    // Oyuncuyu gördü: durur, ona döner. Bir süre göremezse Wander'a döner.
    public class ObserveState : NPCState
    {
        private float lostTimer;

        public ObserveState(NPCController npc) : base(npc) { }

        public override string Name => "Observe";

        public override void Enter()
        {
            npc.Agent.ResetPath();   // Yürümeyi bırak
            lostTimer = 0f;
        }

        public override void Tick()
        {
            if (npc.CanSeePlayer)
            {
                lostTimer = 0f;
                FaceTowards(npc.Vision.LastSeenPosition);
                return;
            }

            lostTimer += Time.deltaTime;
            if (lostTimer >= npc.Settings.loseSightTime)
                npc.StateMachine.ChangeState(npc.Wander);
        }

        private void FaceTowards(Vector3 point)
        {
            Vector3 direction = point - npc.transform.position;
            direction.y = 0f;                          // Sadece sağa-sola dön, yukarı-aşağı eğilme
            if (direction.sqrMagnitude < 0.01f) return;

            Quaternion lookRotation = Quaternion.LookRotation(direction);
            npc.transform.rotation = Quaternion.Slerp(npc.transform.rotation, lookRotation,
                                                      npc.Settings.turnSpeed * Time.deltaTime);
        }
    }
}