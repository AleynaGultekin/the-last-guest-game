using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TheLastGuest.Interaction;
using Object = UnityEngine.Object;

namespace TheLastGuest.EditorTools
{
    // Kapı modellerini Mansion sahnesindeki kapılara giydirir, bahçe kapısını ve çiti kurar.
    // Menü: The Last Guest > Kapıları Yerleştir
    // Tekrar çalıştırmak güvenlidir: tüm konumlar ve duvar ölçüleri her seferinde baştan hesaplanır.
    //
    // Kapı mantığı değişmez: Door bileşeni (menteşe) ve DoorPanel'in collider'ı aynen çalışır.
    // DoorPanel'in gri kutusu gizlenir, yerine modelin kanadı menteşeye bağlanır. Kasa duvarın iki yüzüne konur.
    // Çift kanatlı kapılarda ikinci kanat için "<kapı>_R" adlı ikinci bir Door oluşturulur (kilit ayarları kopyalanır).
    public static class DoorSetup
    {
        private const string ModelRoot = "Assets/_Project/Art/Models/Doors";
        private const string MaterialRoot = "Assets/_Project/Art/Materials/Doors";
        private const string GlassMaterial = "Assets/_Project/M_Glass.mat";
        private const int EnvironmentLayer = 9;
        private const float WallHalf = 0.15f;   // duvarların hepsi 0,3 m kalınlıkta

        private class Spec
        {
            public string door;        // sahnedeki Door objesinin adı
            public string model;       // Art/Models/Doors/<model>/<model>.fbx
            public Vector3 center;     // açıklığın zemindeki orta noktası
            public float yaw;          // Door objesinin Y açısı (0: kanat +X yönünde uzanır)
            public float height;       // kanadın hedef yüksekliği (m); model buna göre orantılı ölçeklenir
            public float leafWidth;    // > 0 ise tek kanadın hedef genişliği (yükseklikten bağımsız)
            public bool frame = true;  // kasa konsun mu
            public bool doubleLeaf;    // tek kanatlı modelden iki kanat yap
            public string texFrom, texTo;  // doku değişimi (örn. lion_ -> lionwhite_)
            public Func<float, float, WallBox[]> walls;  // (kanat genişliği, kanat yüksekliği) -> duvar kutuları
        }

        private struct WallBox
        {
            public string name; public Vector3 min, max;
            public WallBox(string n, Vector3 a, Vector3 b) { name = n; min = a; max = b; }
        }

