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

        // Kapılar dışındaki modellerin klasörleri
        private static string ModelDir(string model)
        {
            switch (model)
            {
                case "KitchenSet": return "Assets/_Project/Art/Models/Kitchen/KitchenSet";
                case "GreatHallWindow": return "Assets/_Project/Art/Models/Windows/GreatHallWindow";
                default: return $"{ModelRoot}/{model}";
            }
        }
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

        private static float X(float v) => MansionLayout.X(v);
        private static float Z(float v) => MansionLayout.Z(v);

        // Her çalıştırmada yeniden kurulur: malikane büyütüldüyse koordinatlar MansionLayout ile çevrilir.
        // Yapısal sınırlar (duvar uçları) haritadan gelir; açıklığın kenarları kapının kendi genişliğinden.
        private static Spec[] Specs()
        {
            float mainZ = Z(0), lrX = X(-7), lrZ = Z(5), stX = X(1), stZ = Z(15), lbX = X(7), lbZ = Z(5);
            float wgX = X(-21), wgZ = Z(6.6f), crZ = Z(12), svX = X(19), svZ = Z(16.6f), bsZ = Z(18);
            return new[]
            {
                // Ana giriş: kemerli camlı çift kanat, açıklık kanat genişliğine (~1,6 m) çıkar
                new Spec { door = "Door_Main", model = "Door_Arched", center = V(0, 0, mainZ), yaw = 0, height = 2.69f,
                    walls = (w, h) => W(B("Wall_Front_L_Mid", V(X(-2.4f), 0, mainZ - 0.15f), V(-w / 2, 8, mainZ + 0.15f)),
                                        B("Wall_Front_R_Mid", V(w / 2, 0, mainZ - 0.15f), V(X(2.4f), 8, mainZ + 0.15f)),
                                        B("Wall_Front_Top", V(-w / 2, h, mainZ - 0.15f), V(w / 2, 8, mainZ + 0.15f))) },

                // Salon: aslanlı çift kanat, kendi ceviz rengi
                new Spec { door = "Door_LivingRoom", model = "Door_Lion", center = V(lrX, 0, lrZ), yaw = 90, height = 2.51f,
                    walls = (w, h) => W(B("Wall_Left_A", V(lrX - 0.15f, 0, Z(0)), V(lrX + 0.15f, 8, lrZ - w / 2)),
                                        B("Wall_Left_B", V(lrX - 0.15f, 0, lrZ + w / 2), V(lrX + 0.15f, 8, Z(12))),
                                        B("Wall_Left_Top", V(lrX - 0.15f, h, lrZ - w / 2), V(lrX + 0.15f, 8, lrZ + w / 2))) },

                // Çalışma odası: aslanlı çift kanat, beyaz; koridor tavanı 3 m
                new Spec { door = "Door_Study", model = "Door_Lion", center = V(stX, 0, stZ), yaw = -90, height = 2.36f,
                    texFrom = "lion_", texTo = "lionwhite_",
                    walls = (w, h) => W(B("CR_Wall_E_A", V(stX - 0.15f, 0, Z(12)), V(stX + 0.15f, 3, stZ - w / 2)),
                                        B("CR_Wall_E_B", V(stX - 0.15f, 0, stZ + w / 2), V(stX + 0.15f, 3, Z(18))),
                                        B("CR_Wall_E_Top", V(stX - 0.15f, h, stZ - w / 2), V(stX + 0.15f, 3, stZ + w / 2))) },

                // Kütüphane: #2 koyu oymalı (açıklık 1,2 m kalır, kasa kenarları örter)
                new Spec { door = "Door_Library", model = "Door_Classic02", center = V(lbX, 0, lbZ), yaw = -90, height = 2.40f,
                    walls = (w, h) => W(B("Wall_Right_A", V(lbX - 0.15f, 0, Z(0)), V(lbX + 0.15f, 8, lbZ - 0.6f)),
                                        B("Wall_Right_B", V(lbX - 0.15f, 0, lbZ + 0.6f), V(lbX + 0.15f, 8, Z(12))),
                                        B("Wall_Right_Top", V(lbX - 0.15f, h, lbZ - 0.6f), V(lbX + 0.15f, 8, lbZ + 0.6f))) },

                // Kış bahçesi: #9 camlı
                new Spec { door = "Door_WinterGarden", model = "Door_Classic09", center = V(wgX, 0, wgZ), yaw = 90, height = 2.40f,
                    walls = (w, h) => W(B("LR_Wall_West_A", V(wgX - 0.15f, 0, Z(0)), V(wgX + 0.15f, 4, wgZ - 0.6f)),
                                        B("LR_Wall_West_B", V(wgX - 0.15f, 0, wgZ + 0.6f), V(wgX + 0.15f, 4, Z(12))),
                                        B("LR_Wall_West_Top", V(wgX - 0.15f, h, wgZ - 0.6f), V(wgX + 0.15f, 4, wgZ + 0.6f))) },

                // Personel koridoru (sahanlığın altı): #18 biraz küçük
                new Spec { door = "Door_Corridor", model = "Door_Classic18", center = V(0, 0, crZ), yaw = 0, height = 2.30f,
                    walls = (w, h) => W(B("Wall_Back_JambL", V(X(-1), 0, crZ - 0.15f), V(-0.6f, 3.4f, crZ + 0.15f)),
                                        B("Wall_Back_JambR", V(0.6f, 0, crZ - 0.15f), V(X(1), 3.4f, crZ + 0.15f)),
                                        B("Wall_Back_Top", V(-0.6f, h, crZ - 0.15f), V(0.6f, 3.4f, crZ + 0.15f))) },

                // Servis kapısı (mutfak): #17
                new Spec { door = "Door_Service", model = "Door_Classic17", center = V(svX, 0, svZ), yaw = -90, height = 2.40f,
                    walls = (w, h) => W(B("KT_Wall_E_A", V(svX - 0.15f, 0, Z(12)), V(svX + 0.15f, 3.5f, svZ - 0.6f)),
                                        B("KT_Wall_E_B", V(svX - 0.15f, 0, svZ + 0.6f), V(svX + 0.15f, 3.5f, Z(20))),
                                        B("KT_Wall_E_Top", V(svX - 0.15f, h, svZ - 0.6f), V(svX + 0.15f, 3.5f, svZ + 0.6f))) },

                // Bodrum: iki kanatlı #19, kasasız. Koridor genişlediyse iki yanı dolgu duvarla kapanır.
                new Spec { door = "Door_Basement", model = "Door_Classic19", center = V(0, 0, bsZ), yaw = 0, height = 2.30f,
                    leafWidth = 0.95f, frame = false, doubleLeaf = true,
                    walls = (w, h) => W(B("+CR_BasementJamb_L", V(X(-1), 0, bsZ - 0.15f), V(-w / 2, 3, bsZ + 0.15f)),
                                        B("+CR_BasementJamb_R", V(w / 2, 0, bsZ - 0.15f), V(X(1), 3, bsZ + 0.15f)),
                                        B("+CR_BasementTop", V(-w / 2, h, bsZ - 0.15f), V(w / 2, 3, bsZ + 0.15f))) },
            };
        }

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

            Spec[] specs = Specs();
            int done = 0;
            foreach (Spec s in specs)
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
            int windows = PlaceWindows(root.transform);
            bool kitchen = PlaceKitchen(root.transform);
            int stairs = DressStairs(root.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Doors] {done}/{specs.Length} kapı yerleştirildi, bahçe kapısı: {(gate ? "tamam" : "YOK")}, pencere: {windows}/3, mutfak: {(kitchen ? "tamam" : "YOK")}, merdiven halısı: {stairs} basamak. " +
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
            var prefab = LoadModel($"{ModelRoot}/{s.model}/{s.model}.fbx");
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
                    // Ön yüz, kanattan daha çok taşan taraftır (taş kemer, kasa pervazı). Unity'de tersse çevir.
                    Bounds fb0 = BoundsOf(new[] { f });
                    if (-fb0.min.z > fb0.max.z + 0.01f) f.RotateAround(Vector3.zero, Vector3.up, 180f);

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

            ClearWallDecor(container, leaves);
            Debug.Log($"[Doors] {s.door}: {s.model}, kanat {w:F2} x {h:F2} m");
            return true;
        }

        private static bool PlaceGate(Transform root)
        {
            var prefab = LoadModel($"{ModelRoot}/Mansion_Gate/Mansion_Gate.fbx");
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
                SetBox("GR_Hedge_S", new Vector3(X(-30f), 0f, -22f), new Vector3(GateCenter.x - half - 0.05f, 2f, -21.5f));
                SetBox("GR_Hedge_S_E", new Vector3(GateCenter.x + half + 0.05f, 0f, -22f), new Vector3(X(25f), 2f, -21.5f));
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

        // ---------------------------------------------------------------- Hol pencereleri (great_hall_window)
        // Model: taş duvar parçası + içe daralan girinti + kurşunlu cam. Yüksekliği 1'e normalize edildi.
        // Girintinin ağzı: genişlik 0,414 x boy, yükseklik 0,966 x boy, tabandan başlar.
        private const float HoleW = 0.414f, HoleH = 0.966f;

        private static int PlaceWindows(Transform root)
        {
            var prefab = LoadModel($"{ModelDir("GreatHallWindow")}/GreatHallWindow.fbx");
            if (prefab == null) { Debug.LogWarning("[Doors] GreatHallWindow modeli bulunamadı."); return 0; }
            float fz = Z(0), bz = Z(12);
            int n = 0;

            // Ön duvar, sol ve sağ: girintinin kapıya bakan kenarı eski pencere kenarında (x ±2,4) kalır
            const float frontH = 5.8f, frontY = 0.9f;
            float fw = frontH * HoleW, fh = frontH * HoleH;
            float lRight = X(-2.4f), lLeft = lRight - fw;
            float rLeft = X(2.4f), rRight = rLeft + fw;
            if (PlaceWindow(prefab, root, "HL_Window_L", new Vector3((lLeft + lRight) / 2f, frontY, fz), frontH, +1))
            {
                SetBox("Wall_Front_L", V(X(-7), 0, fz - 0.15f), V(lLeft, 8, fz + 0.15f));
                SetBox("Wall_Front_L_Sill", V(lLeft, 0, fz - 0.15f), V(lRight, frontY, fz + 0.15f));
                SetBox("Wall_Front_L_Head", V(lLeft, frontY + fh, fz - 0.15f), V(lRight, 8, fz + 0.15f));
                n++;
            }
            if (PlaceWindow(prefab, root, "HL_Window_R", new Vector3((rLeft + rRight) / 2f, frontY, fz), frontH, +1))
            {
                SetBox("Wall_Front_R", V(rRight, 0, fz - 0.15f), V(X(7), 8, fz + 0.15f));
                SetBox("Wall_Front_R_Sill", V(rLeft, 0, fz - 0.15f), V(rRight, frontY, fz + 0.15f));
                SetBox("Wall_Front_R_Head", V(rLeft, frontY + fh, fz - 0.15f), V(rRight, 8, fz + 0.15f));
                n++;
            }

            // Arka duvar, sahanlığın üstü: koridor kapısının üst parçası 3,4 m'de biter
            const float backY = 3.4f;
            float backH = 3.8f / HoleH, bw = backH * HoleW, bh = backH * HoleH;
            if (PlaceWindow(prefab, root, "HL_BackWindow", new Vector3(0f, backY, bz), backH, -1))
            {
                SetBox("Wall_Back_L", V(X(-7), 0, bz - 0.15f), V(-bw / 2f, 8, bz + 0.15f));
                SetBox("Wall_Back_R", V(bw / 2f, 0, bz - 0.15f), V(X(7), 8, bz + 0.15f));
                SetBox("Wall_Back_Head", V(-bw / 2f, backY + bh, bz - 0.15f), V(bw / 2f, 8, bz + 0.15f));
                n++;
            }
            return n;
        }

        // bottomCenter: girintinin taban ortası, duvarın orta düzleminde. facing: +1 holün içi +Z'de, -1 ise -Z'de
        private static bool PlaceWindow(GameObject prefab, Transform root, string oldPrefix, Vector3 bottomCenter, float height, int facing)
        {
            var container = new GameObject("Visual_" + oldPrefix).transform;
            container.SetParent(root, false);
            var wrap = new GameObject("Wrap_GreatHallWindow").transform;
            wrap.SetParent(container, false);
            GameObject go = Object.Instantiate(prefab, wrap);
            go.name = "GreatHallWindow";
            go.transform.localRotation = prefab.transform.localRotation;

            Renderer[] all = go.GetComponentsInChildren<Renderer>();
            Bounds b = BoundsOf(all);
            if (b.size.x < b.size.z) { wrap.localRotation = Quaternion.Euler(0f, 90f, 0f); b = BoundsOf(all); }
            // Girinti duvar kalınlığına (0,3 m) sığsın
            float s = height / b.size.y;
            float sz = b.size.z > 0.0001f ? 2f * WallHalf / b.size.z : s;
            wrap.localScale = new Vector3(s, s, sz);

            // Hangi yüz duvar yüzü? Camlar girintinin dibinde, yüz bunun tersinde
            Bounds wb = BoundsOf(Named(go, "Wall")), pb = BoundsOf(Named(go, "Panes"));
            int face = wb.center.z >= pb.center.z ? 1 : -1;
            if (face != facing) wrap.localRotation = Quaternion.Euler(0f, 180f, 0f) * wrap.localRotation;

            b = BoundsOf(all);
            wrap.position += new Vector3(bottomCenter.x - b.center.x, bottomCenter.y - b.min.y, bottomCenter.z - b.center.z);

            // Eski kutu pencerenin görüntüsünü kapat (collider'lar kalır: pencereden çıkılmasın)
            foreach (string part in new[] { "Glass", "MullionV", "Transom", "FrameB", "FrameT", "FrameL", "FrameR" })
            {
                GameObject old = GameObject.Find(oldPrefix + "_" + part);
                if (old != null && old.TryGetComponent(out MeshRenderer mr)) mr.enabled = false;
            }

            ApplyMaterials(container.gameObject, null);
            SetLayer(container.gameObject, EnvironmentLayer);
            return true;
        }

        private static Renderer[] Named(GameObject go, string prefix)
        {
            var list = new List<Renderer>();
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                if (r.transform.name.StartsWith(prefix)) list.Add(r);
            return list.ToArray();
        }

        // ---------------------------------------------------------------- Mutfak eşyaları (kitchen.glb'den)
        // Model mutfağın ortası (0,0) zeminde olacak şekilde hazırlandı; KC_East doğuda 4,9 m, KC_North kuzeyde 3,9 m.
        private static bool PlaceKitchen(Transform root)
        {
            var prefab = LoadModel($"{ModelDir("KitchenSet")}/KitchenSet.fbx");
            if (prefab == null) { Debug.LogWarning("[Doors] KitchenSet modeli bulunamadı."); return false; }

            var container = new GameObject("Visual_Kitchen").transform;
            container.SetParent(root, false);
            var wrap = new GameObject("Wrap_KitchenSet").transform;
            wrap.SetParent(container, false);
            GameObject go = Object.Instantiate(prefab, wrap);
            go.name = "KitchenSet";
            go.transform.localRotation = prefab.transform.localRotation;

            Transform east = FindDeep(go.transform, "KC_East"), north = FindDeep(go.transform, "KC_North");
            if (east == null || north == null) { Debug.LogWarning("[Doors] Mutfak yön işaretleri yok."); return false; }
            Vector3 e = MarkerPos(east), nn = MarkerPos(north);
            // Merkez: iki işaretin dik kesişimi (e merkezden doğuya, n kuzeye uzanır)
            Vector3 eDir = e - nn; eDir.y = 0;
            float ang = Vector3.SignedAngle(new Vector3(eDir.x, 0, eDir.z), new Vector3(4.9f, 0, -3.9f), Vector3.up);
            wrap.localRotation = Quaternion.Euler(0f, ang, 0f);
            e = MarkerPos(east); nn = MarkerPos(north);
            float scale = 4.9f / Mathf.Max(0.001f, Mathf.Abs(e.x - nn.x));
            wrap.localScale = Vector3.one * scale;
            e = MarkerPos(east); nn = MarkerPos(north);
            if (nn.z < e.z) Debug.LogWarning("[Doors] Mutfak ters (ayna) görünüyor olabilir, ekran görüntüsü at.");
            Vector3 center = new Vector3(nn.x, 0f, e.z);
            wrap.position += new Vector3(-center.x, 0f, -center.z);
            Object.DestroyImmediate(east.gameObject);
            Object.DestroyImmediate(north.gameObject);

            // Zemine oturt
            Bounds b = BoundsOf(go.GetComponentsInChildren<Renderer>());
            wrap.position += new Vector3(0f, -Mathf.Min(0f, b.min.y), 0f);

            container.position = new Vector3(X(14f), 0f, Z(16f));
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                if (!r.TryGetComponent(out BoxCollider _)) r.gameObject.AddComponent<BoxCollider>();

            // Eski yer tutucu masa ve tezgâh (görünmez collider'ları adaların altında kalmasın)
            foreach (string n in new[] { "KT_Table", "KT_Counter" })
            {
                GameObject old = GameObject.Find(n);
                if (old != null) old.SetActive(false);
            }

            ApplyMaterials(container.gameObject, null);
            SetLayer(container.gameObject, EnvironmentLayer);
            return true;
        }

        private static Vector3 MarkerPos(Transform t) =>
            t.TryGetComponent(out Renderer r) ? r.bounds.center : t.position;

        private static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                Transform f = FindDeep(c, name);
                if (f != null) return f;
            }
            return null;
        }

        // ---------------------------------------------------------------- Hol merdiveni: kırmızı halı ve korkuluk (Red Carpet Stairs dokuları)
        private const string StairTexRoot = "Assets/_Project/Art/Textures";

        private static int DressStairs(Transform root)
        {
            Material carpet = TexMaterial("stair_carpet", 0.15f);
            Material white = TexMaterial("stair_whitewood", 0.3f);
            Material dark = TexMaterial("stair_darkwood", 0.45f);
            if (carpet == null || white == null || dark == null) { Debug.LogWarning("[Doors] Merdiven dokuları bulunamadı."); return 0; }

            var dress = new GameObject("Visual_StairDressing").transform;
            dress.SetParent(root, false);
            int count = 0;

            // Basamak halıları: her basamağın üstüne ve önüne (C: orta kol, L/R: kıvrımlı kollar)
            foreach (string side in new[] { "C", "L", "R" })
            {
                var steps = new List<Transform>();
                for (int i = 1; i <= 40; i++)
                {
                    GameObject st = GameObject.Find($"HL_Step_{side}_{i:00}");
                    if (st == null) break;
                    steps.Add(st.transform);
                }
                for (int i = 0; i < steps.Count; i++)
                {
                    Transform st = steps[i];
                    Vector3 sc = st.lossyScale;
                    float top = st.position.y + sc.y / 2f;
                    float width = sc.x * 0.72f, depth = sc.z;
                    GameObject tread = GameObject.Find($"HL_Carpet_{side}_{i + 1:00}");
                    if (tread == null) { tread = GameObject.CreatePrimitive(PrimitiveType.Cube); tread.name = $"HL_Carpet_{side}_{i + 1:00}"; tread.transform.SetParent(dress, true); }
                    tread.transform.SetPositionAndRotation(new Vector3(st.position.x, top + 0.01f, st.position.z), st.rotation);
                    SetWorldScale(tread.transform, new Vector3(width, 0.02f, depth + 0.004f));
                    Restyle(tread, carpet);

                    // Önü: bir alttaki basamağa bakan yüz; yükseklik iki basamak arası
                    Transform lower = i > 0 ? steps[i - 1] : null, upper = i + 1 < steps.Count ? steps[i + 1] : null;
                    Vector3 front = lower != null ? lower.position - st.position : (upper != null ? st.position - upper.position : -st.forward);
                    front.y = 0f;
                    float rise = lower != null ? top - (lower.position.y + lower.lossyScale.y / 2f)
                               : upper != null ? (upper.position.y + upper.lossyScale.y / 2f) - top : 0.15f;
                    float sign = Mathf.Sign(Vector3.Dot(front, st.forward));
                    var riser = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    riser.name = $"HL_CarpetRiser_{side}_{i + 1:00}";
                    Object.DestroyImmediate(riser.GetComponent<Collider>());
                    riser.transform.SetParent(dress, false);
                    riser.transform.SetPositionAndRotation(
                        new Vector3(st.position.x, top - rise / 2f + 0.01f, st.position.z) + st.forward * sign * (depth / 2f + 0.011f), st.rotation);
                    SetWorldScale(riser.transform, new Vector3(width, Mathf.Max(0.02f, rise), 0.02f));
                    Restyle(riser, carpet);
                    count++;
                }
            }

            // Diğer halılar: giriş halısı, sahanlık, galeriler
            foreach (string n in new[] { "HL_EntryCarpet", "HL_Landing_Carpet", "HL_SideGallery_L_Carpet", "HL_SideGallery_R_Carpet" })
            {
                GameObject g = GameObject.Find(n);
                if (g != null) Restyle(g, carpet);
            }

            // Direkler beyaz ahşap; küpeşteler koyu ahşap
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                string n = r.gameObject.name;
                if (n.StartsWith("HL_Baluster_") || n.StartsWith("HL_Newel_")) Restyle(r.gameObject, white);
                else if (n.StartsWith("HL_Handrail_")) Restyle(r.gameObject, dark);
            }

            // Basamak başına küpeşteleri direk tepelerinden yeniden çek (büyütmede eğim ve aralıklar bozulur)
            foreach (string side in new[] { "CL", "CR", "L", "R" })
            {
                var tops = new List<Vector3>();
                GameObject newel = GameObject.Find($"HL_Newel_{side}");
                if (newel != null) tops.Add(newel.transform.position + Vector3.up * newel.transform.lossyScale.y / 2f);
                for (int i = 1; i <= 40; i++)
                {
                    GameObject b = GameObject.Find($"HL_Baluster_{side}_{i:00}");
                    if (b == null) break;
                    tops.Add(b.transform.position + Vector3.up * (b.transform.lossyScale.y / 2f + 0.03f));
                }
                if (tops.Count < 2) continue;
                for (int i = 1; i <= 40; i++)
                {
                    GameObject old = GameObject.Find($"HL_Handrail_{side}_{i:00}");
                    if (old == null) break;
                    old.SetActive(false);
                }
                for (int i = 0; i + 1 < tops.Count; i++)
                {
                    Vector3 a = tops[i], b = tops[i + 1], d = b - a;
                    var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    rail.name = $"HL_Rail_{side}_{i + 1:00}";
                    rail.transform.SetParent(dress, false);
                    rail.transform.SetPositionAndRotation((a + b) / 2f, Quaternion.LookRotation(d.normalized, Vector3.up));
                    SetWorldScale(rail.transform, new Vector3(0.09f, 0.07f, d.magnitude + 0.06f));
                    Restyle(rail, dark);
                }
            }
            SetLayer(dress.gameObject, EnvironmentLayer);
            return count;
        }

        // Kapı kasasının üstüne binen hol süslerini düzeltir: pilastrlar gizlenir, lambri kasanın kenarında biter
        private static void ClearWallDecor(Transform container, List<Transform> leaves)
        {
            var parts = new List<Transform> { container };
            parts.AddRange(leaves);
            Bounds door = BoundsOf(parts);
            door.Expand(new Vector3(0.1f, 0f, 0.1f));
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                string n = r.gameObject.name;
                bool pilaster = n.StartsWith("HL_Pilaster_"), dado = n.StartsWith("HL_Dado_");
                if (!pilaster && !dado) continue;
                Bounds b = r.bounds;
                if (!b.Intersects(door)) continue;
                if (pilaster) { r.gameObject.SetActive(false); continue; }
                // Lambri duvar boyunca uzanır: kapının hangi tarafında kalıyorsa o tarafa kırp
                bool alongZ = b.size.z > b.size.x;
                float a = alongZ ? b.min.z : b.min.x, c = alongZ ? b.max.z : b.max.x;
                float f0 = alongZ ? door.min.z : door.min.x, f1 = alongZ ? door.max.z : door.max.x;
                float na = a, nc = c;
                if (a < f0 && f0 - a >= c - f1) nc = f0; else na = f1;
                if (nc - na < 0.05f) { r.gameObject.SetActive(false); continue; }
                Vector3 min = b.min, max = b.max;
                if (alongZ) { min.z = na; max.z = nc; } else { min.x = na; max.x = nc; }
                SetBox(n, min, max);
            }
        }

        private static void SetWorldScale(Transform t, Vector3 world)
        {
            Vector3 ps = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(world.x / ps.x, world.y / ps.y, world.z / ps.z);
        }

        private static void Restyle(GameObject g, Material m)
        {
            if (!g.TryGetComponent(out MeshRenderer r)) return;
            r.sharedMaterial = m;
            r.SetPropertyBlock(null);   // MaterialAutoTiling'in eski tekrar ayarı kalmasın
        }

        private static Material TexMaterial(string key, float smooth)
        {
            if (matCache.TryGetValue(key, out Material cached)) return cached;
            string diff = FindTex($"{StairTexRoot}/{key}", key + "_diff_");
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (diff == null || lit == null) return null;
            Directory.CreateDirectory(MaterialRoot);
            string matPath = $"{MaterialRoot}/M_{key}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(diff));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(mat);
            matCache[key] = mat;
            return mat;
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

        // Unity FBX malzemelerini varsayılan olarak doku dosyasının adıyla adlandırır; bizim araç malzeme adına bakar.
        // Bu yüzden modeli "malzeme adına göre" içe aktarılacak şekilde ayarlar (bir kez, sonra yeniden içe aktarır).
        private static GameObject LoadModel(string path)
        {
            if (AssetImporter.GetAtPath(path) is ModelImporter mi &&
                (mi.materialName != ModelImporterMaterialName.BasedOnMaterialName ||
                 mi.materialImportMode == ModelImporterMaterialImportMode.None))
            {
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                mi.materialName = ModelImporterMaterialName.BasedOnMaterialName;
                mi.materialSearch = ModelImporterMaterialSearch.Local;
                mi.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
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
        // "+" ile başlayan ad: obje yoksa CR_Wall_W kopyalanarak oluşturulur (dolgu duvar)
        private static void SetBox(string name, Vector3 min, Vector3 max)
        {
            bool create = name.StartsWith("+");
            if (create) name = name.Substring(1);
            GameObject g = GameObject.Find(name);
            if (g == null && create)
            {
                GameObject template = GameObject.Find("CR_Wall_W");
                if (template != null)
                {
                    g = Object.Instantiate(template, template.transform.parent);
                    g.name = name;
                }
            }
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

            string texDir = $"{ModelDir(model)}/textures";
            string diff = FindTex(texDir, diffKey + "_diff_");
            string nor = FindTex(texDir, key + "_nor_gl_");
            if (diff == null)
            {
                // Ad tutmadı (örn. .001 eki ya da doku adıyla adlandırma): klasördeki anahtarlardan en uygununu seç
                string guess = GuessKey(texDir, key);
                if (guess != null)
                {
                    key = guess;
                    diffKey = (s != null && !string.IsNullOrEmpty(s.texFrom) && key.StartsWith(s.texFrom)) ? s.texTo + key.Substring(s.texFrom.Length) : key;
                    if (matCache.TryGetValue(diffKey, out Material c2)) return c2;
                    diff = FindTex(texDir, diffKey + "_diff_");
                    nor = FindTex(texDir, key + "_nor_gl_");
                }
            }
            if (diff == null) { Debug.LogWarning($"[Doors] Doku yok: {texDir}/{diffKey}_diff_* (malzeme: {original.name})"); return null; }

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

        // Malzeme adı ile klasördeki doku anahtarlarını karşılaştırır. Tek doku varsa onu, yoksa adı içeren anahtarı döner.
        private static string GuessKey(string dir, string matName)
        {
            if (!AssetDatabase.IsValidFolder(dir)) return null;
            var keys = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
            {
                string f = Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid));
                int i = f.IndexOf("_diff_", StringComparison.OrdinalIgnoreCase);
                if (i > 0 && !keys.Contains(f.Substring(0, i))) keys.Add(f.Substring(0, i));
            }
            string m = matName.ToLowerInvariant();
            int dot = m.IndexOf('.');
            if (dot > 0) m = m.Substring(0, dot);
            string best = null;
            foreach (string k in keys)
            {
                string kl = k.ToLowerInvariant();
                if (kl == m) return k;
                if ((m.Contains(kl) || kl.Contains(m)) && (best == null || k.Length > best.Length)) best = k;
            }
            if (best != null) return best;
            // beyaz/ceviz varyantı olmayan tek anahtar
            var plain = keys.FindAll(k => !k.StartsWith("lionwhite_"));
            return plain.Count == 1 ? plain[0] : null;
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
