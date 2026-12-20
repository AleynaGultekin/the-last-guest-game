using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastGuest.EditorTools
{
    // Poly Haven mobilyalarını Mansion sahnesine yerleştirir.
    // Menü: The Last Guest > Mobilyaları Yerleştir
    // Tekrar çalıştırmak güvenlidir: önce eski "Furniture" objesini siler, sonra baştan kurar.
    // Modeller ters bakıyorsa "Mobilyaları Yerleştir (ters yön)" ile 180° çevrilmiş halini kur.
    public static class FurnitureSetup
    {
        private const string ModelRoot = "Assets/_Project/Art/Models";
        private const string MaterialRoot = "Assets/_Project/Art/Materials/Furniture";
        private const int EnvironmentLayer = 9;

        private enum Anchor { Floor, Ceiling }

        private class Item
        {
            public string name, model;
            public Vector3 pos;      // x, y (zemin ya da tavan yüksekliği), z
            public float rotY;       // modelin önü +Z kabul edilir; 0 = +Z'ye bakar, 180 = -Z, 90 = +X, -90 = -X
            public float height;     // hedef yükseklik (m)
            public Anchor anchor = Anchor.Floor;
            public bool collider = true;
            public bool fab;          // Fab modeli: Art/Models/Fab/<model>/<model>.glb, kendi malzemeleriyle
            public bool longAxisX;    // en uzun yatay kenarı X eksenine çevir
            public float offsetX;     // uzun kenar boyunca kaydırma (kendi uzunluğu cinsinden, 0.5 = yarım boy)
            public float maxDim;      // > 0 ise: en büyük boyutu bu değeri (m) geçerse model küçültülür
        }

        private static Item F(string name, string model, float x, float y, float z, float rotY, float h, bool col = true) =>
            new Item { name = name, model = model, pos = new Vector3(x, y, z), rotY = rotY, height = h, collider = col };

        // Fab GLB: h <= 0 ise modelin kendi (gerçek) boyu korunur.
        // maxDim: modelin en büyük boyutu (en, boy ya da yükseklik) bunu geçerse orantılı küçültülür.
        private static Item Fab(string name, string model, float x, float y, float z, float rotY, float h, bool col = true, bool longX = false, float offX = 0f, float maxDim = 0f) =>
            new Item { name = name, model = model, pos = new Vector3(x, y, z), rotY = rotY, height = h, collider = col, fab = true, longAxisX = longX, offsetX = offX, maxDim = maxDim };

        private static Item Hang(string name, string model, float x, float top, float z, float h) =>
            new Item { name = name, model = model, pos = new Vector3(x, top, z), height = h, anchor = Anchor.Ceiling, collider = false };

        private static readonly Item[] Items =
        {
            // --- Hol (8 m tavan, ortadan çıkan merdiven, yan galeriler)
            Hang("HL_Chandelier_Model", "Chandelier_01", 0f, 7.75f, 5.5f, 2.2f),
            Hang("HL_Chandelier_Gallery_L", "Chandelier_02", -4.6f, 7.75f, 4.5f, 1.0f),
            Hang("HL_Chandelier_Gallery_R", "Chandelier_02", 4.6f, 7.75f, 4.5f, 1.0f),
            F("HL_Console_L", "ClassicConsole_01", -3.5f, 0f, 0.45f, 0f, 0.9f),
            F("HL_Console_R", "ClassicConsole_01", 3.5f, 0f, 0.45f, 0f, 0.9f),
            F("HL_Bust", "marble_bust_01", -3.5f, 0.9f, 0.45f, 0f, 0.5f, false),
            F("HL_ConsoleVase", "antique_ceramic_vase_01", 3.5f, 0.9f, 0.45f, 0f, 0.45f, false),
            F("HL_Mirror_L", "ornate_mirror_01", -6.8f, 1.5f, 2.2f, 90f, 1.3f, false),
            F("HL_Mirror_R", "ornate_mirror_01", 6.8f, 1.5f, 2.2f, -90f, 1.3f, false),
            F("HL_Painting_W", "fancy_picture_frame_01", -6.8f, 1.3f, 7.6f, 90f, 3.3f, false),
            F("HL_Painting_E", "fancy_picture_frame_01", 6.8f, 1.3f, 7.4f, -90f, 3.3f, false),
            F("HL_Painting_W2", "hanging_picture_frame_03", -6.8f, 3.3f, 2.2f, 90f, 1.0f, false),
            F("HL_Painting_E2", "hanging_picture_frame_03", 6.8f, 3.3f, 2.2f, -90f, 1.0f, false),
            F("HL_Painting_Front", "hanging_picture_frame_01", 0f, 4.9f, 0.2f, 0f, 1.6f, false),   // kemerli giriş kapısının üstünde
            F("HL_Painting_Back_R", "fancy_picture_frame_02", 3.2f, 3.9f, 11.8f, 180f, 1.8f, false),
            F("HL_Painting_GalleryW", "fancy_picture_frame_01", -6.8f, 6.0f, 5.0f, 90f, 1.1f, false),
            F("HL_Painting_GalleryE", "fancy_picture_frame_01", 6.8f, 6.0f, 5.0f, -90f, 1.1f, false),
            F("HL_GalleryBust_L", "marble_bust_01", -6.4f, 5.5f, 8.6f, 90f, 0.55f, false),
            F("HL_GalleryBust_R", "marble_bust_01", 6.4f, 5.5f, 8.6f, -90f, 0.55f, false),
            F("HL_Armchair_W", "ArmChair_01", -6.4f, 0f, 1.4f, 45f, 1.0f),
            F("HL_Armchair_W", "ArmChair_01", -6.4f, 0f, 1.4f, 45f, 1.0f),
            F("HL_SideTable_W", "round_wooden_table_01", -6.2f, 0f, 2.5f, 0f, 0.6f),
            F("HL_Armchair_E", "ArmChair_01", 6.4f, 0f, 1.4f, -45f, 1.0f),
            F("HL_SideTable_E", "round_wooden_table_01", 6.2f, 0f, 2.5f, 0f, 0.6f),
            F("HL_Painting_W3", "hanging_picture_frame_01", -6.8f, 3.0f, 10.4f, 90f, 1.2f, false),
            F("HL_Painting_E3", "hanging_picture_frame_01", 6.8f, 3.0f, 10.4f, -90f, 1.2f, false),
            F("HL_Painting_Landing", "fancy_picture_frame_01", -2.5f, 4.6f, 11.8f, 180f, 1.4f, false),

            // --- Salon
            Hang("LR_Chandelier_Model", "Chandelier_02", -14f, 3.95f, 6f, 1.0f),
            Fab("LR_Fireplace", "Fireplace", -14f, 0f, 0.6f, 0f, 1.4f),
            F("LR_Sofa", "Sofa_01", -14f, 0f, 3.7f, 180f, 0.75f),
            F("LR_Armchair_W", "ArmChair_01", -16.3f, 0f, 2.3f, 90f, 1.0f),
            F("LR_Armchair_E", "ArmChair_01", -11.7f, 0f, 2.3f, -90f, 1.0f),
            F("LR_CoffeeTable", "gothic_coffee_table", -14f, 0f, 2.3f, 0f, 0.5f),
            F("LR_GrandfatherClock", "vintage_grandfather_clock_01", -14f, 0f, 11.55f, 180f, 2.2f, false),
            // Salon köşe oturma alanı (kuzeybatı)
            F("LR_Corner_Sofa_N", "Sofa_01", -18.6f, 0f, 11.45f, 180f, 0.75f),
            F("LR_Corner_Sofa_W", "Sofa_01", -20.45f, 0f, 9.2f, 90f, 0.75f),
            F("LR_Corner_Table", "gothic_coffee_table", -18.6f, 0f, 9.4f, 0f, 0.45f),
            F("LR_Corner_Armchair", "ArmChair_01", -16.5f, 0f, 9.4f, -90f, 1.0f),
            F("LR_Corner_Painting", "fancy_picture_frame_01", -18.6f, 1.55f, 11.83f, 180f, 0.9f, false),
            F("LR_Painting_S", "fancy_picture_frame_02", -18f, 1.3f, 0.17f, 0f, 1.3f, false),
            Fab("LR_Piano", "Piano", -19.9f, 0f, 1.3f, 90f, 1.3f),

            // --- Yemek odası (salonun kuzeyi)
            Hang("DN_Chandelier_1", "Chandelier_02", -15.5f, 3.95f, 16f, 0.9f),
            Hang("DN_Chandelier_2", "Chandelier_02", -12.5f, 3.95f, 16f, 0.9f),
            // İki colonial masa uç uca, uzun kenar X boyunca (kendi gerçek boyunda)
            Fab("DN_Table_1", "ColonialTable", -14f, 0f, 16f, 0f, 0f, true, true, -0.5f, 2.6f),
            Fab("DN_Table_2", "ColonialTable", -14f, 0f, 16f, 0f, 0f, true, true, 0.5f, 2.6f),
            Fab("DN_Chair_S1", "victorian_chair", -15.7f, 0f, 14.95f, 0f, 1.05f),
            Fab("DN_Chair_S2", "victorian_chair", -14.85f, 0f, 14.95f, 0f, 1.05f),
            Fab("DN_Chair_S3", "victorian_chair", -14.0f, 0f, 14.95f, 0f, 1.05f),
            Fab("DN_Chair_S4", "victorian_chair", -13.15f, 0f, 14.95f, 0f, 1.05f),
            Fab("DN_Chair_S5", "victorian_chair", -12.3f, 0f, 14.95f, 0f, 1.05f),
            Fab("DN_Chair_N1", "victorian_chair", -15.7f, 0f, 17.05f, 180f, 1.05f),
            Fab("DN_Chair_N2", "victorian_chair", -14.85f, 0f, 17.05f, 180f, 1.05f),
            Fab("DN_Chair_N3", "victorian_chair", -14.0f, 0f, 17.05f, 180f, 1.05f),
            Fab("DN_Chair_N4", "victorian_chair", -13.15f, 0f, 17.05f, 180f, 1.05f),
            Fab("DN_Chair_N5", "victorian_chair", -12.3f, 0f, 17.05f, 180f, 1.05f),
            Fab("DN_Chair_W", "victorian_chair", -16.85f, 0f, 16f, 90f, 1.05f),
            Fab("DN_Chair_E", "victorian_chair", -11.15f, 0f, 16f, -90f, 1.05f),
            F("DN_Sideboard", "ClassicConsole_01", -14f, 0f, 19.55f, 180f, 0.95f),
            F("DN_SideboardVase", "antique_ceramic_vase_01", -14f, 0.95f, 19.55f, 0f, 0.45f, false),
            F("DN_Painting_1", "hanging_picture_frame_03", -17.5f, 1.4f, 19.83f, 180f, 1.0f, false),
            F("DN_Painting_2", "hanging_picture_frame_03", -10.5f, 1.4f, 19.83f, 180f, 1.0f, false),
            F("DN_Painting_W", "fancy_picture_frame_01", -20.83f, 1.5f, 16f, 90f, 0.9f, false),

            // --- Kütüphane
            Hang("LB_Chandelier_Model", "Chandelier_01", 13f, 4.95f, 6f, 1.0f),
            F("LB_Shelf_Photo", "wooden_bookshelf_worn", 18.56f, 0f, 3f, -90f, 2.06f),
            F("LB_Shelf_Archive", "wooden_bookshelf_worn", 18.56f, 0f, 8.5f, -90f, 2.06f),
            F("LB_Shelf_Old", "wooden_bookshelf_worn", 10f, 0f, 11.56f, 180f, 2.06f),
            F("LB_Shelf_N2", "wooden_bookshelf_worn", 17.2f, 0f, 11.56f, 180f, 2.06f),
            F("LB_Shelf_S1", "wooden_bookshelf_worn", 12f, 0f, 0.44f, 0f, 2.06f),
            F("LB_Shelf_S2", "wooden_bookshelf_worn", 14.5f, 0f, 0.44f, 0f, 2.06f),
            F("LB_Shelf_S3", "wooden_bookshelf_worn", 17f, 0f, 0.44f, 0f, 2.06f),
            F("LB_Shelf_W1", "wooden_bookshelf_worn", 7.44f, 0f, 2f, 90f, 2.06f),
            F("LB_Shelf_W2", "wooden_bookshelf_worn", 7.44f, 0f, 9f, 90f, 2.06f),
            F("LB_BaranChair", "ArmChair_01", 9.5f, 0f, 0.95f, 0f, 1.0f),
            F("LB_ReadingChair", "ArmChair_01", 12.4f, 0f, 5.6f, 90f, 1.0f),
            F("LB_SideTable", "WoodenTable_02", 13.3f, 0f, 6.3f, 0f, 0.55f),

            // --- Çalışma odası
            F("SD_Shelf", "wooden_bookshelf_worn", 8.56f, 0f, 15.5f, -90f, 2.06f),
            F("SD_Chair", "dining_chair_02", 5f, 0f, 18.3f, 180f, 0.97f),
            Fab("SD_BankerLamp", "BankerLamp", 5.75f, 0.8f, 17.65f, 180f, 0f, false, false, 0f, 0.5f),
            Fab("SD_AntiqueSet", "AntiqueTableSet", 2.3f, 0f, 17.6f, 90f, 1.45f, true, false, 0f, 2.5f),

            // --- Mutfak

            // --- Bahçe lambaları (giriş ve yürüme yolu)
            Fab("EX_GardenLamp_Door_L", "GardenLamp", -2.6f, 0f, -1.3f, 0f, 2.4f),
            Fab("EX_GardenLamp_Door_R", "GardenLamp", 2.6f, 0f, -1.3f, 0f, 2.4f),
            Fab("EX_GardenLamp_01", "GardenLamp", -1.8f, 0f, -2.5f, 90f, 2.4f),
            Fab("EX_GardenLamp_02", "GardenLamp", 1.8f, 0f, -2.5f, -90f, 2.4f),
            Fab("EX_GardenLamp_03", "GardenLamp", -1.8f, 0f, -6f, 90f, 2.4f),
            Fab("EX_GardenLamp_04", "GardenLamp", 1.8f, 0f, -6f, -90f, 2.4f),
            Fab("EX_GardenLamp_05", "GardenLamp", -1.8f, 0f, -9.5f, 90f, 2.4f),
            Fab("EX_GardenLamp_06", "GardenLamp", 1.8f, 0f, -9.5f, -90f, 2.4f),
            Fab("EX_GardenLamp_07", "GardenLamp", -1.8f, 0f, -13f, 90f, 2.4f),
            Fab("EX_GardenLamp_08", "GardenLamp", 1.8f, 0f, -13f, -90f, 2.4f),
            Fab("EX_GardenLamp_09", "GardenLamp", -1.8f, 0f, -16.5f, 90f, 2.4f),
            Fab("EX_GardenLamp_10", "GardenLamp", 1.8f, 0f, -16.5f, -90f, 2.4f),
            Fab("EX_GardenLamp_11", "GardenLamp", -1.8f, 0f, -20f, 90f, 2.4f),
            Fab("EX_GardenLamp_12", "GardenLamp", 1.8f, 0f, -20f, -90f, 2.4f),
            Fab("EX_GardenLamp_Service_L", "GardenLamp", 19.9f, 0f, 15.4f, -90f, 2.4f),
            Fab("EX_GardenLamp_Service_R", "GardenLamp", 19.9f, 0f, 17.8f, -90f, 2.4f),
            Fab("EX_GardenLamp_WG_L", "GardenLamp", -21.6f, 0f, 5.6f, 90f, 2.4f),
            Fab("EX_GardenLamp_WG_R", "GardenLamp", -21.6f, 0f, 7.6f, 90f, 2.4f),

            // --- Mahzen ve gizli oda
            F("BS_WineBarrel_1", "wine_barrel_01", 1f, -3f, 31f, 0f, 0.87f),
            F("BS_WineBarrel_2", "wine_barrel_01", -3.5f, -3f, 25.5f, 0f, 0.87f),
            F("BS_WineBarrel_3", "wine_barrel_01", 3.2f, -3f, 31.1f, 0f, 0.87f),
            F("BS_WineBarrel_4", "wine_barrel_01", -4.6f, -3f, 31.1f, 0f, 0.87f),
            F("BS_Crate_1", "wooden_crate_01", -3f, -3f, 27.6f, 0f, 0.35f),
            F("SR_Crate_1", "wooden_crate_01", 5f, -3f, 28.3f, 180f, 0.35f),
        };

        // Modeli gelen küplerin sadece görüntüsü kapatılır, çarpışma ve kanıt konumları aynen kalır.
        private static readonly string[] HiddenPlaceholders =
        {
            "LB_PhotoCabinet", "LB_ArchiveCabinet", "LB_OldBookshelf", "SD_Bookshelf",
            "Baran_Seat", "BS_Barrel_1", "BS_Barrel_2", "PendulumClock",
        };

        [MenuItem("The Last Guest/Mobilyaları Yerleştir")]
        public static void Place() => Run(0f);

        [MenuItem("The Last Guest/Mobilyaları Yerleştir (ters yön)")]
        public static void PlaceFlipped() => Run(180f);

        private static void Run(float extraRot)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Mansion")
            {
                EditorUtility.DisplayDialog("Mobilyalar", "Önce Mansion sahnesini aç.", "Tamam");
                return;
            }

            var mats = new Dictionary<string, Material>();
            cache.Clear();
            GameObject old = GameObject.Find("Furniture");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("Furniture");

            int placed = 0, gardenLamps = 0;
            foreach (Item it in Items)
            {
                string path = it.fab ? $"{ModelRoot}/Fab/{it.model}/{it.model}.glb" : $"{ModelRoot}/{it.model}/{it.model}.fbx";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null && it.fab)
                    foreach (string g in AssetDatabase.FindAssets("t:GameObject", new[] { $"{ModelRoot}/Fab/{it.model}" }))
                    { prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)); if (prefab != null) break; }
                if (prefab == null) { Debug.LogWarning($"[Furniture] Model bulunamadı: {path}"); continue; }

                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                if (go == null) go = Object.Instantiate(prefab, root.transform);
                go.name = it.name;
                go.transform.rotation = Quaternion.Euler(0f, it.rotY + extraRot, 0f) * prefab.transform.rotation;

                var renderers = go.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) { Debug.LogWarning($"[Furniture] {it.model} içinde mesh yok."); continue; }
                if (!it.fab)
                {
                    Dictionary<string, Material> modelMats = BuildMaterials(it.model);
                    foreach (Renderer r in renderers)
                    {
                        Material[] src = r.sharedMaterials;
                        var arr = new Material[src.Length];
                        for (int i = 0; i < arr.Length; i++) arr[i] = PickMaterial(src[i], it.model, modelMats);
                        r.sharedMaterials = arr;
                    }
                }

                Bounds b = WorldBounds(renderers);
                if (it.longAxisX && b.size.z > b.size.x)
                {
                    go.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * go.transform.rotation;
                    b = WorldBounds(renderers);
                }
                if (it.fab) Debug.Log($"[Furniture] {it.name}: modelin kendi boyutu {b.size.x:F2} x {b.size.y:F2} x {b.size.z:F2} m");
                if (it.height > 0f && b.size.y > 0.0001f) go.transform.localScale *= it.height / b.size.y;
                b = WorldBounds(renderers);
                float biggest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (it.maxDim > 0f && biggest > it.maxDim)
                {
                    go.transform.localScale *= it.maxDim / biggest;
                    b = WorldBounds(renderers);
                }
                Vector3 target = MansionLayout.Map(it.pos);   // malikane büyütüldüyse yeni yerine
                if (it.offsetX != 0f) target.x += it.offsetX * b.size.x;

                float y = it.anchor == Anchor.Ceiling ? target.y - b.max.y : target.y - b.min.y;
                go.transform.position += new Vector3(target.x - b.center.x, y, target.z - b.center.z);
                if (it.model == "GardenLamp") gardenLamps++;
                SetLayer(go, EnvironmentLayer);

                if (it.collider)
                {
                    b = WorldBounds(renderers);
                    var col = new GameObject(it.name + "_Collider");
                    col.transform.SetParent(root.transform, false);
                    col.transform.position = b.center;
                    col.layer = EnvironmentLayer;
                    col.AddComponent<BoxCollider>().size = b.size;
                }
                placed++;
            }

            foreach (string n in HiddenPlaceholders)
            {
                GameObject p = GameObject.Find(n);
                if (p != null && p.TryGetComponent(out MeshRenderer mr)) mr.enabled = false;
            }

            // Bahçe lambaları geldiyse eski alçak fenerlerin görüntüsünü kapat, ışıklarını lamba başı yüksekliğine al.
            if (gardenLamps > 0)
                for (int i = 1; i <= 12; i++)
                {
                    string n = $"EX_Bollard_{i:00}";
                    foreach (string part in new[] { n, n + "_Glow" })
                    {
                        GameObject g = GameObject.Find(part);
                        if (g != null && g.TryGetComponent(out MeshRenderer r)) r.enabled = false;
                    }
                    GameObject l = GameObject.Find(n + "_Light");
                    if (l != null) l.transform.position = new Vector3(l.transform.position.x, 2.1f, l.transform.position.z);
                }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Furniture] {placed}/{Items.Length} mobilya yerleştirildi. NavMesh'i yeniden bake etmeyi unutma.");
        }

        // Her "<ad>_diff_1k" dokusu için bir malzeme kurar: anahtar <ad> (küçük harf).
        private static Dictionary<string, Material> BuildMaterials(string model)
        {
            if (cache.TryGetValue(model, out var found)) return found;
            var result = new Dictionary<string, Material>();
            cache[model] = result;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) { Debug.LogWarning("[Furniture] URP Lit shader bulunamadı."); return result; }
            Directory.CreateDirectory(MaterialRoot);

            string texDir = $"{ModelRoot}/{model}/textures";
            var diffs = new Dictionary<string, string>();
            var normals = new Dictionary<string, string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                string f = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
                int d = f.IndexOf("_diff_"), n = f.IndexOf("_nor_gl_");
                if (d > 0) diffs[f.Substring(0, d)] = p;
                if (n > 0) normals[f.Substring(0, n)] = p;
            }

            foreach (var kv in diffs)
            {
                string matPath = $"{MaterialRoot}/M_{kv.Key}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, matPath); }
                mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(kv.Value));
                if (normals.TryGetValue(kv.Key, out string np))
                {
                    var imp = AssetImporter.GetAtPath(np) as TextureImporter;
                    if (imp != null && imp.textureType != TextureImporterType.NormalMap)
                    {
                        imp.textureType = TextureImporterType.NormalMap;
                        imp.SaveAndReimport();
                    }
                    mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(np));
                    mat.EnableKeyword("_NORMALMAP");
                }
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Smoothness", 0.35f);
                EditorUtility.SetDirty(mat);
                result[kv.Key] = mat;
            }
            AssetDatabase.SaveAssets();
            return result;
        }

        private static readonly Dictionary<string, Dictionary<string, Material>> cache = new Dictionary<string, Dictionary<string, Material>>();

        // FBX'teki malzeme adını aynı adlı dokunun malzemesine eşler; cam için projedeki M_Glass kullanılır.
        private static Material PickMaterial(Material original, string model, Dictionary<string, Material> mats)
        {
            string name = original != null ? original.name.ToLowerInvariant() : "";
            if (name.Contains("glass"))
            {
                var glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/M_Glass.mat");
                if (glass != null) return glass;
            }
            if (mats.TryGetValue(name, out Material exact)) return exact;
            Material best = null; int bestLen = 0;
            foreach (var kv in mats)
                if ((name.Contains(kv.Key) || kv.Key.Contains(name)) && name.Length > 0 && kv.Key.Length > bestLen) { best = kv.Value; bestLen = kv.Key.Length; }
            if (best != null) return best;
            if (mats.TryGetValue(model.ToLowerInvariant(), out Material main)) return main;
            foreach (var kv in mats) return kv.Value;
            return original;
        }

        private static Bounds WorldBounds(Renderer[] rs)
        {
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        private static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform t in go.transform) SetLayer(t.gameObject, layer);
        }
    }
}
