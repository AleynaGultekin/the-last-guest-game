using UnityEngine;

namespace TheLastGuest.NPC
{
    // Personel NPC'si (garson, hizmetli). NPCController'ın her şeyini miras alır
    // (Agent, görüş, duyma, FSM, checkpoint) ve sadece kendi durumlarını kurar.
    public class StaffController : NPCController
    {
        [Tooltip("Sırayla dolaşılacak noktalar. Sahnede atanır (Mansion'da Aleyna).")]
        [SerializeField] private Transform[] patrolPoints;

        public Transform[] PatrolPoints => patrolPoints;

        public PatrolState Patrol { get; private set; }
        public InvestigateState Investigate { get; private set; }

        protected override NPCState CreateStates()
        {
            Patrol = new PatrolState(this);
            Investigate = new InvestigateState(this);
            return Patrol;   // Personel devriyeyle başlar
        }
    }
}