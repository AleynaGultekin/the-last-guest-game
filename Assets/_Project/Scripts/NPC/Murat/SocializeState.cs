using UnityEngine;

namespace TheLastGuest.NPC
{
    // Murat: salondaki noktalar arasında rastgele yürür, her noktada biraz bekler.
    // Konuşma başlarsa → Talk. Tehlikeli alan (gizli geçit) → Confront.
    // Bayrak varsa ve oyuncuyu görürse → Observe.
    public class SocializeState : NPCState
    {
        private readonly MuratController murat;
        private int pointIndex = -1;
        private float waitTimer;
        private bool waiting;

        public SocializeState(MuratController murat) : base(murat)
        {
            this.murat = murat;
        }

        public override string Name => "Socialize";

        public override void Enter()
        {
            npc.Agent.ResetPath();
            StartWaiting();   // önce biraz bekle, sonra yürümeye başla
        }

        public override void Tick()
        {
            if (murat.IsTalkingToPlayer)
            {
                npc.StateMachine.ChangeState(murat.Talk);
                return;
            }

            if (murat.CheckDangerZones()) return;   // S7-3

            if (murat.IsWatching && npc.CanSeePlayer)
            {
                npc.StateMachine.ChangeState(murat.Watch);
                return;
            }

            Transform[] points = murat.SocializePoints;
            if (points == null || points.Length == 0) return;   // nokta yoksa yerinde durur

            if (waiting)
            {
                waitTimer -= Time.deltaTime;
                if (waitTimer <= 0f)
                {
                    GoToNextPoint(points);
                    waiting = false;
                }
                return;
            }

            if (npc.HasReachedDestination())
                StartWaiting();
        }

        private void StartWaiting()
        {
            waiting = true;
            waitTimer = Random.Range(npc.Settings.idleMinTime, npc.Settings.idleMaxTime);
        }

        private void GoToNextPoint(Transform[] points)
        {
            // Rastgele bir nokta seç, ama az önce gittiğinle aynı olmasın
            int next = Random.Range(0, points.Length);
            if (points.Length > 1 && next == pointIndex)
                next = (next + 1) % points.Length;

            pointIndex = next;
            if (points[pointIndex] != null)
                npc.MoveTo(points[pointIndex].position);
        }
    }
}
