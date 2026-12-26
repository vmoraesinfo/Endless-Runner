using UnityEngine;

/// <summary>Objeto que só existe durante um evento de época (neve do Natal, mar do verão...). Some fora dele.</summary>
public class SeasonalObject : MonoBehaviour
{
    public SeasonKind season = SeasonKind.Christmas;

    void Awake()
    {
        if (!Season.Is(season)) gameObject.SetActive(false);
    }
}
