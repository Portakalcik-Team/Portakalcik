using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

// Map4 · Hafta 11 sesleri (hepsi CC0, kaynaklar: Audio/W11_Sesler/KAYNAKLAR.txt):
//   oyuncu   : adım adım toprakta yürüme, her hasarda sıradaki acı sesi
//   canavar  : türüne göre hırıltı / fark etme / saldırı sesi ve ağır ya da hafif adımlar (3B, sisin içinden duyulur)
//   ağaç     : yanına gelince rüzgârda yaprak hışırtısı, toplarken dal kopması ve portakalın yere düşmesi
// Hepsi mixer'ın SFX grubuna gider. Tekrar çalıştırılabilir.
public static class M4SoundSetup
{
    private const string Dir = "Assets/Map4ACM/Audio/W11_Sesler/";
    private const string MixerPath = "Assets/Map4ACM/Audio/M4_GameMixer.mixer";

    // Tür: ses klasörü, ses perdesi, adım perdesi, adım sesi, adım aralığı (m)
    private struct Kind { public string folder; public Vector2 voicePitch, stepPitch; public float stepVolume, stride; }
    private static readonly Kind Zombie = new Kind { folder = "Zombi", voicePitch = new Vector2(0.9f, 1.05f), stepPitch = new Vector2(0.75f, 0.85f), stepVolume = 0.8f, stride = 1.1f };
    private static readonly Kind Demon = new Kind { folder = "Iblis", voicePitch = new Vector2(0.72f, 0.82f), stepPitch = new Vector2(0.55f, 0.62f), stepVolume = 1f, stride = 1.5f };
    private static readonly Kind Mutant = new Kind { folder = "Mutant", voicePitch = new Vector2(0.85f, 0.95f), stepPitch = new Vector2(0.7f, 0.8f), stepVolume = 0.85f, stride = 1.2f };
    private static readonly Kind Bug = new Kind { folder = "Bocek", voicePitch = new Vector2(0.95f, 1.15f), stepPitch = new Vector2(1.7f, 2f), stepVolume = 0.35f, stride = 0.45f };

