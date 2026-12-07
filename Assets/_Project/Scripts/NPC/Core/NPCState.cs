namespace TheLastGuest.NPC
{
    // Tüm durumların temel sınıfı. Her durum Enter/Tick/Exit'i istediği kadar ezer.
    public abstract class NPCState
    {
        protected readonly NPCController npc;

        protected NPCState(NPCController npc)
        {
            this.npc = npc;
        }

        public abstract string Name { get; }

        public virtual void Enter() { }   // Duruma girerken bir kez
        public virtual void Tick() { }    // Her frame
        public virtual void Exit() { }    // Durumdan çıkarken bir kez
    }
}
