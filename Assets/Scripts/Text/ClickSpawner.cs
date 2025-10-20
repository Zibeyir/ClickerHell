using UnityEngine;
using UnityEngine.UI;

public class ClickSpawner : MonoBehaviour
{
    [SerializeField] private FlyingTextPool textPool;
    [SerializeField] private int clickValue = 1;
    [SerializeField] private Canvas canvas;

    private Button clickButton;

    private void Awake()
    {
        clickButton = GetComponent<Button>();
        clickButton.onClick.AddListener(ClickTextAnime);
    }
    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            
        }
    }
    public void ClickTextAnime()
    {
        Vector2 clickPosition;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvas.transform as RectTransform,
            Input.mousePosition,
            canvas.worldCamera,
            out clickPosition
        );

        // Klik yerində text göstər
        textPool.ShowText("+" + clickValue, clickPosition);
    }
}
