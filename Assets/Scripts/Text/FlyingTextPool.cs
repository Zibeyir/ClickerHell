using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class FlyingTextPool : MonoBehaviour
{
    [SerializeField] private FlyingText prefab;
    [SerializeField] private int poolSize = 10;
    [SerializeField] private RectTransform parentCanvas;

    private List<FlyingText> pool = new List<FlyingText>();

    void Start()
    {
        for (int i = 0; i < poolSize; i++)
        {
            FlyingText ft = Instantiate(prefab, parentCanvas);
            ft.gameObject.SetActive(false);
            pool.Add(ft);
        }
    }

    public void ShowText(string text, Vector2 position)
    {
        foreach (var ft in pool)
        {
            if (!ft.gameObject.activeSelf)
            {
                ft.Activate(text, position);
                return;
            }
        }

        // Əgər hamısı işləkdirsə, yenisini yarat
        FlyingText newFt = Instantiate(prefab, parentCanvas);
        newFt.Activate(text, position);
        pool.Add(newFt);
    }
}
