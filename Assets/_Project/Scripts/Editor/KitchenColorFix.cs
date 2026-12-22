using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLastGuest.EditorTools
{
    // Menü: The Last Guest > Mutfak Renklerini Düzelt
    // Sahnedeki mutfak modelinde gri kalan "kc_..." materyallerini, dokulu M_kc_... materyalleriyle değiştirir.
    // Yalnızca materyal atar; konum, mobilya ya da başka hiçbir şeye dokunmaz.
    public static class KitchenColorFix
    {
        private const string MatDir = "Assets/_Project/Art/Materials/Doors";

        [MenuItem("The Last Guest/Mutfak Renklerini Düzelt")]
        public static void Run()
        {
            int changed = 0, missing = 0;
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Material[] mats = r.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name;
                    int k = n.IndexOf("kc_");
                    if (k < 0 || n.StartsWith("M_kc_")) continue;
                    string key = n.Substring(k);                       // örn. kc_brick_rough_tan_1
                    var good = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/M_{key}.mat");
                    if (good == null) { missing++; continue; }
                    mats[i] = good;
                    dirty = true;
                }
                if (!dirty) continue;
                Undo.RecordObject(r, "Mutfak renkleri");
                r.sharedMaterials = mats;
                changed++;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log($"[Mutfak] {changed} parçanın materyali düzeltildi. Eşi bulunamayan: {missing}.");
        }
    }
}
