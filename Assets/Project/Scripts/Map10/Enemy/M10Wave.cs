using System;

/// <summary>
/// Zorluk eğrisinin bir dalga satırı: ne zaman, kaç canavar, hangi hızda çıkacak.
/// </summary>
[Serializable]
public class M10Wave
{
    public float startTime = 10f;
    public int count = 2;
    public float speed = 3.1f;

    public M10Wave() { }

    public M10Wave(float startTime, int count, float speed)
    {
        this.startTime = startTime;
        this.count = count;
        this.speed = speed;
    }
}
