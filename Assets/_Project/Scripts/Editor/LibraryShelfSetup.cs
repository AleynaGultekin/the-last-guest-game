using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastGuest.EditorTools
{
    // Menü: The Last Guest > Kütüphaneyi Kitaplıkla Kapla
    // Kütüphanenin duvarlarını (mutfak geçişinin batı/sol parçası hariç) uç uca kitaplıkla doldurur.
    // Kapı önleri boş bırakılır. Eski LB_Shelf_* kitaplıklarının sadece görüntüsü gizlenir (collider/script kalır).
    // Tekrar basılabilir: önceki kurulum silinip yeniden yapılır.
    public static class LibraryShelfSetup
    {
        private const string Dir = "Assets/_Project/Art/Models/LibraryShelves";
        private const string RootName = "LB_LibraryShelves";
        private const float MaxHeight = 2.6f;

        private struct Model { public GameObject prefab; public float w, d, h; }

        [MenuItem("The Last Guest/Kütüphaneyi Kitaplıkla Kapla")]
        public static void Run()
        {
            GameObject floorGo = GameObject.Find("LB_Floor");
            if (floorGo == null || !floorGo.TryGetComponent(out Renderer floorR)) { Debug.LogWarning("[Kitaplık] LB_Floor bulunamadı."); return; }
            Bounds floor = floorR.bounds;

            GameObject old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;
            GameObject lib = GameObject.Find("Library");
            if (lib != null) root.SetParent(lib.transform, true);

            // Yükseklik: tavana 15 cm kalsın
            float height = MaxHeight;
            GameObject ceil = GameObject.Find("LB_Ceiling");
            if (ceil != null && ceil.TryGetComponent(out Renderer cr)) height = Mathf.Min(MaxHeight, cr.bounds.min.y - floor.max.y - 0.15f);

            var mats = BuildMaterials();
            Model wide = Load("LB_ShelfWide", height, root);
            Model narrow = Load("LB_ShelfNarrow", height, root);
            if (wide.prefab == null || narrow.prefab == null) { Object.DestroyImmediate(root.gameObject); return; }
            float inset = Mathf.Max(wide.d, narrow.d);

            // Eski kitaplıkların görüntüsünü gizle
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.StartsWith("LB_Shelf_"))
                    foreach (Renderer r in t.GetComponentsInChildren<Renderer>()) r.enabled = false;

            // Duvarlar: mutfak geçişinin iki yanındaki kuzey parçalarından batıdakini (sol) atla
            var walls = new List<GameObject>();
            foreach (string n in new[] { "LB_Wall_East", "LB_Wall_South", "Wall_Right_A", "Wall_Right_B" })
            {
                GameObject g = GameObject.Find(n);
                if (g != null) walls.Add(g);
            }
            GameObject na = GameObject.Find("LB_Wall_North_A"), nb = GameObject.Find("LB_Wall_North_B");
            if (na != null && nb != null) walls.Add(Center(na).x > Center(nb).x ? na : nb);
            else if (nb != null) walls.Add(nb);

            // Kapılar: önleri boş kalacak
            var blockers = new List<Bounds>();
            GameObject dv = GameObject.Find("DoorVisuals");
            if (dv != null) foreach (Renderer r in dv.GetComponentsInChildren<Renderer>()) blockers.Add(r.bounds);
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name == "DoorPanel" && t.TryGetComponent(out Collider c)) blockers.Add(c.bounds);

            int placed = 0;
            foreach (GameObject wall in walls)
            {
                if (!wall.TryGetComponent(out Renderer wr)) continue;
                Bounds wb = wr.bounds;
                bool alongX = wb.size.x > wb.size.z;
                int a = alongX ? 0 : 2, n = alongX ? 2 : 0;
                float sign = floor.center[n] > wb.center[n] ? 1f : -1f;
                float face = sign > 0 ? wb.max[n] : wb.min[n];
                if (face < floor.min[n] - 1f || face > floor.max[n] + 1f) continue;   // kütüphaneye bakmıyor

                float lo = Mathf.Max(wb.min[a], floor.min[a] + inset), hi = Mathf.Min(wb.max[a], floor.max[a] - inset);
                if (hi - lo < narrow.w) continue;

                var cuts = new List<Vector2>();
                foreach (Bounds b in blockers)
                {
                    float near = sign > 0 ? b.max[n] - face : face - b.min[n];
                    float far = sign > 0 ? b.min[n] - face : face - b.max[n];
                    if (near < -0.4f || far > 1.2f) continue;
                    if (b.max[a] < lo || b.min[a] > hi) continue;
                    cuts.Add(new Vector2(b.min[a] - 0.15f, b.max[a] + 0.15f));
                }
                cuts.Sort((p, q) => p.x.CompareTo(q.x));

                float cur = lo;
                foreach (Vector2 cut in cuts)
                {
                    placed += Fill(root, cur, Mathf.Min(cut.x, hi), a, n, face, sign, floor.max.y, wide, narrow, mats, wall.layer);
                    cur = Mathf.Max(cur, cut.y);
                }
                placed += Fill(root, cur, hi, a, n, face, sign, floor.max.y, wide, narrow, mats, wall.layer);
            }

            EditorSceneManager.MarkSceneDirty(floorGo.scene);
            EditorSceneManager.SaveScene(floorGo.scene);
            Debug.Log($"[Kitaplık] {placed} kitaplık yerleştirildi (yükseklik {height:0.00} m). Şimdi NavMesh Bake yap.");
        }

        private static int Fill(Transform root, float lo, float hi, int a, int n, float face, float sign, float y,
                                Model wide, Model narrow, Dictionary<string, Material> mats, int layer)
        {
            float len = hi - lo;
            if (len < narrow.w) return 0;
            int nw = Mathf.FloorToInt(len / wide.w);
            int nn = Mathf.FloorToInt((len - nw * wide.w) / narrow.w);
            var list = new List<Model>();
            for (int i = 0; i < nw; i++) list.Add(wide);
            // Daracıklar iki uca dağılsın
            for (int i = 0; i < nn; i++) { if (i % 2 == 0) list.Add(narrow); else list.Insert(0, narrow); }
            float used = 0; foreach (Model m in list) used += m.w;
            float pos = lo + (len - used) / 2f;
            Vector3 normal = Vector3.zero; normal[n] = sign;
            foreach (Model m in list)
            {
                Vector3 p = Vector3.zero;
                p[a] = pos + m.w / 2f;
                p[n] = face + sign * (m.d / 2f + 0.02f);
                p.y = y;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(m.prefab, root);
                go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(normal, Vector3.up));
                go.transform.localScale = Vector3.one * (m.h);
                Dress(go, mats, layer);
                pos += m.w;
            }
            return list.Count;
        }

        private static void Dress(GameObject go, Dictionary<string, Material> mats, int layer)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                Material[] ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                    if (ms[i] != null)
                        foreach (var kv in mats)
                            if (ms[i].name.StartsWith(kv.Key)) { ms[i] = kv.Value; break; }
                r.sharedMaterials = ms;
                r.gameObject.layer = layer;
                if (r.GetComponent<Collider>() == null) r.gameObject.AddComponent<BoxCollider>();
            }
            go.layer = layer;
        }

        // h alanı burada ölçek olarak tutulur
        private static Model Load(string name, float height, Transform tmpParent)
        {
            string path = $"{Dir}/{name}.fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogWarning($"[Kitaplık] Model bulunamadı: {path}"); return default; }
            var tmp = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            tmp.transform.localScale = Vector3.one;
            Renderer[] rs = tmp.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            Object.DestroyImmediate(tmp);
            float s = height / b.size.y;
            return new Model { prefab = prefab, w = b.size.x * s, d = b.size.z * s, h = s };
        }

        private static Dictionary<string, Material> BuildMaterials()
        {
            var result = new Dictionary<string, Material>();
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (string key in new[] { "shelfwide_wood", "shelfwide_books", "shelfnarrow_wood", "shelfnarrow_books" })
            {
                string matPath = $"{Dir}/M_{key}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, matPath); }
                var diff = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/textures/{key}_diff_1k.jpg");
                string norPath = $"{Dir}/textures/{key}_nor_gl_1k.jpg";
                var imp = AssetImporter.GetAtPath(norPath) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
                var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(norPath);
                m.SetTexture("_BaseMap", diff);
                m.SetColor("_BaseColor", Color.white);
                if (nor != null) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
                m.SetFloat("_Smoothness", 0.25f);
                EditorUtility.SetDirty(m);
                result[key] = m;
            }
            return result;
        }

        private static Vector3 Center(GameObject g) => g.TryGetComponent(out Renderer r) ? r.bounds.center : g.transform.position;
    }
}
