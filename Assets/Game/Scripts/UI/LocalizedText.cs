using TMPro;
using UnityEngine;

/// <summary>Traduz o texto fixo de um TextMeshPro ao abrir a tela (o texto salvo na cena é o português).</summary>
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    void Awake()
    {
        var t = GetComponent<TMP_Text>();
        t.text = Loc.T(t.text);
    }
}
