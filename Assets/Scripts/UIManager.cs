using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [Header("Center (Big Click)")]
    [SerializeField] private Button rightSoldierButton;
    [SerializeField] private Button leftGeneratorButton;
    [SerializeField] private Button mapOpenButton;

    [SerializeField] private Animator rightSoldierAnimator;
    [SerializeField] private Animator leftGeneratorAnimator;
    [SerializeField] private Animator mapOpenAnimator;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void PlayRightSoldierAnimation()
    {
        if (rightSoldierAnimator != null)
        {
            rightSoldierAnimator.SetTrigger("Click");
        }
    }
    public void PlayLeftGeneratorAnimation()
    {
        if (leftGeneratorAnimator != null)
        {
            leftGeneratorAnimator.SetTrigger("Click");
        }
    }
    public void PlayMapOpenAnimation()
    {
        if (mapOpenAnimator != null)
        {
            mapOpenAnimator.SetTrigger("Click");
        }
    }

}
