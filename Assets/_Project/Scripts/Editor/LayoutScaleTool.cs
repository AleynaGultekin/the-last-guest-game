using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastGuest.EditorTools
{
    // Menü: The Last Guest > Malikaneyi Büyüt
    // Mansion sahnesindeki her objeyi MansionLayout haritasıyla taşır/esnetir (bir kez çalışır).
    // Sonra sırayla: Kapıları Yerleştir, Mobilyaları Yerleştir, MaterialAutoTiling > Yeniden uygula, NavMesh Bake.
    //
    // Kurallar:
    //  - Sadece Transform'u olan grup objelerinin (Hall, Library...) içine inilir; gruplar yerinde kalır.
    //  - Küp ve ProBuilder parçaları (duvar, zemin, tavan, basamak) sınırlarına göre esnetilir.
    //    0,6 m'den ince kenarlar (duvar kalınlığı, çerçeve çıtası) korunur; basamaklar her yönde esner.
    //  - Y ekseninde dönük parçalar (kıvrımlı merdiven) yatayda eşit esneyen bölgedeyse orantılı büyür.
    //  - Sadece BoxCollider'ı olan alanların (tetikleyiciler, bölgeler) boyutu da esnetilir.
    //  - Diğer her şey (NPC, ışık, checkpoint, model) sadece yeni yerine taşınır; ışıkların menzili büyür.
    public static class LayoutScaleTool
    {
        private const float Thin = 0.6f;
        private static readonly HashSet<string> Skip = new HashSet<string> { "DoorVisuals", "Furniture", MansionLayout.MarkerName };

        [MenuItem("The Last Guest/Malikaneyi Büyüt")]
        public static void Run()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Mansion")
            {
                EditorUtility.DisplayDialog("Malikane", "Önce Mansion sahnesini aç.", "Tamam");
                return;
            }
            if (MansionLayout.Applied)
            {
                EditorUtility.DisplayDialog("Malikane", "Malikane zaten büyütülmüş (sahnede " + MansionLayout.MarkerName +
                                            " var). İkinci kez uygulanmaz.", "Tamam");
                return;
            }
            if (!EditorUtility.DisplayDialog("Malikaneyi Büyüt",
                    "Hol, salon ve kış bahçesi 2 kat, kütüphane 1,5 kat büyüyecek; koridor genişleyecek. " +
                    "Geri almak için sahneyi git'ten geri yüklemen gerekir. Devam edilsin mi?", "Büyüt", "Vazgeç"))
                return;

            var targets = new List<Transform>();
            foreach (GameObject root in scene.GetRootGameObjects())
                if (!Skip.Contains(root.name)) Collect(root.transform, targets);

            int scaled = 0;
            foreach (Transform t in targets)
                if (Apply(t)) scaled++;

            var marker = new GameObject(MansionLayout.MarkerName);
            marker.hideFlags = HideFlags.None;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Layout] {targets.Count} obje taşındı, {scaled} tanesi esnetildi. " +
                      "Şimdi: Kapıları Yerleştir > Mobilyaları Yerleştir > MaterialAutoTiling Yeniden uygula > NavMesh Bake.");
        }

        private static bool IsGroup(Transform t) => t.childCount > 0 && t.GetComponents<Component>().Length == 1;

        private static void Collect(Transform t, List<Transform> list)
        {
            if (Skip.Contains(t.name)) return;
            if (IsGroup(t))
            {
                foreach (Transform c in t) Collect(c, list);
                return;
            }
            list.Add(t);
        }

        private static bool IsGeometry(Transform t)
        {
            if (t.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null && mf.sharedMesh.name == "Cube") return true;
            foreach (Component c in t.GetComponents<Component>())
                if (c != null && c.GetType().Name == "ProBuilderMesh") return true;
            return false;
        }

        private static bool PureYaw(Transform t)
        {
            Vector3 e = t.eulerAngles;
            return Mathf.Abs(Mathf.DeltaAngle(e.x, 0f)) < 0.5f && Mathf.Abs(Mathf.DeltaAngle(e.z, 0f)) < 0.5f;
        }

        private static bool AxisAligned(Transform t)
        {
            if (!PureYaw(t)) return false;
            float y = t.eulerAngles.y;
            return Mathf.Abs(Mathf.DeltaAngle(y, Mathf.Round(y / 90f) * 90f)) < 0.5f;
        }

        private static bool Swapped(Transform t) => Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y, 90f)) < 1f ||
                                                     Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y, 270f)) < 1f;

        // Döndürür: obje esnetildi mi
        private static bool Apply(Transform t)
        {
            Vector3 p = t.position;
            bool isStep = t.name.Contains("Step");

            if (t.TryGetComponent(out Light light) && (light.type == LightType.Point || light.type == LightType.Spot))
                light.range *= (MansionLayout.FactorX(p.x) + MansionLayout.FactorZ(p.z)) / 2f;

            if (IsGeometry(t))
            {
                Bounds b = WorldBounds(t);
                if (AxisAligned(t))
                {
                    MapBox(b, isStep, out Vector3 nc, out float rx, out float rz);
                    Vector3 ls = t.localScale;
                    if (Swapped(t)) { ls.x *= rz; ls.z *= rx; } else { ls.x *= rx; ls.z *= rz; }
                    t.localScale = ls;
                    t.position = new Vector3(nc.x + (p.x - b.center.x) * rx, p.y, nc.z + (p.z - b.center.z) * rz);
                    return rx != 1f || rz != 1f;
                }
                float fx = MansionLayout.FactorX(p.x), fz = MansionLayout.FactorZ(p.z);
                t.position = MapPoint(p);
                bool big = Mathf.Max(b.size.x, b.size.z) > 1f;
                if (PureYaw(t) && Mathf.Abs(fx - fz) < 0.02f && fx > 1.001f && (isStep || big))
                {
                    Vector3 ls = t.localScale;
                    ls.x *= fx; ls.z *= fx;
                    t.localScale = ls;
                    return true;
                }
                return false;
            }

            // Sadece kutu collider'ı olan alanlar (tetikleyiciler, yasak bölgeler, saklanma alanları)
            if (!t.TryGetComponent(out Renderer _) && t.TryGetComponent(out BoxCollider box) && AxisAligned(t))
            {
                Bounds b = box.bounds;
                if (b.size == Vector3.zero) b = new Bounds(t.TransformPoint(box.center), Vector3.Scale(box.size, Abs(t.lossyScale)));
                MapBox(b, false, out Vector3 nc, out float rx, out float rz);
                Vector3 s = box.size, c = box.center;
                if (Swapped(t)) { s.x *= rz; s.z *= rx; c.x *= rz; c.z *= rx; } else { s.x *= rx; s.z *= rz; c.x *= rx; c.z *= rz; }
                box.size = s;
                box.center = c;
                t.position = new Vector3(nc.x + (p.x - b.center.x) * rx, p.y, nc.z + (p.z - b.center.z) * rz);
                return true;
            }

            t.position = MapPoint(p);
            return false;
        }

        private static Vector3 MapPoint(Vector3 p) => new Vector3(MansionLayout.RawX(p.x), p.y, MansionLayout.RawZ(p.z));

        // Kutuyu haritalar. İnce kenar korunur (merkezi taşınır), kalın kenar uçlarından esner.
        private static void MapBox(Bounds b, bool always, out Vector3 center, out float rx, out float rz)
        {
            float cx, cz;
            if (!always && b.size.x < Thin) { cx = MansionLayout.RawX(b.center.x); rx = 1f; }
            else
            {
                float a = MansionLayout.RawX(b.min.x), c = MansionLayout.RawX(b.max.x);
                cx = (a + c) / 2f; rx = b.size.x > 0.0001f ? (c - a) / b.size.x : 1f;
            }
            if (!always && b.size.z < Thin) { cz = MansionLayout.RawZ(b.center.z); rz = 1f; }
            else
            {
                float a = MansionLayout.RawZ(b.min.z), c = MansionLayout.RawZ(b.max.z);
                cz = (a + c) / 2f; rz = b.size.z > 0.0001f ? (c - a) / b.size.z : 1f;
            }
            center = new Vector3(cx, b.center.y, cz);
        }

        private static Bounds WorldBounds(Transform t)
        {
            if (t.TryGetComponent(out Renderer r) && r.bounds.size != Vector3.zero) return r.bounds;
            // Kapalı objede renderer sınırı sıfır gelir: küpün ölçeğinden hesapla
            return new Bounds(t.position, Abs(t.rotation * t.lossyScale));
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
}
