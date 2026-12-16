namespace TheLastGuest.NPC
{
    // Murat: oyuncu onunla konuşurken durur ve oyuncuya döner.
    // Konuşma bitince → Socialize (bayrak varsa oradan hemen Observe'a geçer).
    public class MuratTalkState : NPCState
    {
        private readonly MuratController murat;

        public MuratTalkState(MuratController murat) : base(murat)
        {
            this.murat = murat;
        }

        public override string Name => "Talk";

        public override void Enter()
        {
            npc.Agent.ResetPath();   // konuşurken yürümez
        }

        public override void Tick()
        {
            if (murat.Player != null)
                npc.FaceTowards(murat.Player.position);

            if (!murat.IsTalkingToPlayer)
                npc.StateMachine.ChangeState(murat.Socialize);
        }
    }
}
