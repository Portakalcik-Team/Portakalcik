using UnityEngine;

// Bazuka tutuşu: karakterin sağ eli bazukanın arka kabzasına (Grip_Primary), sol eli ön kabzasına (Grip_Support) uzanır.
// İki kemikli basit IK: omuz → dirsek → bilek; dirsek aşağı ve dışa doğru büküler. Birinci şahısta gövde görünmez ama
// gölgesi düşer: gölgede de kollar bazukayı tutar. M4CreaturePose'dan sonra çalışır (onun kol pozunu ezer).
[DefaultExecutionOrder(50)]
public class M4BazookaHold : MonoBehaviour                                  // Karakter modeline (Visual/Karakter) eklenir
{
    [SerializeField] private Transform rightGrip;                           // Grip_Primary_Transform
    [SerializeField] private Transform leftGrip;                            // Grip_Support_Transform

    private Transform rUpper, rLower, rHand, lUpper, lLower, lHand;

    void Start()
    {
        foreach (Animator a in GetComponentsInChildren<Animator>(true))
        {
            if (!a.isHuman) continue;
            rUpper = a.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rLower = a.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rHand = a.GetBoneTransform(HumanBodyBones.RightHand);
            lUpper = a.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            lLower = a.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            lHand = a.GetBoneTransform(HumanBodyBones.LeftHand);
            break;
        }
    }

    void LateUpdate()
    {
        if (rightGrip != null) Reach(rUpper, rLower, rHand, rightGrip.position, transform.right);
        if (leftGrip != null) Reach(lUpper, lLower, lHand, leftGrip.position, -transform.right);
    }

    private void Reach(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 side)
    {
        if (upper == null || lower == null || hand == null) return;
        float a = Vector3.Distance(upper.position, lower.position);         // üst kol
        float b = Vector3.Distance(lower.position, hand.position);          // ön kol
        Vector3 toTarget = target - upper.position;
        float c = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.01f);
        Vector3 dir = toTarget.normalized;

        // dirsek: omuz–hedef çizgisinden aşağı ve dışa doğru
        Vector3 pole = (Vector3.down + side * 0.6f).normalized;
        Vector3 bend = Vector3.ProjectOnPlane(pole, dir).normalized;
        float along = (a * a - b * b + c * c) / (2f * c);                   // kosinüs teoremi
        float up = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        Vector3 elbow = upper.position + dir * along + bend * up;

        upper.rotation = Quaternion.FromToRotation(lower.position - upper.position, elbow - upper.position) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, upper.position + dir * c - lower.position) * lower.rotation;
    }
}
