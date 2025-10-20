using UnityEngine;
using DG.Tweening;
using System.Collections.Generic;
using UnityEngine.UI;

public class FallingSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [SerializeField] private RectTransform canvasRect;
    [SerializeField] private List<RectTransform> prefabs;
    [SerializeField] private int poolSize = 30;
    [SerializeField] private float fallDuration = 3f;
    [SerializeField] private Vector2 randomScaleRange = new Vector2(0.5f, 1.5f);
    [SerializeField] private int maxConcurrentObjects = 10;

    [Header("Button Control")]
    [SerializeField] private Button mainButton; // 🎯 Buradan başlasın spawn

    [Header("Rain Growth Settings")]
    [SerializeField] private float rainIncreasePerClick = 0.1f;
    [SerializeField] private float rainDecreaseSpeed = 0.05f;
    [SerializeField] private float minSpawnInterval = 0.1f;
    [SerializeField] private float maxSpawnInterval = 2f;
    [SerializeField] private float rainStartThreshold = 0.3f;
    [SerializeField] private float maxRainPower = 1f;

    private List<RectTransform> pool = new List<RectTransform>();
    private float spawnTimer;
    private float rainPower = 0f;
    private int activeObjects = 0;

    void Start()
    {
        // Object pool
        for (int i = 0; i < poolSize; i++)
        {
            int index = Random.Range(0, prefabs.Count);
            RectTransform obj = Instantiate(prefabs[index], canvasRect);
            obj.gameObject.SetActive(false);
            pool.Add(obj);
        }

        // Buton klik eventini qoş
        if (mainButton != null)
        {
            mainButton.onClick.AddListener(OnButtonClick);
        }
    }

    void Update()
    {
        // Klik olunmadıqda — yağış gücünü tədricən azaldırıq
        rainPower = Mathf.Lerp(rainPower, 0f, Time.deltaTime * rainDecreaseSpeed);

        // 🌧️ Əgər yağış gücü müəyyən həddi keçməyibsə — spawn etmirik
        if (rainPower < rainStartThreshold)
            return;

        // Spawn intervalı yağış gücünə görə
        float spawnInterval = Mathf.Lerp(maxSpawnInterval, minSpawnInterval, rainPower);

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval && activeObjects < maxConcurrentObjects)
        {
            spawnTimer = 0f;
            SpawnRain();
        }
    }

    void OnButtonClick()
    {
        // Butona hər klikdə yağış gücünü artır
        rainPower = Mathf.Min(rainPower + rainIncreasePerClick, maxRainPower);
    }

    void SpawnRain()
    {
        RectTransform obj = null;
        foreach (var pooled in pool)
        {
            if (!pooled.gameObject.activeSelf)
            {
                obj = pooled;
                break;
            }
        }
        if (obj == null) return;

        activeObjects++;

        // Random ölçü
        float scale = Random.Range(randomScaleRange.x, randomScaleRange.y);
        obj.localScale = Vector3.one * scale;

        // Random başlanğıc mövqeyi
        float x = Random.Range(-canvasRect.rect.width / 2f, canvasRect.rect.width / 2f);
        float yStart = canvasRect.rect.height / 2f + 100f;
        float yEnd = -canvasRect.rect.height / 2f - 100f;

        obj.anchoredPosition = new Vector2(x, yStart);
        obj.gameObject.SetActive(true);

        // DOTween ilə aşağı düşmə
        obj.DOAnchorPosY(yEnd, fallDuration)
            .SetEase(Ease.InQuad)
            .OnComplete(() =>
            {
                obj.gameObject.SetActive(false);
                activeObjects--;
            });
    }
}
