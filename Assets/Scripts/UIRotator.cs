using UnityEngine;
using UnityEngine.UI;

public class UIRotator : MonoBehaviour
{
    [Header("Rotation Settings")]
    [SerializeField] private float baseSpeed = 5f;          // Başlanğıc sürət
    [SerializeField] private float maxSpeed = 200f;         // Maksimum sürət
    [SerializeField] private float acceleration = 20f;      // Button basıldıqda artım
    [SerializeField] private float deceleration = 10f;      // Dayananda azalma

    [Header("Fade Settings")]
    [SerializeField] private Image targetImage;             // Fade olacaq Image
    [SerializeField] private Button triggerButton;          // Basılacaq Button
    [SerializeField] private float maxAlpha = 1f;           // Maksimum şəffaflıq (tam görünür)
    [SerializeField] private float fadeInSpeed = 1f;        // Fade-in sürəti
    [SerializeField] private float fadeOutDelay = 3f;       // Nə qədər müddət sonra fade-out başlasın
    [SerializeField] private float fadeOutSpeed = 0.5f;     // Fade-out sürəti

    private RectTransform rectTransform;
    private float currentSpeed;
    private float targetSpeed;
    private float currentAlpha;
    private float lastPressTime;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        currentSpeed = baseSpeed;
        targetSpeed = baseSpeed;

        if (targetImage != null)
            currentAlpha = targetImage.color.a;

        if (triggerButton != null)
            triggerButton.onClick.AddListener(OnButtonPressed);
    }

    void OnButtonPressed()
    {
        // Hər basışda rotasiya sürəti artır
        targetSpeed = Mathf.Min(targetSpeed + acceleration, maxSpeed);

        // Fade in üçün vaxt yadda saxla
        lastPressTime = Time.time;
    }

    void Update()
    {
        // Rotasiya sürətini tədricən yumşaq şəkildə dəyişdir
        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * 2f);

        // Əgər uzun müddət basılmayıbsa — yavaşlayır
        if (Time.time - lastPressTime > 1f)
            targetSpeed = Mathf.Lerp(targetSpeed, baseSpeed, Time.deltaTime * deceleration);

        // Fırlanma
        rectTransform.Rotate(0f, 0f, currentSpeed * Time.deltaTime);

        // Fade idarəsi
        HandleFade();
    }

    private void HandleFade()
    {
        if (targetImage == null)
            return;

        Color color = targetImage.color;

        // Əgər son klikdən fadeOutDelay qədər vaxt keçməyibsə — fade-in et
        if (Time.time - lastPressTime < fadeOutDelay)
        {
            currentAlpha = Mathf.Lerp(currentAlpha, maxAlpha, Time.deltaTime * fadeInSpeed);
        }
        else
        {
            // Fade-out mərhələsi
            currentAlpha = Mathf.Lerp(currentAlpha, 0f, Time.deltaTime * fadeOutSpeed);
        }

        color.a = currentAlpha;
        targetImage.color = color;
    }
}
