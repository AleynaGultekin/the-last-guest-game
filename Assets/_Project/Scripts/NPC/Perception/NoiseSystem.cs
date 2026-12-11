using System;
using UnityEngine;

namespace TheLastGuest.NPC
{
    // Oyundaki bütün gürültülerin geçtiği merkez. Static olduğu için sahnede nesne gerekmez.
    // Örnek: koşan oyuncu Emit(konum, 6f), fırlatılan nesne yere düşünce Emit(konum, 8f).
    public static class NoiseSystem
    {
        // Dinleyenler: (gürültünün konumu, kaç metreden duyulduğu)
        public static event Action<Vector3, float> OnNoise;

        public static void Emit(Vector3 position, float radius)
        {
            if (radius <= 0f) return;
            OnNoise?.Invoke(position, radius);
        }
    }
}