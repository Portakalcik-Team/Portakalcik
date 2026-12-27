using System.Collections.Generic;
using UnityEngine;

// Canavarın isabet bölgelerini kurar ve animasyonla birlikte taşır.
//   İskeletli (Zombi, İblis, Mutant): kafa küresi, gövde kapsülü (kalça → boyun), kol ve bacaklar ikişer kapsül.
//   Kemikler Humanoid avatardan; avatar Generic ise kemik adlarından bulunur (Mixamo: LeftArm, İblis: Arm1.L ...).
//   Kemiklere doğrudan takılmazlar (model en-boy farklı ölçeklendi, collider bozulur); ayrı bir "IsabetBolgeleri"
//   kökünde durur, her kare animasyondan sonra kemiklerin yerine taşınır.
//   İskeletsiz (Diken Böceği): modelin kutusunun önü kafa, gerisi gövde.
// Boyutlar canavarın boyuna göre hesaplanır. Ölünce M4MonsterHealth bütün collider'ları kapatır.
// AI NOTU: Model bağımsız: Humanoid avatar ya da yaygın kemik adları (Mixamo, Blender .L/.R) varsa kendiliğinden
//          kafa/gövde/kol-bacak kurar. Kendi haritana kopyalarken bulamadığı kemik adlarını Names tablosuna ekle.
[DefaultExecutionOrder(100)]                                                // Animator ve M4CreaturePose'dan sonra
public class M4Hitboxes : MonoBehaviour                                     // Canavarın köküne eklenir
{
    private struct Segment { public Transform from, to, box; public float radius; public bool sphere; }

    private readonly List<Segment> segments = new List<Segment>();
    private Transform root;

    void Start()
    {
        M4MonsterHealth health = GetComponent<M4MonsterHealth>();
        root = new GameObject("IsabetBolgeleri").transform;
        root.SetParent(transform, false);
        Rigidbody rb = root.gameObject.AddComponent<Rigidbody>();           // Hareket eden tetikleyiciler için kinematik gövde
        rb.isKinematic = true;
        rb.useGravity = false;

        Animator human = null;
        foreach (Animator a in GetComponentsInChildren<Animator>(true)) if (a.isHuman) { human = a; break; }
        System.Func<HumanBodyBones, Transform> bone = null;
        if (human != null) bone = human.GetBoneTransform;
        else if (FindByName(HumanBodyBones.Head) != null && FindByName(HumanBodyBones.Hips) != null) bone = FindByName;
        if (bone != null) BuildHumanoid(bone, health);
        else BuildFromBounds(health);
        LateUpdate();
    }

