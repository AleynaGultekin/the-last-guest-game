using UnityEngine;
using UnityEngine.InputSystem;
using TheLastGuest.Core;

namespace TheLastGuest.Interaction
{
    // Study'deki fener: E ile alınır, sonra oyuncunun elinde yanar (L ile aç/kapa).
    // Fener modelinin üstüne eklenir; modelin bir Collider'ı olmalı ve Layer'ı Interactable olmalı.
    public class LanternPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "E – Feneri al";
        [SerializeField] private string setFlagOnPickup = "hasLantern";

        [Header("Işık")]
        [SerializeField] private Color lightColor = new Color(1f, 0.75f, 0.45f);
        [SerializeField] private float intensity = 2.5f;
        [SerializeField] private float range = 9f;

        [Header("Elde görünüm")]
        [SerializeField] private bool showInHand = true;
        [SerializeField] private Vector3 handOffset = new Vector3(0.28f, -0.35f, 0.55f);   // kameraya göre sağ-alt
        [SerializeField] private float handScale = 0.6f;

        public string GetPromptText() => prompt;

        public void Interact(GameObject interactor)
        {
            Camera cam = Camera.main;
            Transform holder = cam != null ? cam.transform : interactor.transform;

            var held = new GameObject("HeldLantern");
            held.transform.SetParent(holder, false);
            held.transform.localPosition = handOffset;

            // Elde görünen küçük kopya (collider ve bu script olmadan)
            if (showInHand)
            {
                GameObject copy = Instantiate(gameObject, held.transform);
                copy.name = "LanternModel";
                copy.transform.localPosition = Vector3.zero;
                copy.transform.localRotation = Quaternion.identity;
                copy.transform.localScale = transform.lossyScale * handScale;
                foreach (Collider c in copy.GetComponentsInChildren<Collider>()) Destroy(c);
                foreach (LanternPickup p in copy.GetComponentsInChildren<LanternPickup>()) Destroy(p);
                foreach (Renderer r in copy.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var lightGo = new GameObject("LanternLight");
            lightGo.transform.SetParent(held.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = lightColor;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;

            held.AddComponent<LanternToggle>().Init(light);

            if (!string.IsNullOrEmpty(setFlagOnPickup) && StoryFlags.Instance != null)
                StoryFlags.Instance.Set(setFlagOnPickup);

            gameObject.SetActive(false);
        }
    }

    // L tuşuyla feneri aç/kapa
    public class LanternToggle : MonoBehaviour
    {
        private Light lanternLight;
        private Renderer[] renderers;

        public void Init(Light l)
        {
            lanternLight = l;
            renderers = GetComponentsInChildren<Renderer>();
        }

        private void Update()
        {
            if (lanternLight == null || Keyboard.current == null) return;
            if (!Keyboard.current.lKey.wasPressedThisFrame) return;
            bool on = !lanternLight.enabled;
            lanternLight.enabled = on;
            foreach (Renderer r in renderers) if (r != null) r.enabled = on;
        }
    }
}
