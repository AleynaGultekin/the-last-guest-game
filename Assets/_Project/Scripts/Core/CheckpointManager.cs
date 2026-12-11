using UnityEngine;

namespace TheLastGuest.Core
{
    // Son checkpoint'i tutar ve Game Over sonrası "Bölüm başından tekrar"ı yapar:
    // oyuncuyu taşır, IResettable olan her şeyi sıfırlar. Kanıt ve bayraklara dokunmaz.
    public class CheckpointManager : MonoBehaviour
    {
        public static CheckpointManager Instance { get; private set; }

        [SerializeField] private Transform player;
        [Tooltip("CP1..CP4 sırayla. Her birinin Chapter değeri farklı olmalı.")]
        [SerializeField] private Checkpoint[] checkpoints;

        public Checkpoint Current { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void ActivateForChapter(int chapter)
        {
            foreach (Checkpoint cp in checkpoints)
            {
                if (cp != null && cp.Chapter == chapter)
                {
                    Current = cp;
                    Debug.Log($"[Checkpoint] {cp.Id} etkin");
                    return;
                }
            }
        }

        public void RespawnAtCurrent()
        {
            if (Current != null)
            {
                MovePlayer(Current.transform.position, Current.transform.rotation);
            }

            // Sahnedeki tüm IResettable'ları bul ve sıfırla (NPC'ler, alarm...)
            MonoBehaviour[] all = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            foreach (MonoBehaviour behaviour in all)
            {
                if (behaviour is IResettable resettable)
                {
                    resettable.ResetToCheckpoint();
                }
            }
        }

        private void MovePlayer(Vector3 position, Quaternion rotation)
        {
            // CharacterController açıkken transform.position değişikliğini yok sayar, bu yüzden kapatıp açıyoruz
            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            player.SetPositionAndRotation(position, rotation);
            if (controller != null) controller.enabled = true;
        }
    }
}