    private void BuildHumanoid(System.Func<HumanBodyBones, Transform> B, M4MonsterHealth health)
    {
        Transform hips = B(HumanBodyBones.Hips), neck = B(HumanBodyBones.Neck), head = B(HumanBodyBones.Head);
        if (neck == null) neck = B(HumanBodyBones.UpperChest);
        if (neck == null) neck = B(HumanBodyBones.Chest);
        float height = Height();

        Add(hips, neck, height * 0.095f, M4HitZone.Zone.Body, health, false);
        Add(neck, head, height * 0.085f, M4HitZone.Zone.Head, health, true);
        foreach (var (upper, lower, end) in new[] {
            (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand),
            (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand) })
        {
            Add(B(upper), B(lower), height * 0.045f, M4HitZone.Zone.Limb, health, false);
            Add(B(lower), B(end), height * 0.04f, M4HitZone.Zone.Limb, health, false);
        }
        foreach (var (upper, lower, end) in new[] {
            (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
            (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot) })
        {
            Add(B(upper), B(lower), height * 0.06f, M4HitZone.Zone.Limb, health, false);
            Add(B(lower), B(end), height * 0.05f, M4HitZone.Zone.Limb, health, false);
        }
    }

    // Generic iskelette kemik adları (önce gelen önceliklidir). IK/kontrol kemikleri (Ctrl, Effector, IK) sayılmaz.
    private static readonly Dictionary<HumanBodyBones, string[]> Names = new Dictionary<HumanBodyBones, string[]>
    {
        { HumanBodyBones.Hips, new[] { "Hips", "Pelvis" } },
        { HumanBodyBones.Chest, new[] { "Spine2", "Spine1", "Chest" } },
        { HumanBodyBones.Neck, new[] { "Neck" } },
        { HumanBodyBones.Head, new[] { "Head" } },
        { HumanBodyBones.LeftUpperArm, new[] { "LeftArm", "Arm1.L", "UpperArm.L", "UpperArm_L" } },
        { HumanBodyBones.LeftLowerArm, new[] { "LeftForeArm", "Arm2.L", "ForeArm.L", "LowerArm.L" } },
        { HumanBodyBones.LeftHand, new[] { "LeftHand", "Hand.L", "Hand_L" } },
        { HumanBodyBones.RightUpperArm, new[] { "RightArm", "Arm1.R", "UpperArm.R", "UpperArm_R" } },
        { HumanBodyBones.RightLowerArm, new[] { "RightForeArm", "Arm2.R", "ForeArm.R", "LowerArm.R" } },
        { HumanBodyBones.RightHand, new[] { "RightHand", "Hand.R", "Hand_R" } },
        { HumanBodyBones.LeftUpperLeg, new[] { "LeftUpLeg", "Leg1.L", "Thigh.L", "UpperLeg.L" } },
        { HumanBodyBones.LeftLowerLeg, new[] { "LeftLeg", "Leg2.L", "Shin.L", "LowerLeg.L" } },
        { HumanBodyBones.LeftFoot, new[] { "LeftFoot", "Leg3.L", "Foot.L" } },
        { HumanBodyBones.RightUpperLeg, new[] { "RightUpLeg", "Leg1.R", "Thigh.R", "UpperLeg.R" } },
        { HumanBodyBones.RightLowerLeg, new[] { "RightLeg", "Leg2.R", "Shin.R", "LowerLeg.R" } },
        { HumanBodyBones.RightFoot, new[] { "RightFoot", "Leg3.R", "Foot.R" } },
    };

    private Transform FindByName(HumanBodyBones b)
    {
        if (!Names.TryGetValue(b, out string[] candidates)) return null;
        Transform[] all = GetComponentsInChildren<Transform>(true);
        foreach (string c in candidates)
            foreach (Transform t in all)
            {
                string n = t.name;
                if (n.Contains("Ctrl") || n.Contains("Effector") || n.Contains("IK")) continue;
                if (n == c || n.EndsWith("_" + c) || n.EndsWith(":" + c)) return t;
            }
        return null;
    }

    // İskeletsiz model: dünya kutusu canavarın yönünde ikiye bölünür, önü kafa (%30), arkası gövde.
    private void BuildFromBounds(M4MonsterHealth health)
    {
        Bounds b = WorldBounds();
        Vector3 local = transform.InverseTransformVector(b.size);
        Vector3 size = new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
        Vector3 center = transform.InverseTransformPoint(b.center);
        float headLength = size.z * 0.3f;
        Box("Kafa", center + Vector3.forward * (size.z - headLength) * 0.5f, new Vector3(size.x * 0.8f, size.y, headLength), M4HitZone.Zone.Head, health);
        Box("Govde", center - Vector3.forward * headLength * 0.5f, new Vector3(size.x, size.y, size.z - headLength), M4HitZone.Zone.Body, health);
    }

    private void Add(Transform from, Transform to, float radius, M4HitZone.Zone zone, M4MonsterHealth health, bool sphere)
    {
        if (from == null || to == null) return;
        GameObject go = new GameObject(zone + "_" + from.name);
        go.transform.SetParent(root, false);
        Collider c;
        if (sphere) c = go.AddComponent<SphereCollider>();
        else c = go.AddComponent<CapsuleCollider>();
        c.isTrigger = true;
        M4HitZone z = go.AddComponent<M4HitZone>();
        z.zone = zone;
        z.owner = health;
        segments.Add(new Segment { from = from, to = to, box = go.transform, radius = radius, sphere = sphere });
    }

    private void Box(string name, Vector3 localCenter, Vector3 size, M4HitZone.Zone zone, M4MonsterHealth health)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(root, false);
        BoxCollider c = go.AddComponent<BoxCollider>();
        c.isTrigger = true;
        c.center = localCenter;
        c.size = size;
        M4HitZone z = go.AddComponent<M4HitZone>();
        z.zone = zone;
        z.owner = health;
    }

    void LateUpdate()                                                       // Kemikler bu karede yerini aldıktan sonra
    {
        foreach (Segment s in segments)
        {
            Vector3 a = s.from.position, b = s.to.position;
            Vector3 axis = b - a;
            float length = axis.magnitude;
            if (length < 1e-4f) continue;
            if (s.sphere)
            {
                // kafa: boyun → kafa kemiğinin ötesinde, kafatasının ortası
                s.box.position = b + axis / length * s.radius * 0.6f;
                ((SphereCollider)Col(s)).radius = s.radius;
                continue;
            }
            s.box.SetPositionAndRotation((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, axis));
            CapsuleCollider c = (CapsuleCollider)Col(s);
            c.direction = 1;
            c.radius = s.radius;
            c.height = length + s.radius;                                   // Eklem yerlerinde boşluk kalmasın
        }
    }

    private static Collider Col(Segment s) => s.box.GetComponent<Collider>();

    private float Height()
    {
        Bounds b = WorldBounds();
        return Mathf.Max(0.5f, b.size.y);
    }

    private Bounds WorldBounds()
    {
        Bounds b = new Bounds(transform.position, Vector3.zero);
        bool first = true;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (first) { b = r.bounds; first = false; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }
}
