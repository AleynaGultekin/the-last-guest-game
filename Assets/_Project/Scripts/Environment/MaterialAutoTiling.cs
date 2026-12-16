using System;
using UnityEngine;

namespace TheLastGuest.World
{
    // Ölçeklenmiş küplerde dokular uzamasın diye her objeye kendi boyuna göre tekrar (tiling) verir.
    // Listede olan bir malzemeyi kullanan her MeshRenderer'a MaterialPropertyBlock ile _BaseMap_ST yazar.
    // Zemin gibi yassı objelerde (en ince eksen Y) X-Z, duvarlarda (uzun kenar, Y) kullanılır.
    // Editörde de çalışır; yeni obje ekleyince bileşende sağ tık > "Yeniden uygula".
    [ExecuteAlways]
    public class MaterialAutoTiling : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public Material material;
            [Tooltip("Dokunun bir kez tekrarlandığı dünya boyu (metre)")]
            public float metersPerTile = 2f;
        }

        [SerializeField] private Entry[] entries = new Entry[0];

        private static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");

        private void OnEnable() => Apply();

        [ContextMenu("Yeniden uygula")]
        public void Apply()
        {
            var block = new MaterialPropertyBlock();
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Entry e = Find(r.sharedMaterial);
                if (e == null || e.metersPerTile <= 0f) continue;

                Vector3 s = r.transform.lossyScale;
                s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                Vector2 size = (s.y <= s.x && s.y <= s.z)
                    ? new Vector2(s.x, s.z)
                    : new Vector2(Mathf.Max(s.x, s.z), s.y);
                Vector2 tiles = size / e.metersPerTile;

                r.GetPropertyBlock(block);
                block.SetVector(BaseMapST, new Vector4(Mathf.Max(tiles.x, 0.25f), Mathf.Max(tiles.y, 0.25f), 0f, 0f));
                r.SetPropertyBlock(block);
            }
        }

        private Entry Find(Material m)
        {
            if (m == null) return null;
            foreach (Entry e in entries)
                if (e != null && e.material == m) return e;
            return null;
        }
    }
}
