using UnityEngine;

/// <summary>Objeto que só existe durante o evento de Natal (neve, luzes, enfeites). Some fora da época.</summary>
public class SeasonalObject : MonoBehaviour
{
    void Awake()
    {
        if (!Season.ChristmasActive) gameObject.SetActive(false);
    }
}
