using UnityEngine;

// Oyuncunun hasar sesi: her darbede listedeki bir sonraki ses çalar, liste bitince başa döner.
public class M4PlayerVoice : MonoBehaviour                                  // Oyuncuya eklenir
{
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip[] hurt;                              // hasar_01, hasar_02, ... sırayla
    [SerializeField] private float volume = 0.9f;

    private int next;

    public bool PlayHurt()
    {
        if (source == null || hurt == null || hurt.Length == 0) return false;
        source.PlayOneShot(hurt[next], volume);
        next = (next + 1) % hurt.Length;
        return true;
    }
}
