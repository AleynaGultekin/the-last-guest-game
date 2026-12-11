using System;
using UnityEngine;

namespace TheLastGuest.NPC
{
    // NPC'nin kulağı: NoiseSystem'deki her gürültüyü dinler,
    // menzildeyse "duydum" der ve sesin konumunu saklar.
    [RequireComponent(typeof(NPCController))]
    public class HearingSensor : MonoBehaviour
    {
        [SerializeField] private bool logNoises = true;
        [SerializeField] private bool showGizmo = true;

        private NPCController npc;

        public bool HasHeardNoise { get; private set; }
        public Vector3 LastNoisePosition { get; private set; }
        public event Action<Vector3> OnHeardNoise;   // S4c'de durumlar bunu dinleyecek

        private void Awake()
        {
            npc = GetComponent<NPCController>();
        }

        // NPC aktifken dinle, kapanınca dinlemeyi bırak (unutursak hata çıkar)
        private void OnEnable()  { NoiseSystem.OnNoise += HandleNoise; }
        private void OnDisable() { NoiseSystem.OnNoise -= HandleNoise; }

        private void HandleNoise(Vector3 position, float radius)
        {
            if (npc.Settings == null) return;

            // Her NPC tipinin kulağı farklı olabilir: 1 = normal, 2 = iki kat iyi duyar
            float hearRadius = radius * npc.Settings.hearingMultiplier;
            float distance = Vector3.Distance(transform.position, position);
            if (distance > hearRadius) return;

            HasHeardNoise = true;
            LastNoisePosition = position;
            if (logNoises) Debug.Log($"[{name}] Gürültü duydu ({distance:0.0} m)", this);
            OnHeardNoise?.Invoke(position);
        }

        public void ClearNoise()
        {
            HasHeardNoise = false;
        }

        private void OnDrawGizmos()
        {
            if (!showGizmo || !HasHeardNoise) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, LastNoisePosition);
            Gizmos.DrawWireSphere(LastNoisePosition, 0.3f);
        }
    }
}