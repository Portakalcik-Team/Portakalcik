using UnityEngine;

public class M10ScorePopup : MonoBehaviour
{
    private string popupText = "+5";
    private Color popupColor = new Color(1f, 0.85f, 0.15f);
    private int fontSize = 28;
    private float lifetime = 1.15f;
    private float elapsed = 0f;
    private Vector3 startPos;

    public static void Spawn(Vector3 worldPos, string text, Color color, int size = 28)
    {
        GameObject obj = new GameObject("M10ScorePopup");
        obj.transform.position = worldPos;
        M10ScorePopup popup = obj.AddComponent<M10ScorePopup>();
        popup.popupText = text;
        popup.popupColor = color;
        popup.fontSize = size;
        popup.startPos = worldPos;
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        transform.position = startPos + Vector3.up * (elapsed * 1.4f);

        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
        }
    }

    void OnGUI()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 screenPos = cam.WorldToScreenPoint(transform.position);
        if (screenPos.z <= 0f) return;

        float alpha = 1f - Mathf.Clamp01((elapsed - lifetime * 0.45f) / (lifetime * 0.55f));
        float x = screenPos.x - 60f;
        float y = Screen.height - screenPos.y - 20f;

        GUIStyle style = new GUIStyle
        {
            fontSize = fontSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };

        GUIStyle shadow = new GUIStyle(style);
        shadow.normal.textColor = new Color(0f, 0f, 0f, alpha * 0.85f);
        GUI.Label(new Rect(x + 2f, y + 2f, 120f, 40f), popupText, shadow);

        Color c = popupColor;
        c.a = alpha;
        style.normal.textColor = c;
        GUI.Label(new Rect(x, y, 120f, 40f), popupText, style);
    }
}
