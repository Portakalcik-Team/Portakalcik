using UnityEngine;

public class M10SwayStart : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private string stateName = "Agac_Sallan";
    [SerializeField] private float minSpeed = 0.8f;
    [SerializeField] private float maxSpeed = 1.2f;

    void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
    }

    void Start()
    {
        ApplyRandomStart();
    }

    /// <summary>
    /// Configures the sway animator target and randomizes phase and playback speed.
    /// </summary>
    public void Configure(Animator targetAnimator, string clipStateName, float minPlaybackSpeed = 0.8f, float maxPlaybackSpeed = 1.2f)
    {
        animator = targetAnimator != null ? targetAnimator : GetComponent<Animator>();
        stateName = clipStateName;
        minSpeed = minPlaybackSpeed;
        maxSpeed = maxPlaybackSpeed;

        if (Application.isPlaying)
        {
            ApplyRandomStart();
        }
    }

    private void ApplyRandomStart()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null) return;

        if (!animator.isInitialized) animator.Rebind();
        animator.Play(stateName, 0, Random.value);
        animator.speed = Random.Range(minSpeed, maxSpeed);
    }
}
