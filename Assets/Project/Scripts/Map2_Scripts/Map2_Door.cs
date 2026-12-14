using UnityEngine;

// On a shortcut door: stays shut until the monster that guards it is gone.
public class Map2_Door : MonoBehaviour
{
    [SerializeField] private Transform[] wings;        // the two door leaves (front and back); pivot = hinge
    [SerializeField] private float openAngle = 100f;   // degrees
    [SerializeField] private float turnSpeed = 90f;    // degrees per second
    [SerializeField] private Collider shut;            // one block: nobody gets through
    [SerializeField] private Collider[] sides;         // the bricks left and right of the open doorway

    private AudioSource voice;
    private float left;   // degrees still to turn

    void Start()
    {
        voice = GetComponent<AudioSource>();
    }

    // Map2_MonsterHealth calls this
    public void Open()
    {
        left = openAngle;
        shut.enabled = false;
        foreach (Collider side in sides) side.enabled = true;
        voice.Play();
    }

    void Update()
    {
        if (left <= 0f) return;
        float step = Mathf.Min(turnSpeed * Time.deltaTime, left);
        left -= step;
        foreach (Transform wing in wings) wing.Rotate(0f, step, 0f, Space.World);
    }
}
