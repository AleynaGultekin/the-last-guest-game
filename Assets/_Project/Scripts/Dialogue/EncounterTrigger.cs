using UnityEngine;

namespace TheLastGuest.Dialogue
{
    // Oyuncu alana girince NPC kendiliğinden konuşmaya başlar (örn. Bölüm 3 açılışı: Kemal'in kefaleti).
    // Murat'ın AI'ı da çalışma odasında DialogueManager.Instance.StartEncounter(...) çağırarak aynısını yapabilir.
    [RequireComponent(typeof(Collider))]
    public class EncounterTrigger : MonoBehaviour
    {
        [SerializeField] private DialogueNPC npc;
        [SerializeField] private DialogueEncounter encounter;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (!encounter.startCondition.IsMet()) return;   // completedFlag sayesinde bir kez çalışır

            DialogueManager.Instance.StartEncounter(npc, encounter);
        }
    }
}
