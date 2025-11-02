using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MapCities : MonoBehaviour
{
    [SerializeField] private List<CanvasGroup> cities;
    [SerializeField] private Button Worldutton; 
    [SerializeField] private EvolutionClickerManager evolutionClickerManager;

    private void Start()
    {
        Worldutton.onClick.AddListener(WorldMapButton);
        for (int i = 0; i < evolutionClickerManager.config.territoryIcons.Count; i++)
        {
            cities[i].gameObject.GetComponent<Image>().sprite = evolutionClickerManager.config.territoryIcons[i];
        }
    }
    public void OpenMap()
    {
        gameObject.SetActive(true);
        SoundSwitcher.Instance.PlayIfIdle(SoundType.MainSound);

    }

    public void WorldMapButton()
    {

        for (int i = 0; i < evolutionClickerManager.territories.Count; i++)
        {
            //Debug.Log("City " + i + " claimed: " + evolutionClickerManager.territories[i].claimed);
            //if (evolutionClickerManager.territories[i].claimed)
            cities[i].alpha = evolutionClickerManager.territories[i].claimed ? 1f : .5f;
           
        }
        SoundSwitcher.Instance.PlayIfIdle(SoundType.MainSound);

    }
}