        private static WallBox[] W(params WallBox[] w) => w;
        private static WallBox B(string n, Vector3 a, Vector3 b) => new WallBox(n, a, b);
        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static readonly Spec[] Specs =
        {
            // Ana giriş: kemerli camlı çift kanat, açıklık 1,2 m'den kanat genişliğine (~1,6 m) çıkar
            new Spec { door = "Door_Main", model = "Door_Arched", center = V(0, 0, 0), yaw = 0, height = 2.69f,
                walls = (w, h) => W(B("Wall_Front_L_Mid", V(-2.4f, 0, -0.15f), V(-w / 2, 8, 0.15f)),
                                    B("Wall_Front_R_Mid", V(w / 2, 0, -0.15f), V(2.4f, 8, 0.15f)),
                                    B("Wall_Front_Top", V(-w / 2, h, -0.15f), V(w / 2, 8, 0.15f))) },

            // Salon: aslanlı çift kanat, kendi ceviz rengi
            new Spec { door = "Door_LivingRoom", model = "Door_Lion", center = V(-7, 0, 5), yaw = 90, height = 2.51f,
                walls = (w, h) => W(B("Wall_Left_A", V(-7.15f, 0, 0), V(-6.85f, 8, 5 - w / 2)),
                                    B("Wall_Left_B", V(-7.15f, 0, 5 + w / 2), V(-6.85f, 8, 12)),
                                    B("Wall_Left_Top", V(-7.15f, h, 5 - w / 2), V(-6.85f, 8, 5 + w / 2))) },

            // Çalışma odası: aslanlı çift kanat, beyaz; koridor tavanı 3 m olduğu için %94
            new Spec { door = "Door_Study", model = "Door_Lion", center = V(1, 0, 15), yaw = -90, height = 2.36f,
                texFrom = "lion_", texTo = "lionwhite_",
                walls = (w, h) => W(B("CR_Wall_E_A", V(0.85f, 0, 12), V(1.15f, 3, 15 - w / 2)),
                                    B("CR_Wall_E_B", V(0.85f, 0, 15 + w / 2), V(1.15f, 3, 18)),
                                    B("CR_Wall_E_Top", V(0.85f, h, 15 - w / 2), V(1.15f, 3, 15 + w / 2))) },

            // Kütüphane: #2 koyu oymalı
            new Spec { door = "Door_Library", model = "Door_Classic02", center = V(7, 0, 5), yaw = -90, height = 2.40f,
                walls = (w, h) => W(B("Wall_Right_Top", V(6.85f, h, 4.4f), V(7.15f, 8, 5.6f))) },

            // Kış bahçesi: #9 camlı
            new Spec { door = "Door_WinterGarden", model = "Door_Classic09", center = V(-21, 0, 6.6f), yaw = 90, height = 2.40f,
                walls = (w, h) => W(B("LR_Wall_West_Top", V(-21.15f, h, 6), V(-20.85f, 4, 7.2f))) },

            // Personel koridoru (sahanlığın altı, sahanlık 2,6 m'de): #18 biraz küçük
            new Spec { door = "Door_Corridor", model = "Door_Classic18", center = V(0, 0, 12), yaw = 0, height = 2.30f,
                walls = (w, h) => W(B("Wall_Back_Top", V(-0.6f, h, 11.85f), V(0.6f, 3.4f, 12.15f))) },

            // Servis kapısı (mutfak): #17
            new Spec { door = "Door_Service", model = "Door_Classic17", center = V(19, 0, 16.6f), yaw = -90, height = 2.40f,
                walls = (w, h) => W(B("KT_Wall_E_Top", V(18.85f, h, 16), V(19.15f, 3.5f, 17.2f))) },

            // Bodrum: koridor genişliğinde (1,7 m) iki kanatlı #19, kasasız
            new Spec { door = "Door_Basement", model = "Door_Classic19", center = V(0, 0, 18), yaw = 0, height = 2.30f,
                leafWidth = 0.85f, frame = false, doubleLeaf = true,
                walls = (w, h) => W() },
        };

        // Bahçe kapısı: yolun bittiği yerde, güney çitin ortasında
        private static readonly Vector3 GateCenter = new Vector3(0f, 0f, -21.75f);
        private const float GateHeight = 3.4f;

        [MenuItem("The Last Guest/Kapıları Yerleştir")]
        public static void Run()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Mansion")
            {
                EditorUtility.DisplayDialog("Kapılar", "Önce Mansion sahnesini aç.", "Tamam");
                return;
            }

            matCache.Clear();
            GameObject old = GameObject.Find("DoorVisuals");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("DoorVisuals");

