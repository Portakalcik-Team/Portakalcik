using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Map4 · Ana karakter: Sci-Fi Character 08 (Asset Store). Player/Visual altına "Karakter" olarak konur:
// W09 animasyonları (yürüme yalpası, nefes, zıplama) Visual'ı oynattığı için karakterle birlikte çalışır;
// düşme geçişi de Visual'ı kopyaladığı için düşen kişi bu karakter olur. Eski asker ve küp gizlenir.
// Modelin kendi animasyonu yok: M4CreaturePose kolları indirir, hafif nefes verir. İki kez çalışsa da bozmaz.
public static class M4MainCharacterSetup
{
    private const string Prefab = "Assets/Sci_Fi_Character_08/Prefabs/Sci_Fi_Character_08_01.prefab";
    private const float Height = 1.85f;   // oyuncunun 2 m'lik çarpışma kutusuna sığar

    [MenuItem("Tools/Map4/Ana Karakteri Kur (Sci-Fi Character 08)")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject player = GameObject.Find("Player");
        Transform visual = player != null ? player.transform.Find("Visual") : null;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        if (EditorApplication.isPlaying || scene.name != "Map_4" || visual == null || prefab == null)
        {
            EditorUtility.DisplayDialog("Ana Karakter", "Play modundan çık, Map_4'ü aç; Sci-Fi Character 08 paketi import edilmiş olmalı.", "Tamam");
            return;
        }
        M4MaterialConverter.ConvertFolder("Assets/Sci_Fi_Character_08");

        Undo.SetCurrentGroupName("Map4 Ana Karakter");
        int undoGroup = Undo.GetCurrentGroup();

        Transform old = visual.Find("Karakter");
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        foreach (string name in new[] { "Body", "Nose", "Soldier" })   // eski görünüşler silinmez, gizlenir
        {
            Transform t = visual.Find(name);
            if (t == null) continue;
            Undo.RecordObject(t.gameObject, "Gizle");
            t.gameObject.SetActive(false);
        }

        GameObject character = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visual);
        Undo.RegisterCreatedObjectUndo(character, "Karakter");
        character.name = "Karakter";
        character.transform.localPosition = Vector3.zero;
        character.transform.localRotation = Quaternion.identity;
        character.transform.localScale = Vector3.one;
        Bounds b = LocalBounds(character.transform, visual);
        character.transform.localScale = Vector3.one * (Height / Mathf.Max(0.01f, b.size.y));
        b = LocalBounds(character.transform, visual);
        character.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);   // Visual'ın orijini ayak hizası

        M4CreaturePose pose = Undo.AddComponent<M4CreaturePose>(character);
        SerializedObject so = new SerializedObject(pose);
        so.FindProperty("armOut").floatValue = 10f;   // dik, sakin duruş: kollar yanda
        so.FindProperty("hunch").floatValue = 2f;
        so.FindProperty("swaySpeed").floatValue = 1f;
        so.ApplyModifiedPropertiesWithoutUndo();

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Map4 ana karakter kuruldu: Sci-Fi Character 08 (Player/Visual/Karakter). Ctrl+S ile kaydet.");
    }

    private static Bounds LocalBounds(Transform t, Transform space)
    {
        Bounds result = new Bounds();
        bool first = true;
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
        {
            Bounds wb = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = wb.center + Vector3.Scale(wb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 local = space.InverseTransformPoint(corner);
                if (first) { result = new Bounds(local, Vector3.zero); first = false; }
                else result.Encapsulate(local);
            }
        }
        return result;
    }
}
