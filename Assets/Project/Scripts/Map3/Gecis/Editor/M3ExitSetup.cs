using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Map3'e özel editör kurulumu. Tekrar çalıştırılabilir: çıkış zaten varsa yerinden oynatmaz, sadece ayarlarını düzeltir.
public static class M3ExitSetup
{
    const string ScenePath = "Assets/Scenes/Map_3.unity";
    const string ExitName = "M3_Cikis";
    static readonly Vector3 DefaultPosition = new Vector3(13f, 0f, 17f);   // haritanın çıkış köşesi; Scene'de sürükleyip taşıyabilirsin

    [MenuItem("Tools/Map3/Çıkışı Kur")]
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
            Undo.RegisterCreatedObjectUndo(exit, "Map3 çıkışı");
            exit.transform.position = DefaultPosition;
        }
        BoxCollider box = exit.GetComponent<BoxCollider>();
        if (box == null) box = exit.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(2.5f, 3f, 2.5f);
        box.center = new Vector3(0f, 1.5f, 0f);
        if (exit.GetComponent<M3LevelExit>() == null) exit.AddComponent<M3LevelExit>();

        EditorSceneManager.MarkSceneDirty(exit.scene);
        EditorSceneManager.SaveScene(exit.scene);
        Selection.activeGameObject = exit;
        Debug.Log("Map3: çıkış hazır (" + ExitName + ", " + exit.transform.position + ").");
    }
}
