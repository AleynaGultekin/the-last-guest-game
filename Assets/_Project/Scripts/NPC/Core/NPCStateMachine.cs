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
    }
}
