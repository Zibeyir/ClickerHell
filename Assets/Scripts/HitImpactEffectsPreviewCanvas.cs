using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class HitImpactEffectsPreviewCanvas : MonoBehaviour
{
    [Header("References")]
    public RectTransform particlesPool; // Canvas (World Space)
    public Camera mainCamera;

    [Header("Spawn Control")]
    public float spawnCooldown = 0.3f;
    public int poolSizePerEffect = 5;

    public List<List<GameObject>> effectPools;
    public List<GameObject> effectPrefabs;
    public int hitIndex;
    public float lastSpawnTime;
    int nextIndex=0;  
    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        hitIndex = 0;
        lastSpawnTime = -spawnCooldown;

        InitializePools();
    }

    void Update()
    {
        //if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
        //    PreviousHit();
        //else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
        //    NextHit();

        //if (Input.GetMouseButtonDown(0))
        //{
        //    if (!EventSystem.current.IsPointerOverGameObject())
        //        SpawnFromScreenPoint(Input.mousePosition);
        //}
    }

    void InitializePools()
    {
        effectPools = new List<List<GameObject>>();
        effectPrefabs = new List<GameObject>();

        // ⚠️ Əvvəlcə orijinal child-ları sabit siyahıya al
        for (int i = 0; i < particlesPool.childCount; i++)
        {
            effectPrefabs.Add(particlesPool.GetChild(i).gameObject);
        }

        // Sonra pool yarat
        foreach (var prefab in effectPrefabs)
        {
            List<GameObject> newPool = new List<GameObject>();

            for (int j = 0; j < poolSizePerEffect; j++)
            {
                GameObject obj = Instantiate(prefab, particlesPool);
                obj.name = prefab.name + "_Pooled_" + j;
                obj.SetActive(false);
                newPool.Add(obj);
            }

            effectPools.Add(newPool);
            prefab.SetActive(false); // orijinal prefab-ı gizlət

        }
    }

    public void NextHit()
    {
        hitIndex = (hitIndex + 1) % effectPools.Count;
        //Debug.Log($"Selected Effect Index: {hitIndex}");
    }

    public void PreviousHit()
    {
        hitIndex--;
        if (hitIndex < 0)
            hitIndex = effectPools.Count - 1;

        //Debug.Log($"Selected Effect Index: {hitIndex}");
    }

    public void SpawnFromButton()
    {
        SpawnFromScreenPoint(Input.mousePosition);
        nextIndex++;
        if (nextIndex >= 20)
        {
            nextIndex = 0;
            NextHit();
        }
    }

    private void SpawnFromScreenPoint(Vector3 screenPos)
    {
        if (Time.time - lastSpawnTime < spawnCooldown)
            return;

        lastSpawnTime = Time.time;

        GameObject effect = GetPooledObject(hitIndex);
        if (effect == null)
            return;

        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
            particlesPool,
            screenPos,
            mainCamera,
            out Vector3 worldPos))
        {
            effect.transform.position = worldPos;
            effect.SetActive(true);
        }
    }

    private GameObject GetPooledObject(int effectType)
    {
        List<GameObject> pool = effectPools[effectType];

        foreach (var obj in pool)
        {
            if (!obj.activeInHierarchy)
                return obj;
        }

        return null;
    }
}
