using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastGuest.EditorTools
{
    // Menü: The Last Guest > Tabloları Giydir
    // Assets/_Project/Art/Paintings klasöründeki her resim, aynı adlı sahne objesinin (tablo çerçevesi) önüne konur.
    // Örnek: HL_Painting_W.jpg -> HL_Painting_W objesi. Resmin oranı korunur, çerçevenin iç kısmına sığdırılır.
    // Mobilyaları Yerleştir tabloları yeniden kurduğu için, ondan sonra bu menüye tekrar basılmalı.
    public static class PictureSetup
    {
        private const string Folder = "Assets/_Project/Art/Paintings";
        private const string MatFolder = "Assets/_Project/Art/Materials/Paintings";
        private const float Inner = 0.80f;   // çerçeve kenarı hariç iç alan oranı (resim bunu tamamen doldurur)

        [MenuItem("The Last Guest/Tabloları Giydir")]
        public static void Run()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                EditorUtility.DisplayDialog("Tablolar", Folder + " klasörü yok. Klasörü oluşturup resimleri koy.", "Tamam");
                return;
            }
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            int done = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                GameObject target = GameObject.Find(name);
                if (target == null) { Debug.LogWarning($"[Tablolar] Sahnede '{name}' adlı obje yok (resim: {path})."); continue; }
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex == null || lit == null) continue;
                Apply(target, tex, name, lit);
                done++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Tablolar] {done} tabloya resim kondu.");
        }

        private static void Apply(GameObject target, Texture2D tex, string name, Shader lit)
        {
            Transform old = target.transform.Find("Picture");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            Renderer[] rs = target.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);

            // Duvarın normali: çerçevenin en ince yatay ekseni; yönü holün ortasına doğru
            bool normalX = b.size.x < b.size.z;
            Vector3 hall = new Vector3(0f, b.center.y, MansionLayout.Z(6f));
            float sign = normalX ? Mathf.Sign(hall.x - b.center.x) : Mathf.Sign(hall.z - b.center.z);
            if (sign == 0f) sign = 1f;
            Vector3 n = normalX ? new Vector3(sign, 0f, 0f) : new Vector3(0f, 0f, sign);
            float half = (normalX ? b.size.x : b.size.z) / 2f;

            // İç alanı tamamen doldur; resmin oranı bozulmasın diye taşan kısmı kırp
            float w = (normalX ? b.size.z : b.size.x) * Inner, h = b.size.y * Inner;
            float aspect = tex.height > 0 ? tex.width / (float)tex.height : 1f;
            float boxAspect = w / h;
            Vector2 uvScale = Vector2.one;
            if (aspect > boxAspect) uvScale.x = boxAspect / aspect; else uvScale.y = aspect / boxAspect;
            Vector2 uvOffset = new Vector2((1f - uvScale.x) / 2f, (1f - uvScale.y) / 2f);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Picture";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(target.transform, false);
            quad.transform.SetPositionAndRotation(b.center + n * (half + 0.005f), Quaternion.LookRotation(-n, Vector3.up));
            Vector3 ps = target.transform.lossyScale;
            quad.transform.localScale = new Vector3(w / Mathf.Abs(ps.x), h / Mathf.Abs(ps.y), 1f / Mathf.Abs(ps.z));

            Directory.CreateDirectory(MatFolder);
            string matPath = $"{MatFolder}/M_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, matPath); }
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", uvScale);
            mat.SetTextureOffset("_BaseMap", uvOffset);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(mat);
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }
}