            int done = 0;
            foreach (Spec s in Specs)
            {
                try
                {
                    if (Place(s, root.transform)) done++;
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Doors] {s.door}: {e.Message}\n{e.StackTrace}");
                }
            }
            bool gate = PlaceGate(root.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Doors] {done}/{Specs.Length} kapı yerleştirildi, bahçe kapısı: {(gate ? "tamam" : "YOK")}. " +
                      "Şimdi MaterialAutoTiling'de 'Yeniden uygula' ve NavMesh Bake yap.");
        }

        private static bool Place(Spec s, Transform root)
        {
            GameObject hingeGo = GameObject.Find(s.door);
            if (hingeGo == null || !hingeGo.TryGetComponent(out Door door))
            {
                Debug.LogWarning($"[Doors] Sahnede {s.door} (Door bileşeniyle) bulunamadı.");
                return false;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelRoot}/{s.model}/{s.model}.fbx");
            if (prefab == null)
            {
                Debug.LogWarning($"[Doors] Model bulunamadı: {ModelRoot}/{s.model}/{s.model}.fbx");
                return false;
            }

            Transform hinge = hingeGo.transform;
            Transform panel = hinge.Find("DoorPanel");
            if (panel == null) { Debug.LogWarning($"[Doors] {s.door} altında DoorPanel yok."); return false; }

            // Önceki çalıştırmadan kalanları temizle
            for (int i = hinge.childCount - 1; i >= 0; i--)
                if (hinge.GetChild(i) != panel) Object.DestroyImmediate(hinge.GetChild(i).gameObject);
            GameObject oldR = GameObject.Find(s.door + "_R");
            if (oldR != null) Object.DestroyImmediate(oldR);

            // Modeli kapı merkezinde, dönüşsüz kur (ölçüler bu uzayda alınır); sonra yerine taşınır
            var container = new GameObject("Visual_" + s.door).transform;
            container.SetParent(root, false);

            var leaves = new List<Transform>();
            var frames = new List<Transform>();
            int copies = s.doubleLeaf ? 2 : 1;
            for (int c = 0; c < copies; c++)
            {
                Transform wrap = Build(prefab, container, s.height, s.leafWidth, s.model);
                Collect(wrap, leaves, frames);
                if (s.doubleLeaf)
                {
                    // Her kopyanın kanadını açıklığın bir yarısına kaydır, ikinciyi 180° çevir
                    Bounds lb = BoundsOf(LeavesIn(wrap));
                    wrap.position += new Vector3(-lb.size.x / 2f, 0, 0);
                    if (c == 1) wrap.RotateAround(Vector3.zero, Vector3.up, 180f);
                }
            }

            if (!s.frame)
                foreach (Transform f in frames) Object.DestroyImmediate(f.gameObject);
            else
                foreach (Transform f in frames)
                {
                    // Kasa duvarın içinde kalmasın: arka yüzü duvar yüzeyine otursun, aynısı duvarın öbür yüzüne
                    Bounds fb = BoundsOf(new[] { f });
                    f.position += new Vector3(0, 0, WallHalf - fb.min.z + 0.003f);
                    GameObject back = Object.Instantiate(f.gameObject, f.parent);
                    back.name = f.name + "_Back";
                    back.transform.RotateAround(Vector3.zero, Vector3.up, 180f);
                }

            ApplyMaterials(container.gameObject, s);
            SetLayer(container.gameObject, EnvironmentLayer);

            Bounds all = BoundsOf(leaves.ToArray());
            float w = all.size.x, h = all.size.y;

            // Duvar açıklıklarını kanada göre ayarla
            foreach (WallBox wb in s.walls(w, h)) SetBox(wb.name, wb.min, wb.max);

            // Görseli yerine taşı
            float floorY = hinge.position.y;
            Quaternion rot = Quaternion.Euler(0f, s.yaw, 0f);
            container.SetPositionAndRotation(new Vector3(s.center.x, floorY, s.center.z), rot);
            Vector3 right = rot * Vector3.right;

            leaves.Sort((a, b) => Vector3.Dot(BoundsOf(new[] { a }).center, right).CompareTo(Vector3.Dot(BoundsOf(new[] { b }).center, right)));
            Vector3 c0 = new Vector3(s.center.x, floorY, s.center.z);

            // Sol (menteşe) kanat: mevcut Door
            hinge.SetPositionAndRotation(c0 - right * (w / 2f), rot);
            float w0 = leaves.Count > 1 ? BoundsAlong(leaves[0], right) : w;
            FitPanel(panel, w0, h);
            leaves[0].SetParent(hinge, true);

            if (leaves.Count > 1)
            {
                // Sağ kanat: aynı ayarlarla ikinci Door, ters yönde menteşelenir ve aynı tarafa açılır
                GameObject r = Object.Instantiate(hingeGo, hinge.parent);
                r.name = s.door + "_R";
                for (int i = r.transform.childCount - 1; i >= 0; i--)
                    if (r.transform.GetChild(i).name != "DoorPanel") Object.DestroyImmediate(r.transform.GetChild(i).gameObject);
                r.transform.SetPositionAndRotation(c0 + right * (w / 2f), rot * Quaternion.Euler(0f, 180f, 0f));
                var so = new SerializedObject(r.GetComponent<Door>());
                SerializedProperty angle = so.FindProperty("openAngle");
                angle.floatValue = -Mathf.Abs(angle.floatValue);
                so.ApplyModifiedPropertiesWithoutUndo();
                FitPanel(r.transform.Find("DoorPanel"), BoundsAlong(leaves[1], right), h);
                for (int i = 1; i < leaves.Count; i++) leaves[i].SetParent(r.transform, true);
            }

            Debug.Log($"[Doors] {s.door}: {s.model}, kanat {w:F2} x {h:F2} m");
            return true;
        }

        private static bool PlaceGate(Transform root)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelRoot}/Mansion_Gate/Mansion_Gate.fbx");
            if (prefab == null) { Debug.LogWarning("[Doors] Mansion_Gate modeli bulunamadı."); return false; }

            var container = new GameObject("Visual_GardenGate").transform;
            container.SetParent(root, false);
            Transform wrap = Build(prefab, container, GateHeight, 0f, "Mansion_Gate");
            Bounds b = BoundsOf(wrap.GetComponentsInChildren<Renderer>());
            container.position = GateCenter;
            float half = b.size.x / 2f;

            // Çiti kapı genişliği kadar aç: iki parçaya böl
            GameObject hedge = GameObject.Find("GR_Hedge_S");
            if (hedge != null)
            {
                GameObject east = GameObject.Find("GR_Hedge_S_E");
                if (east == null)
                {
                    east = Object.Instantiate(hedge, hedge.transform.parent);
                    east.name = "GR_Hedge_S_E";
                }
                SetBox("GR_Hedge_S", new Vector3(-30f, 0f, -22f), new Vector3(GateCenter.x - half - 0.05f, 2f, -21.5f));
                SetBox("GR_Hedge_S_E", new Vector3(GateCenter.x + half + 0.05f, 0f, -22f), new Vector3(25f, 2f, -21.5f));
            }

            // Çitin üstünden atlanamasın: görünmez duvar
            var block = new GameObject("GR_GateBlocker");
            block.transform.SetParent(container, false);
            block.transform.position = GateCenter + new Vector3(0f, 1.5f, 0f);
            block.AddComponent<BoxCollider>().size = new Vector3(b.size.x, 3f, 0.6f);

            ApplyMaterials(container.gameObject, null);
            SetLayer(container.gameObject, EnvironmentLayer);
            Debug.Log($"[Doors] Bahçe kapısı: {b.size.x:F1} m genişlik, {b.size.y:F1} m yükseklik");
            return true;
        }

        // Modeli bir "Wrap" altında kurar: ince ekseni Z'ye çevirir, kanat yüksekliği targetH olacak şekilde ölçekler,
        // kanadı ortalar (x, z = 0, taban y = 0). leafW > 0 ise genişlik ayrıca bu değere getirilir.
        // Ölçek FBX'in birimine bakılmadan ölçülen boydan hesaplanır (cm/m farkı sorun olmaz).
        private static Transform Build(GameObject prefab, Transform parent, float targetH, float leafW, string model)
        {
            var wrap = new GameObject("Wrap_" + model).transform;
            wrap.SetParent(parent, false);
            // Prefab bağlantısız kopya: kanatlar menteşeye taşınabilsin, kasa kopyalanabilsin
            GameObject go = Object.Instantiate(prefab, wrap);
            go.name = model;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = prefab.transform.localRotation;

            Bounds b = BoundsOf(go.GetComponentsInChildren<Renderer>());
            if (b.size.x < b.size.z) wrap.localRotation = Quaternion.Euler(0f, 90f, 0f);

            var leaves = LeavesIn(wrap);
            Bounds lb = BoundsOf(leaves.Length > 0 ? leaves : wrap.GetComponentsInChildren<Renderer>());
            float s = lb.size.y > 0.0001f ? targetH / lb.size.y : 1f;
            float sx = leafW > 0f && lb.size.x > 0.0001f ? leafW / lb.size.x : s;
            // Y ölçeği dünya Y'sine uygulanır (wrap sadece Y etrafında döner)
            wrap.localScale = new Vector3(sx, s, sx);
            lb = BoundsOf(leaves.Length > 0 ? leaves : wrap.GetComponentsInChildren<Renderer>());
            wrap.position -= new Vector3(lb.center.x, lb.min.y, lb.center.z);
            return wrap;
        }

        private static Renderer[] LeavesIn(Transform t)
        {
            var list = new List<Renderer>();
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
                if (r.transform.name.StartsWith("Leaf")) list.Add(r);
            return list.ToArray();
        }

        private static void Collect(Transform wrap, List<Transform> leaves, List<Transform> frames)
        {
            foreach (Renderer r in wrap.GetComponentsInChildren<Renderer>())
            {
                if (r.transform.name.StartsWith("Leaf")) leaves.Add(r.transform);
                else if (r.transform.name.StartsWith("Frame")) frames.Add(r.transform);
            }
        }

        private static void FitPanel(Transform panel, float w, float h)
        {
            if (panel == null) return;
            panel.localPosition = new Vector3(w / 2f, h / 2f, 0f);
            panel.localScale = new Vector3(w, h, 0.08f);
            if (panel.TryGetComponent(out MeshRenderer mr)) mr.enabled = false;
        }

        private static float BoundsAlong(Transform t, Vector3 axis)
        {
            Bounds b = BoundsOf(new[] { t });
            return Mathf.Abs(Vector3.Dot(b.size, new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z))));
        }

        // Duvar kutusunu dünya koordinatında min-max'a göre ayarlar (duvarlar ölçeklenmiş küplerdir)
        private static void SetBox(string name, Vector3 min, Vector3 max)
        {
            GameObject g = GameObject.Find(name);
            if (g == null) { Debug.LogWarning($"[Doors] Duvar bulunamadı: {name}"); return; }
            Vector3 size = max - min;
            if (size.x <= 0.001f || size.y <= 0.001f || size.z <= 0.001f)
            {
                g.SetActive(false);   // açıklık duvarı tamamen kaplıyor
                return;
            }
            Transform t = g.transform;
            Vector3 ps = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.position = (min + max) / 2f;
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(size.x / ps.x, size.y / ps.y, size.z / ps.z);
            EditorUtility.SetDirty(t);
        }

        private static Bounds BoundsOf(Renderer[] rs)
        {
            if (rs.Length == 0) return new Bounds();
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private static Bounds BoundsOf(IEnumerable<Transform> ts)
        {
            var list = new List<Renderer>();
            foreach (Transform t in ts) list.AddRange(t.GetComponentsInChildren<Renderer>());
            return BoundsOf(list.ToArray());
        }

        private static readonly Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        // FBX'teki her malzeme adı bir doku anahtarıdır: textures/<anahtar>_diff_*.jpg ve <anahtar>_nor_gl_*.jpg
        private static void ApplyMaterials(GameObject go, Spec s)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                string model = FindModelFolder(r);
                Material[] src = r.sharedMaterials;
                var arr = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                    arr[i] = GetMaterial(src[i], model, s) ?? src[i];
                r.sharedMaterials = arr;
            }
        }

        private static string FindModelFolder(Renderer r)
        {
            Transform t = r.transform;
            while (t != null && !t.name.StartsWith("Wrap_")) t = t.parent;
            return t != null ? t.name.Substring(5) : "";
        }

        private static Material GetMaterial(Material original, string model, Spec s)
        {
            if (original == null || string.IsNullOrEmpty(model)) return null;
            string key = original.name.Replace(" (Instance)", "").Trim();
            if (key.ToLowerInvariant().Contains("glass"))
                return AssetDatabase.LoadAssetAtPath<Material>(GlassMaterial);

            string diffKey = key;
            if (s != null && !string.IsNullOrEmpty(s.texFrom) && key.StartsWith(s.texFrom))
                diffKey = s.texTo + key.Substring(s.texFrom.Length);
            if (matCache.TryGetValue(diffKey, out Material cached)) return cached;

            string texDir = $"{ModelRoot}/{model}/textures";
            string diff = FindTex(texDir, diffKey + "_diff_");
            string nor = FindTex(texDir, key + "_nor_gl_");
            if (diff == null) { Debug.LogWarning($"[Doors] Doku yok: {texDir}/{diffKey}_diff_*"); return null; }

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return null;
            Directory.CreateDirectory(MaterialRoot);
            string matPath = $"{MaterialRoot}/M_{diffKey}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(diff));
            mat.SetColor("_BaseColor", Color.white);
            if (nor != null)
            {
                var imp = AssetImporter.GetAtPath(nor) as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.NormalMap)
                {
                    imp.textureType = TextureImporterType.NormalMap;
                    imp.SaveAndReimport();
                }
                mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nor));
                mat.EnableKeyword("_NORMALMAP");
            }
            bool metal = diffKey.Contains("metal") || diffKey.Contains("iron");
            mat.SetFloat("_Metallic", metal ? 0.8f : 0f);
            mat.SetFloat("_Smoothness", metal ? 0.5f : 0.35f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            matCache[diffKey] = mat;
            return mat;
        }

        private static string FindTex(string dir, string prefix)
        {
            if (!AssetDatabase.IsValidFolder(dir)) return null;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(p).StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return p;
            }
            return null;
        }

        private static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayer(t.gameObject, layer);
        }
    }
}
