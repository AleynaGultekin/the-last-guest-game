namespace TheLastGuest.NPC
{
    // MonoBehaviour değil, düz bir C# sınıfı. Tek işi: şu anki durumu tutmak ve geçiş yapmak.
    public class NPCStateMachine
    {
        public NPCState Current { get; private set; }
        public event System.Action<NPCState> OnStateChanged;

        public void ChangeState(NPCState next)
        {
            if (next == null || next == Current) return;

            Current?.Exit();
            Current = next;
            Current.Enter();
            OnStateChanged?.Invoke(Current);
        }

        public void Tick()
        {
            Current?.Tick();
        }

        // S4a: YENİ – Checkpoint'te kullanılır. Zaten o durumdaysak bile
        // Exit + Enter yaparak durumu baştan başlatır (sayaçlar sıfırlanır).
        public void Restart(NPCState start)
        {
            Current?.Exit();
            Current = null;          // "Aynı durum" kontrolüne takılmasın diye
            ChangeState(start);
        }
    }
}