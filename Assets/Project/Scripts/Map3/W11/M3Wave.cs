using UnityEngine;

[System.Serializable]
public class M3Wave
{
    [Min(0)] public float startTime = 10f;
    [Min(1)] public int count = 1;
    [Min(0.1f)] public float speed = 3f;
}
