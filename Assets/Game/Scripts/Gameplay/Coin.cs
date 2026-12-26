using UnityEngine;

/// <summary>
/// Moeda coletável. Gira sozinha; o TrafficSpawner reaproveita as instâncias.
/// Nos eventos de época aparece como presente (Natal) ou coco (verão): mesma função, outro visual.
/// </summary>
public class Coin : MonoBehaviour
{
    public float spinSpeed = 180f;
    public GameObject coinVisual;
    public GameObject giftVisual;
    public GameObject coconutVisual;

    void OnEnable()
    {
        bool gift = giftVisual != null && Season.Is(SeasonKind.Christmas);
        bool coconut = coconutVisual != null && Season.Is(SeasonKind.Summer);
        if (giftVisual != null) giftVisual.SetActive(gift);
        if (coconutVisual != null) coconutVisual.SetActive(coconut);
        if (coinVisual != null) coinVisual.SetActive(!gift && !coconut);
    }

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }
}
