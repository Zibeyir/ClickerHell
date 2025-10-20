using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections.Generic;

public class UITransitionController : MonoBehaviour
{
    [Header("UI Groups (RectTransform lists)")]
    [SerializeField] private List<RectTransform> rightGroup;
    [SerializeField] private List<RectTransform> leftGroup;
    [SerializeField] private List<RectTransform> upGroup;
    [SerializeField] private List<RectTransform> downGroup;

    [Header("Fade Out UI Group")]
    [SerializeField] private List<CanvasGroup> fadeOutGroup; // Fade-out olacaq elementlər

    [Header("Fade Canvas (shows after move)")]
    [SerializeField] private CanvasGroup fadeCanvas;
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("UI Animation Settings")]
    [SerializeField] private float moveDistance = 500f;
    [SerializeField] private float moveDuration = 0.5f;
    [SerializeField] private Ease moveEase = Ease.InOutSine;

    [Header("Buttons")]
    [SerializeField] private Button mainButton;
    [SerializeField] private Button backButton;

    private Dictionary<RectTransform, Vector2> originalPositions = new Dictionary<RectTransform, Vector2>();

    void Start()
    {
        SaveOriginalPositions();

        fadeCanvas.alpha = 0f;
        fadeCanvas.gameObject.SetActive(false);

        if (mainButton != null)
            mainButton.onClick.AddListener(PlayTransition);

        if (backButton != null)
            backButton.onClick.AddListener(BackTransition);
    }

    void SaveOriginalPositions()
    {
        void SaveList(List<RectTransform> list)
        {
            foreach (var rect in list)
            {
                if (rect != null && !originalPositions.ContainsKey(rect))
                    originalPositions.Add(rect, rect.anchoredPosition);
            }
        }

        SaveList(rightGroup);
        SaveList(leftGroup);
        SaveList(upGroup);
        SaveList(downGroup);
    }

    void PlayTransition()
    {
        // Bütün animasiyaları tək sequence içində idarə edirik
        Sequence seq = DOTween.Sequence();

        AddMoveSequence(seq, rightGroup, Vector2.right * moveDistance);
        AddMoveSequence(seq, leftGroup, Vector2.left * moveDistance);
        AddMoveSequence(seq, upGroup, Vector2.up * moveDistance);
        AddMoveSequence(seq, downGroup, Vector2.down * moveDistance);

        // Fade-out olan elementlər
        foreach (var cg in fadeOutGroup)
        {
            if (cg == null) continue;
            seq.Join(cg.DOFade(0f, fadeDuration));
        }

        // Hərəkətlər və fade-out bitəndə — əsas canvas fade-in
        seq.OnComplete(() =>
        {
            fadeCanvas.gameObject.SetActive(true);
            fadeCanvas.alpha = 0f;
            fadeCanvas.DOFade(1f, fadeDuration).SetEase(Ease.InOutSine);
        });
    }

    void BackTransition()
    {
        // Əvvəl əsas canvas fade-out
        fadeCanvas.DOFade(0f, fadeDuration)
            .SetEase(Ease.InOutSine)
            .OnComplete(() =>
            {
                fadeCanvas.gameObject.SetActive(false);

                // UI-ləri geri qaytar
                foreach (var kvp in originalPositions)
                {
                    kvp.Key.DOAnchorPos(kvp.Value, moveDuration).SetEase(moveEase);
                }

                // Fade-out qrupunu fade-in et
                foreach (var cg in fadeOutGroup)
                {
                    if (cg == null) continue;
                    cg.DOFade(1f, fadeDuration);
                }
            });
    }

    void AddMoveSequence(Sequence seq, List<RectTransform> list, Vector2 direction)
    {
        foreach (var rect in list)
        {
            if (rect == null) continue;
            seq.Join(rect.DOAnchorPos(rect.anchoredPosition + direction, moveDuration).SetEase(moveEase));
        }
    }
}
