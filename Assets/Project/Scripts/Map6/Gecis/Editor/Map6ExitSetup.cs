using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Map6'e özel editör kurulumu. Tekrar çalıştırılabilir: çıkış zaten varsa yerinden oynatmaz, sadece ayarlarını düzeltir.
public static class Map6ExitSetup
{
    const string ScenePath = "Assets/Scenes/Map_6.unity";
    const string ExitName = "Map6_Cikis";
    static readonly Vector3 DefaultPosition = new Vector3(58f, 1f, -44f);   // teslim alanının arkasındaki platform (Cikis_Bitis teslim alanıyla aynı yerde)

    [MenuItem("Tools/Map6/Çıkışı Kur")]
    public static void Setup()
    {
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }

        GameObject exit = GameObject.Find(ExitName);
        if (exit == null)
        {
            exit = new GameObject(ExitName);
            Undo.RegisterCreatedObjectUndo(exit, "Map6 çıkışı");
            exit.transform.position = DefaultPosition;
        }
        BoxCollider box = exit.GetComponent<BoxCollider>();
        if (box == null) box = exit.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(2.5f, 3f, 2.5f);
        box.center = new Vector3(0f, 1.5f, 0f);
        if (exit.GetComponent<Map6LevelExit>() == null) exit.AddComponent<Map6LevelExit>();

        EditorSceneManager.MarkSceneDirty(exit.scene);
        EditorSceneManager.SaveScene(exit.scene);
        Selection.activeGameObject = exit;
        Debug.Log("Map6: çıkış hazır (" + ExitName + ", " + exit.transform.position + ").");
    }
}
