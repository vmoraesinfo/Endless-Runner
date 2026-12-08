using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using TMPro;

/// <summary>
/// Garagem: navega entre os carros (filhos de carHolder, na mesma ordem do CarCatalog),
/// compra carros bloqueados com moedas e inicia a corrida com o carro escolhido.
/// </summary>
public class SelectCars : MonoBehaviour
{
    public const string GameScene = "Game";

    private List<GameObject> Cars;
    public GameObject carHolder;
    private int carIndex = 0;

    [Header("UI")]
    public TMP_Text carNameText;
    public TMP_Text coinsText;
    public TMP_Text bestText;
    public TMP_Text actionButtonText;
    public Button actionButton;
    public GameObject lockedBadge;
    public TMP_Text mapText;

    [Header("Próximo carro (objetivo)")]
    public GameObject nextCarRoot;
    public TMP_Text nextCarText;
    public Image nextCarFill;

    /// <summary>Carro em exibição e se já é do jogador (usado pela escolha de pintura).</summary>
    public int CurrentCar => carIndex;
    public bool CurrentOwned => catalog != null && SaveData.IsCarUnlocked(carIndex, catalog.Get(carIndex).price);
    public GameObject CurrentCarObject => Cars != null && Cars.Count > 0 ? Cars[carIndex] : null;
    public event System.Action CarChanged;

    CarCatalog catalog;
    MapCatalog maps;
    int mapIndex;

    void Start()
    {
        Time.timeScale = 1f;
        catalog = CarCatalog.Load();
        maps = MapCatalog.Load();
        if (maps != null) mapIndex = maps.SelectedIndex;
        Cars = GetAllChildren(carHolder);
        if (Cars.Count == 0) return;
        carIndex = Mathf.Clamp(SaveData.SelectedCar, 0, Cars.Count - 1);
        DisplayCars();
        AdsManager.Instance.ShowBanner();
        Music.PlayMenu();
        _ = Purchases.Instance; // conecta à loja cedo para restaurar "Remover anúncios"
        Telemetry.Init();
        Notifications.Init();
    }

    public void NextCar()
    {
        if (Cars.Count == 0) return;
        carIndex = (carIndex + 1) % Cars.Count;
        DisplayCars();
    }

    public void PreviousCar()
    {
        if (Cars.Count == 0) return;
        carIndex = (carIndex - 1 + Cars.Count) % Cars.Count;
        DisplayCars();
    }

    /// <summary>Mostra um carro específico (ex.: carro do evento ou do calendário).</summary>
    public void ShowCar(int index)
    {
        if (Cars == null || index < 0 || index >= Cars.Count) return;
        carIndex = index;
        DisplayCars();
    }

    /// <summary>Alterna a pista. Pistas bloqueadas aparecem com o requisito, mas não dá para jogar nelas.</summary>
    public void NextMap()
    {
        if (maps == null || maps.Count == 0) return;
        mapIndex = (mapIndex + 1) % maps.Count;
        if (maps.IsUnlocked(mapIndex)) SaveData.SelectedMap = mapIndex;
        Sfx.I.Click();
        RefreshUI();
    }

    bool MapLocked => maps != null && !maps.IsUnlocked(mapIndex);

    /// <summary>Botão principal: joga com o carro se já for dele, ou tenta comprar.</summary>
    public void OnActionButton()
    {
        var entry = catalog.Get(carIndex);
        bool owned = SaveData.IsCarUnlocked(carIndex, entry.price);
        if (owned && MapLocked) return; // botão fica desativado; proteção extra para não cobrar de novo
        if (owned)
        {
            SaveData.SelectedCar = carIndex;
            AdsManager.Instance.HideBanner();
            SceneManager.LoadScene(GameScene);
            return;
        }

        if (entry.IsExclusive) return; // carro de evento/calendário: não se compra
        if (SaveData.TrySpend(entry.price))
        {
            SaveData.UnlockCar(carIndex);
            SaveData.SelectedCar = carIndex;
            Telemetry.Log("car_bought", ("car", entry.displayName), ("price", entry.price));
        }
        DisplayCars();
    }

