using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MapCities : MonoBehaviour
{
    [SerializeField] private List<Image> cities;
    [SerializeField] private Button Worldutton;
    public void OpenMap()
    {
        gameObject.SetActive(true);
    }

    public void WorldMapButton()
    {

    }
}