    [MenuItem("Tools/Map4/Sesleri Kur (Hafta 11)")]
    public static void Run()
    {
        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        AudioMixerGroup sfx = M4Week10Setup.FindGroup(mixer, "SFX");
        if (sfx == null) Debug.LogWarning("[Map4 Sesler] Mixer'da SFX grubu bulunamadı; sesler mixer'sız çalacak.");

        int monsters = 0, trees = 0;

        // a. oyuncu: ayrı bir hoparlörde adımlar, kendi hoparlöründe sırayla hasar sesleri
        GameObject player = GameObject.Find("Player");
        if (player != null)
        {
            AudioSource steps = ChildSource(player.transform, "AdimSesi", sfx, false, Vector3.zero);
            M4Footsteps foot = Ensure<M4Footsteps>(player);
            Set(foot, "source", steps);
            SetArray(foot, "clips", Clips("Oyuncu/adim_"));
            SetFloat(foot, "stride", 1.6f);                                 // 5 m/s koşuda saniyede ~3 adım
            SetFloat(foot, "volume", 0.55f);
            SetBool(foot, "needsGround", true);

            AudioSource speaker = player.GetComponent<AudioSource>();
            if (speaker == null) speaker = player.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            if (sfx != null) speaker.outputAudioMixerGroup = sfx;
            M4PlayerVoice voice = Ensure<M4PlayerVoice>(player);
            Set(voice, "source", speaker);
            SetArray(voice, "hurt", Clips("Oyuncu/hasar_"));
        }

        // b. canavarlar: türüne göre ses ve adım
        AudioClip[] monsterSteps = Clips("Canavar/Adim/adim_");
        foreach (M4MonsterAI ai in Object.FindObjectsByType<M4MonsterAI>(FindObjectsInactive.Include))
        {
            Kind kind = KindOf(ai.gameObject);
            AudioSource mouth = ChildSource(ai.transform, "Ses", sfx, true, Vector3.up * 1.5f);
            M4MonsterVoice voice = Ensure<M4MonsterVoice>(ai.gameObject);
            Set(voice, "source", mouth);
            SetArray(voice, "idle", Clips("Canavar/" + kind.folder + "/hirilti_"));
            SetArray(voice, "spot", Clips("Canavar/" + kind.folder + "/fark_"));
            SetArray(voice, "attack", Clips("Canavar/" + kind.folder + "/saldiri_"));
            SetVector(voice, "pitch", kind.voicePitch);

            AudioSource feet = ChildSource(ai.transform, "AdimSesi", sfx, true, Vector3.up * 0.2f);
            M4Footsteps foot = Ensure<M4Footsteps>(ai.gameObject);
            Set(foot, "source", feet);
            SetArray(foot, "clips", monsterSteps);
            SetFloat(foot, "stride", kind.stride);
            SetFloat(foot, "volume", kind.stepVolume);
            SetVector(foot, "pitch", kind.stepPitch);
            SetBool(foot, "needsGround", false);
            monsters++;
        }

        // c. ağaçlar: hışırtı, kopma, düşme
        AudioClip rustle = AssetDatabase.LoadAssetAtPath<AudioClip>(Dir + "Agac/hisirti_dongu.wav");
        foreach (M4OrangeTree tree in Object.FindObjectsByType<M4OrangeTree>(FindObjectsInactive.Include))
        {
            Set(tree, "rustleLoop", rustle);
            SetArray(tree, "snapClips", Clips("Agac/kopma_"));
            SetArray(tree, "landClips", Clips("Agac/dusme_"));
            Set(tree, "output", sfx);
            trees++;
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[Map4 Sesler] Oyuncu " + (player != null ? "tamam" : "bulunamadı") + ", " + monsters + " canavar, " + trees + " ağaç. Ctrl+S ile kaydet.");
    }

    // Kurulmuş canavar modelinden türü bulur (M4CreatureSetup'ın kurduğu controller adı ya da Mutant'ın pozu).
    private static Kind KindOf(GameObject monster)
    {
        if (monster.GetComponentInChildren<M4CreaturePose>() != null) return Mutant;
        Animator animator = monster.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.runtimeAnimatorController != null);
        string controller = animator != null ? animator.runtimeAnimatorController.name : monster.name;
        if (controller.Contains("Demon")) return Demon;
        if (controller.Contains("Zombie")) return Zombie;
        if (controller.Contains("Bug")) return Bug;
        return monster.name.StartsWith("DikenBocegi") ? Bug : Zombie;
    }

    // 3B (canavar) ya da 2B (oyuncunun kendi adımları) hoparlör; tekrar çalışınca var olanı kullanır.
    private static AudioSource ChildSource(Transform parent, string name, AudioMixerGroup output, bool spatial, Vector3 offset)
    {
        Transform child = parent.Find(name);
        if (child == null)
        {
            child = new GameObject(name).transform;
            Undo.RegisterCreatedObjectUndo(child.gameObject, "Ses");
            child.SetParent(parent, false);
        }
        child.localPosition = offset;
        AudioSource src = child.GetComponent<AudioSource>();
        if (src == null) src = child.gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false;
        src.outputAudioMixerGroup = output;
        src.spatialBlend = spatial ? 1f : 0f;
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = 2f;                                               // 2 m içinde tam ses
        src.maxDistance = 25f;                                              // sisin (9 m) ötesinden de kısık duyulur
        src.dopplerLevel = 0f;
        return src;
    }

    private static AudioClip[] Clips(string prefix)
    {
        string folder = System.IO.Path.GetDirectoryName(Dir + prefix).Replace('\\', '/');
        string start = System.IO.Path.GetFileName(prefix);
        return AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => System.IO.Path.GetFileName(p).StartsWith(start))
            .OrderBy(p => p)
            .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
            .ToArray();
    }

    private static T Ensure<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }

    private static void Set(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedProperties();
    }

    private static void SetArray(Object target, string field, IList<AudioClip> values)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        p.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedProperties();
    }

    private static void SetFloat(Object target, string field, float value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).floatValue = value;
        so.ApplyModifiedProperties();
    }

    private static void SetBool(Object target, string field, bool value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).boolValue = value;
        so.ApplyModifiedProperties();
    }

    private static void SetVector(Object target, string field, Vector2 value)
    {
        SerializedObject so = new SerializedObject(target);
        so.FindProperty(field).vector2Value = value;
        so.ApplyModifiedProperties();
    }
}
