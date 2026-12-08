using UnityEngine;

/// <summary>
/// Moeda coletável. Gira sozinha; o TrafficSpawner reaproveita as instâncias.
/// No evento de Natal aparece como presente (mesma função, outro visual).
/// </summary>
public class Coin : MonoBehaviour
{
    public float spinSpeed = 180f;
    public GameObject coinVisual;
    public GameObject giftVisual;

    void OnEnable()
    {
        bool gift = giftVisual != null && Season.ChristmasActive;
        if (giftVisual != null) giftVisual.SetActive(gift);
        if (coinVisual != null) coinVisual.SetActive(!gift);
    }

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }
}
