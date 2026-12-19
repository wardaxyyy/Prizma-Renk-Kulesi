using TMPro;
using UnityEngine;

/// <summary>
/// Kulede önceki oyunlarda ulaşılan en yüksek noktayı gösteren yarı saydam altın çizgi ve "REKOR" etiketi.
/// Oyuncuya geçmesi gereken somut bir hedef verir. GameManager oyun başında bir kez oluşturur.
/// </summary>
public static class RecordLine
{
    public const string ObjectName = "RekorCizgisi";
    static readonly Color Gold = new Color(1f, 0.84f, 0.35f, 0.45f);

    public static GameObject Spawn(float y)
    {
        Camera cam = Camera.main;
        float width = cam.orthographicSize * cam.aspect * 2f;

        var line = new GameObject(ObjectName);
        line.transform.position = new Vector3(cam.transform.position.x, y, 0f);
        // Pixel sprite 0.125 birim: x ölçeği ekran genişliğine, y ölçeği 1 oyun pikseline (0.0625) ayarlanır
        line.transform.localScale = new Vector3(width / 0.125f, 0.5f, 1f);
        SpriteRenderer sr = line.AddComponent<SpriteRenderer>();
        sr.sprite = PaintBurst.Pixel;
        sr.color = Gold;
        sr.sortingOrder = 5;

        var label = new GameObject("Etiket");
        label.transform.position = new Vector3(cam.transform.position.x - width / 2f + 1.2f, y + 0.3f, 0f);
        TextMeshPro text = label.AddComponent<TextMeshPro>();
        text.text = "REKOR";
        text.fontSize = 3f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Gold;
        text.sortingOrder = 5;
        label.transform.SetParent(line.transform, true); // ölçeklenmiş çizginin altında dünya konumunu koru

        return line;
    }
}
