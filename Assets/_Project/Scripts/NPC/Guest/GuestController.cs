using UnityEngine;

namespace TheLastGuest.NPC
{
    // S6: Konuk NPC'si. Bir GuestGroup'un çocuğu olmalı.
    // NPCController'ın her şeyini miras alır (Agent, görüş, duyma, FSM, checkpoint).
    public class GuestController : NPCController
    {
        public GuestGroup Group { get; private set; }

        public TalkingState Talking { get; private set; }
        public PlayerApproachingState Approaching { get; private set; }
        public SilentState Silent { get; private set; }
        public PlayerLeavingState Leaving { get; private set; }
        public LookAtNoiseState LookAtNoise { get; private set; }   // S6-2a

        // S6-2b: Grup sesi bu konuğa bakarak açılır/kısılır
        public bool IsChatting => StateMachine.Current == Talking;

        protected override NPCState CreateStates()
        {
            // Üstteki (ebeveyn) objelerde GuestGroup ara
            Group = GetComponentInParent<GuestGroup>();
            if (Group == null)
                Debug.LogError($"[{name}] GuestGroup bulunamadı! Konuk bir GuestGroup objesinin çocuğu olmalı.", this);

            Talking = new TalkingState(this);
            Approaching = new PlayerApproachingState(this);
            Silent = new SilentState(this);
            Leaving = new PlayerLeavingState(this);
            LookAtNoise = new LookAtNoiseState(this);   // S6-2a
            return Talking;   // Konuklar sohbetle başlar
        }
    }
}