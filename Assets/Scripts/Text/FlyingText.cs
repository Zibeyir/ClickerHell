using UnityEngine;
using TMPro;
using DG.Tweening;

public class FlyingText : MonoBehaviour
{
    [Header("Animation Settings")]
    public TextMeshProUGUI textMesh;
    public float moveDistance = 150f;       // Üstə doğru məsafə
    public float sideOffset = 80f;          // Sağ/sol yayılma
    public float lifetime = 1.5f;           // Effektin müddəti
    public float fallDistance = 60f;        // Düşmə məsafəsi
    public Ease moveEase = Ease.OutQuad;    // Hərəkət easing
    public Ease fallEase = Ease.InQuad;     // Düşmə easing

    private RectTransform rectTransform;
    private Color startColor;
    private Sequence seq;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (textMesh != null)
            startColor = textMesh.color;
    }

    public void Activate(string text, Vector2 startPosition)
    {
        gameObject.SetActive(true);
        rectTransform.anchoredPosition = startPosition;
        textMesh.text = "+"+ (EvolutionClickerManager.clickPowerLevel+1);
        textMesh.color = startColor;

        // Əvvəlki animasiyanı dayandır
        seq?.Kill();

        // Random istiqamət (sağa və ya sola)
        float horizontalOffset = Random.Range(-sideOffset, sideOffset);
        Vector2 peakPos = startPosition + new Vector2(horizontalOffset, moveDistance);
        Vector2 endPos = peakPos + new Vector2(0f, -fallDistance);

        seq = DOTween.Sequence();

        // 1️⃣ Yuxarı qalxış (və azca sağa/sola)
        seq.Append(rectTransform.DOAnchorPos(peakPos, lifetime * 0.6f).SetEase(moveEase));

        // 2️⃣ Düşmə (azca aşağı)
        seq.Append(rectTransform.DOAnchorPos(endPos, lifetime * 0.4f).SetEase(fallEase));

        // 3️⃣ Fade out (şəffaflaşma)
        //textMesh.DOFade(0f, lifetime * 0.8f).SetEase(Ease.OutSine);

        // Bitəndə deaktiv et
        seq.OnComplete(() =>
        {
            gameObject.SetActive(false);
        });
    }

    void OnDisable()
    {
        seq?.Kill();
    }
}
