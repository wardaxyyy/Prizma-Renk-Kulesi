using System;
using UnityEngine;

/// <summary>
/// Oyunun ana mekaniği: oyuncunun rengi. Q/E ile renkler arasında döner, 1-2-3 ile doğrudan seçilir.
/// Renk değişince static bir event yayınlanır; platformlar ve HUD bu event'i dinler.
/// Böylece PlayerColor kimin dinlediğini bilmek zorunda kalmaz.
/// </summary>
public class PlayerColor : MonoBehaviour
{
    public static PlayerColor Instance { get; private set; }
    public static event Action<ColorType> ColorChanged;

    [SerializeField] ColorType startColor = ColorType.Kirmizi;

    [Header("Referanslar")]
    public SpriteRenderer bodyRenderer;
    public Collider2D bodyCollider;

    public ColorType Current { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        SetColor(startColor);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

        // GetKeyDown: tuşa basıldığı karede yalnızca 1 kez true döner (Hafta 5)
        if (Input.GetKeyDown(KeyCode.E)) Cycle(1);
        else if (Input.GetKeyDown(KeyCode.Q)) Cycle(-1);
        else if (Input.GetKeyDown(KeyCode.Alpha1)) SetColor(ColorType.Kirmizi);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) SetColor(ColorType.Yesil);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) SetColor(ColorType.Mavi);
    }

    void Cycle(int direction)
    {
        int count = ColorPalette.PlayableColorCount;
        int next = ((int)Current + direction + count) % count; // negatif yönde de sarmalar
        SetColor((ColorType)next);
    }

    public void SetColor(ColorType color)
    {
        if (color != Current) Sfx.Play(SfxType.Color); // açılıştaki ilk atamada ses çıkmasın
        Current = color;
        bodyRenderer.color = ColorPalette.ToColor(color);
        ColorChanged?.Invoke(color);
    }
}