    void DisplayCars()
    {
        for (int i = 0; i < Cars.Count; i++)
        {
            Cars[i].SetActive(i == carIndex);
        }
        CarPaint.Apply(Cars[carIndex], Paints.Selected(carIndex));
        RefreshUI();
        CarChanged?.Invoke();
    }

    public void RefreshUI()
    {
        if (catalog == null || carNameText == null) return;
        var entry = catalog.Get(carIndex);
        bool unlocked = SaveData.IsCarUnlocked(carIndex, entry.price);

        carNameText.text = Loc.T(entry.displayName).ToUpperInvariant();
        coinsText.text = SaveData.Coins.ToString();
        bestText.text = SaveData.BestScore > 0 ? Loc.F("RECORDE: {0:N0} pts", SaveData.BestScore) : "";
        lockedBadge.SetActive(!unlocked);
        RefreshNextCar();

        if (mapText != null && maps != null && maps.Count > 0)
        {
            var map = maps.Get(mapIndex);
            string bonus = map.coinValue > 1 ? Loc.F("  (moedas x{0})", map.coinValue) : "";
            mapText.text = MapLocked
                ? Loc.F("{0}: FAÇA {1} m NA {2}", Loc.T(map.displayName), map.unlockDistance, Loc.T(maps.Get(mapIndex - 1).displayName))
                : Loc.F("PISTA: {0}{1}", Loc.T(map.displayName), bonus);
        }

        if (unlocked && MapLocked)
        {
            actionButtonText.text = Loc.T("PISTA BLOQUEADA");
            actionButton.interactable = false;
        }
        else if (unlocked)
        {
            actionButtonText.text = Loc.T("JOGAR");
            actionButton.interactable = true;
        }
        else if (entry.exclusive == Season.ChristmasCarId)
        {
            actionButtonText.text = Season.ChristmasActive
                ? Loc.F("<size=70%>EVENTO DE NATAL\n{0}/{1} PRESENTES</size>", Mathf.Min(Season.Gifts, Season.GiftGoal), Season.GiftGoal)
                : Loc.T("<size=70%>EXCLUSIVO DO NATAL</size>");
            actionButton.interactable = false;
        }
        else if (entry.exclusive == DailyReward.CalendarCarId)
        {
            actionButtonText.text = Loc.F("<size=70%>CALENDÁRIO: DIA 7\nVOCÊ ESTÁ NO DIA {0}</size>", Mathf.Max(1, DailyReward.ClaimedDay));
            actionButton.interactable = false;
        }
        else
        {
            actionButtonText.text = Loc.F("COMPRAR  {0}", entry.price);
            actionButton.interactable = SaveData.Coins >= entry.price;
        }
    }

    /// <summary>Mostra o carro mais barato que o jogador ainda não tem e quanto falta para comprá-lo.</summary>
    void RefreshNextCar()
    {
        if (nextCarRoot == null) return;
        int next = -1;
        for (int i = 0; i < catalog.Count; i++)
        {
            var e = catalog.Get(i);
            if (e.IsExclusive || SaveData.IsCarUnlocked(i, e.price)) continue;
            if (next < 0 || e.price < catalog.Get(next).price) next = i;
        }
        nextCarRoot.SetActive(next >= 0);
        if (next < 0) return;

        var target = catalog.Get(next);
        int coins = SaveData.Coins;
        nextCarFill.fillAmount = Mathf.Clamp01(coins / (float)target.price);
        nextCarText.text = coins >= target.price
            ? Loc.F("DÁ PARA COMPRAR: {0}!", Loc.T(target.displayName).ToUpperInvariant())
            : Loc.F("PRÓXIMO CARRO: {0}  |  FALTAM {1}", Loc.T(target.displayName).ToUpperInvariant(), target.price - coins);
    }

    List<GameObject> GetAllChildren(GameObject parent)
    {
        List<GameObject> result = new List<GameObject>();

        foreach (Transform child in parent.transform)
        {
            if (child.GetComponent<Rotator>() == null) child.gameObject.AddComponent<Rotator>();
            result.Add(child.gameObject);
        }

        return result;
    }
}
