using UnityEngine;

// Animasyonu olmayan humanoid model (ör. Mutant 1, ana karakter) için koddan duruş:
// kollar T/A-pozundan aşağı iner, gövdeye nefes alma ve hafif sallanma gelir.
// Animator'da controller yoksa kemikler serbesttir, biz döndürürüz.
public class M4CreaturePose : MonoBehaviour                                 // Humanoid modele eklenen duruş scripti
{
    [SerializeField] private float armOut = 15f;                            // Kol dikeyden kaç derece yana açık dursun
    [SerializeField] private float hunch = 12f;                             // Gövde öne ne kadar eğilsin (kambur, saldırgan duruş)
    [SerializeField] private float swaySpeed = 1.3f;                        // Nefes / sallanma hızı

    private Transform leftArm, rightArm, leftElbow, rightElbow, spine, head;
    private Quaternion leftRest, rightRest, spineRest, headRest;
    private float phase;                                                    // Her model farklı anda nefes alsın

    void Start()                                                            // Oyun başlayınca bir kez çalışır
    {
        Animator animator = null;
        foreach (Animator a in GetComponentsInChildren<Animator>())          // Kökteki başka (humanoid olmayan) Animator'ı atla
            if (animator == null && a.isHuman) animator = a;
        if (animator == null) { enabled = false; return; }                  // Humanoid değilse kemik adları bilinmez

        leftArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        rightArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        leftElbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        rightElbow = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        spine = animator.GetBoneTransform(HumanBodyBones.Spine);
        head = animator.GetBoneTransform(HumanBodyBones.Head);
        if (leftArm != null) leftRest = leftArm.localRotation;
        if (rightArm != null) rightRest = rightArm.localRotation;
        if (spine != null) spineRest = spine.localRotation;
        if (head != null) headRest = head.localRotation;
        phase = Random.value * 10f;
    }

    void LateUpdate()                                                       // Animator'dan sonra: kemikleri biz ayarlarız
    {
        float t = Time.time * swaySpeed + phase;
        float breath = Mathf.Sin(t) * 3f;                                   // ±3° nefes
        Vector3 fwd = transform.forward, right = transform.right;

        // gövde ve baş: modelin eksenlerine göre küçük dönüşler
        Turn(spine, spineRest, Quaternion.AngleAxis(hunch + breath, right) * Quaternion.AngleAxis(Mathf.Sin(t * 0.5f) * 4f, fwd));
        Turn(head, headRest, Quaternion.AngleAxis(Mathf.Sin(t * 0.7f) * 8f, Vector3.up));
        // kollar: başlangıç pozu ne olursa olsun omuzdan dirseğe giden yön aşağı-yana baksın
        Vector3 down = -transform.up;
        Aim(leftArm, leftElbow, leftRest, Quaternion.AngleAxis(-(armOut + breath), fwd) * down);
        Aim(rightArm, rightElbow, rightRest, Quaternion.AngleAxis(armOut + breath, fwd) * down);
    }

    private static void Turn(Transform bone, Quaternion rest, Quaternion worldDelta)
    {
        if (bone == null) return;
        bone.localRotation = rest;
        bone.rotation = worldDelta * bone.rotation;
    }

    private static void Aim(Transform bone, Transform end, Quaternion rest, Vector3 target)
    {
        if (bone == null || end == null) return;
        bone.localRotation = rest;
        bone.rotation = Quaternion.FromToRotation(end.position - bone.position, target) * bone.rotation;
    }
}
