using UnityEngine;

namespace TheLastGuest.NPC
{
    // S4e: Bir NPC oyuncuyu görünce "son gördüğüm yer burası" bilgisini
    // alertRadius içindeki diğer NPC'lere iletir.
    // Ne yapılacağına alan NPC kendisi karar verir (NPCController.ReceiveAlert):
    // güvenlik koşar, konuk ve personel şimdilik bir şey yapmaz.
    public static class NPCAlertBroadcaster
    {
        public static int Broadcast(NPCController sender, Vector3 playerPosition)
        {
            float radius = sender.Settings.alertRadius;

            // Sahnedeki tüm NPC'leri bul. Her karede değil, sadece uyarı anında çağrılıyor.
            NPCController[] all = Object.FindObjectsByType<NPCController>(FindObjectsSortMode.None);

            int count = 0;
            foreach (NPCController other in all)
            {
                if (other == sender || !other.isActiveAndEnabled) continue;   // kendime ve kapalı NPC'ye gönderme

                float distance = Vector3.Distance(sender.transform.position, other.transform.position);
                if (distance > radius) continue;                               // çok uzak, duymaz

                other.ReceiveAlert(playerPosition, sender);
                count++;
            }

            Debug.Log($"[{sender.name}] Uyarı yaydı ({radius} m) → {count} NPC'ye ulaştı", sender);
            return count;
        }
    }
}