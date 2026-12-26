using UnityEngine;

/// <summary>
/// Um pedaço de estrada com cenário. A cada reaproveitamento sorteia posição, giro e escala
/// das decorações para a paisagem não se repetir de forma óbvia.
/// </summary>
public class RoadSegment : MonoBehaviour
{
    public Transform[] decorations;
    [Tooltip("Decorações do evento de verão (coqueiros): entram no lugar das normais.")]
    public Transform[] summerDecorations = new Transform[0];
    [Tooltip("No verão o lado direito é mar: nada é plantado além deste X.")]
    public float summerMaxX = 15f;
    public float segmentLength = 24f;
    public Vector2 decorationXRange = new Vector2(9f, 30f);
    [Range(0f, 1f)] public float decorationChance = 0.75f;

    [Tooltip("Pontos fixos (ex.: lotes de prédio). Cada um tem várias variações como filhos; uma é sorteada por vez.")]
    public Transform[] variantSlots = new Transform[0];
    [Range(0f, 1f)] public float variantChance = 1f;

    public void Randomize()
    {
        foreach (var slot in variantSlots)
        {
            int count = slot.childCount;
            int pick = Random.value < variantChance ? Random.Range(0, count) : -1;
            for (int i = 0; i < count; i++) slot.GetChild(i).gameObject.SetActive(i == pick);
        }

        bool summer = summerDecorations.Length > 0 && Season.Is(SeasonKind.Summer);
        foreach (var d in summer ? decorations : summerDecorations) d.gameObject.SetActive(false);
        foreach (var d in summer ? summerDecorations : decorations)
        {
            bool show = Random.value < decorationChance;
            d.gameObject.SetActive(show);
            if (!show) continue;
            float side = Random.value < 0.5f ? -1f : 1f;
            float maxX = summer && side > 0f ? summerMaxX : decorationXRange.y;
            float x = side * Random.Range(decorationXRange.x, maxX);
            d.localPosition = new Vector3(x, 0f, Random.Range(0f, segmentLength));
            d.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            d.localScale = Vector3.one * Random.Range(0.8f, 1.4f);
        }
    }
}
