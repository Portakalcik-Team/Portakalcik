using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Map0'e özel editör kurulumu. Tekrar çalıştırılabilir: çıkış zaten varsa yerinden oynatmaz, sadece ayarlarını düzeltir.
public static class Map0ExitSetup
{
    const string ScenePath = "Assets/Scenes/Map_0.unity";
    const string ExitName = "Map0_Cikis";
    static readonly Vector3 DefaultPosition = new Vector3(15f, 0f, -15f);   // haritanın çıkış köşesi; Scene'de sürükleyip taşıyabilirsin

    [MenuItem("Map0/Çıkışı Kur")]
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
            Undo.RegisterCreatedObjectUndo(exit, "Map0 çıkışı");
            exit.transform.position = DefaultPosition;
        }
        BoxCollider box = exit.GetComponent<BoxCollider>();
        if (box == null) box = exit.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(2.5f, 3f, 2.5f);
        box.center = new Vector3(0f, 1.5f, 0f);
        if (exit.GetComponent<Map0LevelExit>() == null) exit.AddComponent<Map0LevelExit>();

        EditorSceneManager.MarkSceneDirty(exit.scene);
        EditorSceneManager.SaveScene(exit.scene);
        Selection.activeGameObject = exit;
        Debug.Log("Map0: çıkış hazır (" + ExitName + ", " + exit.transform.position + ").");
    }
}
