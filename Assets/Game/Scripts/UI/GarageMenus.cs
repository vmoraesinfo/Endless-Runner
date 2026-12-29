using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Painéis da garagem: missões (3 ativas, resgatáveis) e recompensa diária.</summary>
public class GarageMenus : MonoBehaviour
{
    [System.Serializable]
    public class MissionRow
    {
        public TMP_Text description;
        public TMP_Text progress;
        public Image bar;
        public Button claimButton;
        public TMP_Text claimLabel;
    }

    public SelectCars garage;

    [Header("Missões")]
    public GameObject missionsPanel;
    public GameObject missionsBadge;
    public MissionRow[] rows;

    [Header("Recompensa diária")]
    public GameObject dailyPanel;
    public TMP_Text dailyDayText;
    public TMP_Text dailyRewardText;

    [Header("Calendário de 7 dias")]
    public Image[] calendarDays;
    public TMP_Text[] calendarLabels;
    public GameObject[] calendarChecks;
    public GameObject dailyDoubleButton;

    [Header("Missões diárias + baú semanal")]
    public TMP_Text missionsRefreshText;
    public Image weeklyFill;
    public TMP_Text weeklyText;
    public Button weeklyButton;

    [Header("Vídeos com prêmio")]
    public Button chestButton;
    public TMP_Text chestLabel;
    public Button doubleCoinsButton;
    public TMP_Text doubleCoinsLabel;

    [Header("Evento de época")]
    public GameObject eventRoot;
    public TMP_Text eventText;
    public Image eventFill;
    public Image eventPhoto;

    [Header("Aviso")]
    public TMP_Text toast;

    float nextTick;
    Coroutine toastRoutine;

    void Start()
    {
        missionsPanel.SetActive(false);
        if (upgradesPanel != null) upgradesPanel.SetActive(false);
        if (shopPanel != null) shopPanel.SetActive(false);
        if (optionsPanel != null) optionsPanel.SetActive(false);
        if (toast != null) toast.gameObject.SetActive(false);
        dailyPanel.SetActive(DailyReward.Available);
        if (DailyReward.Available) RefreshDaily();
        RefreshEvent();
        RefreshTimers();
        RefreshBadge();
    }

    CanvasGroup eventGroup;

    /// <summary>
    /// A faixa do evento fica no mesmo lugar da barra "Próximo carro" e as duas se revezam a cada 4 s
    /// (antes a faixa ficava em cima do carro e das setas em telas 16:10).
    /// </summary>
    void AlternateEventBar()
    {
        if (eventRoot == null || !eventRoot.activeSelf) return;
        if (eventGroup == null) eventGroup = eventRoot.GetComponent<CanvasGroup>();
        if (eventGroup == null) eventGroup = eventRoot.AddComponent<CanvasGroup>();
        bool nextCarShown = garage != null && garage.nextCarRoot != null && garage.nextCarRoot.activeSelf;
        bool showEvent = !nextCarShown || Time.unscaledTime % 8f < 4f;
        eventGroup.alpha = Mathf.MoveTowards(eventGroup.alpha, showEvent ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        eventGroup.blocksRaycasts = eventGroup.alpha > 0.5f; // sem mexer em interactable: ele escurece os botões
    }

    void Update()
    {
        AlternateEventBar();
        if (Time.unscaledTime < nextTick) return;
        nextTick = Time.unscaledTime + 0.5f;
        RefreshTimers();
        if (missionsPanel.activeSelf && missionsRefreshText != null)
            missionsRefreshText.text = Loc.F("NOVAS MISSÕES EM {0}", Boosts.Clock(Missions.UntilRefresh));
    }

    // ---------- Calendário ----------

    void RefreshDaily()
    {
        int day = DailyReward.NextDay;
        bool car = day == DailyReward.Days && DailyReward.CarPending;
        dailyDayText.text = car ? Loc.F("DIA 7: {0}!", DailyReward.CarName.ToUpperInvariant()) : Loc.F("DIA {0} DE {1}", day, DailyReward.Days);
        dailyRewardText.text = $"+{DailyReward.RewardFor(day)}";
        if (dailyDoubleButton != null) dailyDoubleButton.SetActive(AdsManager.Instance.IsRewardedReady);
        if (calendarDays == null) return;
        int claimed = DailyReward.ClaimedDay;
        for (int i = 0; i < calendarDays.Length; i++)
        {
            int d = i + 1;
            bool done = d <= claimed;
            bool today = d == day;
            calendarDays[i].color = today ? new Color(0.95f, 0.18f, 0.27f) : done ? new Color(1f, 1f, 1f, 0.12f)
                : d == DailyReward.Days ? new Color(0.85f, 0.6f, 0.1f) : new Color(1f, 1f, 1f, 0.07f);
            calendarChecks[i].SetActive(done);
            calendarLabels[i].text = d == DailyReward.Days && DailyReward.CarPending
                ? Loc.F("DIA {0}\n<size=120%>{1}</size>", d, Loc.T("CARRO"))
                : Loc.F("DIA {0}\n<size=120%>{1}</size>", d, DailyReward.RewardFor(d));
        }
    }

    public void ClaimDaily() => ClaimDaily(false);

    /// <summary>Dobra as moedas do dia com um vídeo (o carro do dia 7 vem igual).</summary>
    public void ClaimDailyDouble()
    {
        AdsManager.Instance.ShowRewarded(() => ClaimDaily(true));
    }

    void ClaimDaily(bool doubled)
    {
        if (!DailyReward.Available) return;
        int day = DailyReward.NextDay;
        int coins = DailyReward.Claim(out bool carUnlocked);
        if (doubled) SaveData.Coins += coins;
        Telemetry.Log("daily_claimed", ("day", day), ("doubled", doubled), ("car", carUnlocked));
        dailyPanel.SetActive(false);
        Sfx.I.PowerUp();
        garage.RefreshUI();
        if (carUnlocked)
        {
            garage.ShowCar(CarCatalog.Load().IndexOfExclusive(DailyReward.CalendarCarId));
            Toast(Loc.F("{0} É SUA!", DailyReward.CarName.ToUpperInvariant()));
        }
        else Toast(Loc.F("+{0} MOEDAS", doubled ? coins * 2 : coins));
    }

    // ---------- Baú grátis e 2x moedas (vídeo) ----------

    void RefreshTimers()
    {
        bool adReady = AdsManager.Instance.IsRewardedReady;
        if (chestButton != null)
        {
            bool ready = Boosts.ChestReady;
            chestButton.interactable = ready && adReady;
            chestLabel.text = ready ? Loc.T("BAÚ\nGRÁTIS") : Loc.F("BAÚ\n<size=70%>{0}</size>", Boosts.Clock(Boosts.ChestIn));
            var pulse = chestButton.GetComponent<Pulse>();
            if (pulse != null) pulse.enabled = ready && adReady;
        }
        if (doubleCoinsButton != null)
        {
            bool active = Boosts.DoubleActive;
            doubleCoinsButton.interactable = !active && adReady;
            doubleCoinsLabel.text = active ? $"2X\n<size=70%>{Boosts.Clock(Boosts.DoubleLeft)}</size>" : Loc.T("2X\nMOEDAS");
        }
    }

    public void OpenChest()
    {
        if (!Boosts.ChestReady) return;
        Sfx.I.Click();
        AdsManager.Instance.ShowRewarded(() =>
        {
            int coins = Boosts.OpenChest();
            Telemetry.Log("chest_opened", ("coins", coins));
            Sfx.I.PowerUp();
            Toast(Loc.F("BAÚ: +{0} MOEDAS!", coins));
            garage.RefreshUI();
            RefreshTimers();
        });
    }

    public void StartDoubleCoins()
    {
        if (Boosts.DoubleActive) return;
        Sfx.I.Click();
        AdsManager.Instance.ShowRewarded(() =>
        {
            Boosts.StartDouble();
            Telemetry.Log("double_boost");
            Sfx.I.PowerUp();
            Toast(Loc.T("2X MOEDAS POR 10 MINUTOS!"));
            RefreshTimers();
        });
    }

    // ---------- Evento de época ----------

    void RefreshEvent()
    {
        if (eventRoot == null) return;
        var catalog = CarCatalog.Load();
        var ev = Season.Current;
        int car = catalog != null && ev != null ? catalog.IndexOfExclusive(ev.carId) : -1;
        eventRoot.SetActive(car >= 0);
        if (car < 0) return;
        eventRoot.GetComponent<Image>().color = ev.barColor;
        if (eventPhoto != null)
        {
            eventPhoto.sprite = Resources.Load<Sprite>("EventCar_" + ev.carId); // foto feita pelo BrandingBuilder
            eventPhoto.enabled = eventPhoto.sprite != null;
        }
        bool owned = SaveData.IsCarUnlocked(car, catalog.Get(car).price);
        int gifts = Mathf.Min(Season.Gifts, Season.GiftGoal);
        eventFill.fillAmount = gifts / (float)Season.GiftGoal;
        eventText.text = owned
            ? Loc.F(ev.barWon, Season.TimeLeftText)
            : Loc.F(ev.barGoal, gifts, Season.GiftGoal, Season.TimeLeftText);
    }

    /// <summary>Toque na faixa do evento: mostra o carro do evento na garagem.</summary>
    public void ShowEventCar()
    {
        if (!Season.Active) return;
        Sfx.I.Click();
        garage.ShowCar(CarCatalog.Load().IndexOfExclusive(Season.Current.carId));
    }

    // ---------- Aviso ----------

    public void Toast(string text)
    {
        if (toast == null) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine(text));
    }

    System.Collections.IEnumerator ToastRoutine(string text)
    {
        toast.gameObject.SetActive(true);
        toast.text = text;
        var rt = toast.rectTransform;
        float t = 0f;
        while (t < 2.2f)
        {
            t += Time.unscaledDeltaTime;
            rt.localScale = Vector3.one * (t < 0.15f ? Mathf.Lerp(0.6f, 1.08f, t / 0.15f) : Mathf.Lerp(1.08f, 1f, (t - 0.15f) / 0.2f));
            toast.alpha = t < 1.8f ? 1f : 1f - (t - 1.8f) / 0.4f;
            yield return null;
        }
        toast.gameObject.SetActive(false);
    }

    // ---------- Loja (compras com dinheiro real) ----------

    [Header("Loja")]
    public GameObject shopPanel;
    public TMP_Text noAdsPrice;
    public Button noAdsButton;
    public TMP_Text starterPrice;
    public TMP_Text shopStatus;

    void OnEnable() => Purchases.Changed += RefreshShop;
    void OnDisable() => Purchases.Changed -= RefreshShop;

    public void OpenShop()
    {
        Sfx.I.Click();
        shopPanel.SetActive(true);
        shopStatus.text = "";
        RefreshShop();
    }

    public void CloseShop()
    {
        Sfx.I.Click();
        shopPanel.SetActive(false);
    }

    public void BuyNoAds() => Buy(Purchases.RemoveAdsId);
    public void BuyStarter() => Buy(Purchases.StarterPackId);
    public void BuyCoinsSmall() => Buy(Purchases.CoinPacks[0].id);
    public void BuyCoinsMedium() => Buy(Purchases.CoinPacks[1].id);
    public void BuyCoinsLarge() => Buy(Purchases.CoinPacks[2].id);

    [Tooltip("Preço de cada pacote de moedas, na ordem de Purchases.CoinPacks.")]
    public TMP_Text[] coinPackPrices;

    public void RestorePurchases()
    {
        Purchases.Instance.Restore();
        shopStatus.text = Loc.T("Compras restauradas.");
    }

    void Buy(string id)
    {
        shopStatus.text = Loc.T("Abrindo a loja...");
        Purchases.Instance.Buy(id, ok =>
        {
            shopStatus.text = Loc.T(ok ? "Compra concluída. Obrigado!" : "Compra não concluída.");
            if (ok) Sfx.I.PowerUp();
            RefreshShop();
            garage.RefreshUI();
        });
    }

    void RefreshShop()
    {
        if (shopPanel == null || !shopPanel.activeSelf) return;
        bool noAds = SaveData.NoAds;
        noAdsButton.interactable = !noAds;
        noAdsPrice.text = noAds ? Loc.T("COMPRADO") : Purchases.Instance.Price(Purchases.RemoveAdsId, "R$ 9,90");
        starterPrice.text = Purchases.Instance.Price(Purchases.StarterPackId, "R$ 4,90");
        if (coinPackPrices != null)
            for (int i = 0; i < coinPackPrices.Length && i < Purchases.CoinPacks.Length; i++)
                coinPackPrices[i].text = Purchases.Instance.Price(Purchases.CoinPacks[i].id, Purchases.CoinPacks[i].fallback);
    }

    // ---------- Opções ----------

    [Header("Opções")]
    public GameObject optionsPanel;
    public TMP_Text optSoundText;
    public TMP_Text optMusicText;
    public TMP_Text optVibrationText;
    public GameObject optPrivacyButton;

    public void OpenOptions()
    {
        Sfx.I.Click();
        optionsPanel.SetActive(true);
        RefreshOptions();
    }

    public void CloseOptions()
    {
        Sfx.I.Click();
        optionsPanel.SetActive(false);
    }

    public void ToggleSound()
    {
        Sfx.ToggleSound();
        Sfx.I.Click(); // só se ouve quando acabou de ligar
        RefreshOptions();
    }

    public void ToggleMusic()
    {
        SaveData.Music = !SaveData.Music;
        Sfx.I.Click();
        RefreshOptions();
    }

    public void ToggleVibration()
    {
        SaveData.Vibration = !SaveData.Vibration;
        Sfx.I.Click();
        Haptics.Tap();
        RefreshOptions();
    }

    public void ShowPrivacy() => AdsManager.Instance.ShowPrivacyOptions();

    void RefreshOptions()
    {
        optSoundText.text = Loc.T(SaveData.Sound ? "SOM: LIGADO" : "SOM: DESLIGADO");
        optMusicText.text = Loc.T(SaveData.Music ? "MÚSICA: LIGADA" : "MÚSICA: DESLIGADA");
        optVibrationText.text = Loc.T(SaveData.Vibration ? "VIBRAÇÃO: LIGADA" : "VIBRAÇÃO: DESLIGADA");
        // Só aparece para quem está em região que exige (ex.: Europa).
        optPrivacyButton.SetActive(AdsManager.Instance.PrivacyOptionsRequired);
    }

    // ---------- Melhorias ----------

    [System.Serializable]
    public class UpgradeRow
    {
        public UpgradeType type;
        public TMP_Text description;
        public Image[] pips;
        public Button buyButton;
        public TMP_Text buyLabel;
    }

    [Header("Melhorias")]
    public GameObject upgradesPanel;
    public UpgradeRow[] upgradeRows;

    public void OpenUpgrades()
    {
        Sfx.I.Click();
        upgradesPanel.SetActive(true);
        RefreshUpgrades();
    }

    public void CloseUpgrades()
    {
        Sfx.I.Click();
        upgradesPanel.SetActive(false);
    }

    public void BuyNitro() => Buy(UpgradeType.Nitro);
    public void BuyMagnet() => Buy(UpgradeType.Magnet);
    public void BuyShield() => Buy(UpgradeType.Shield);

    void Buy(UpgradeType type)
    {
        if (Upgrades.TryBuy(type))
        {
            Sfx.I.PowerUp();
            Telemetry.Log("upgrade_bought", ("upgrade", type.ToString()), ("level", Upgrades.Level(type)));
        }
        RefreshUpgrades();
        garage.RefreshUI();
    }

    void RefreshUpgrades()
    {
        foreach (var row in upgradeRows)
        {
            int level = Upgrades.Level(row.type);
            int price = Upgrades.NextPrice(row.type);
            row.description.text = Upgrades.Describe(row.type);
            for (int i = 0; i < row.pips.Length; i++)
                row.pips[i].color = i < level ? new Color(1f, 0.84f, 0.04f) : new Color(1f, 1f, 1f, 0.15f);
            row.buyButton.interactable = price >= 0 && SaveData.Coins >= price;
            row.buyLabel.text = price < 0 ? Loc.T("MÁXIMO") : Loc.F("MELHORAR {0}", price);
        }
    }

    public void OpenMissions()
    {
        Sfx.I.Click();
        missionsPanel.SetActive(true);
        RefreshMissions();
    }

    public void CloseMissions()
    {
        Sfx.I.Click();
        missionsPanel.SetActive(false);
        RefreshBadge();
    }

    public void Claim(int index)
    {
        var type = Missions.Active[index].type;
        int reward = Missions.Claim(index);
        if (reward > 0)
        {
            Sfx.I.PowerUp();
            Telemetry.Log("mission_claimed", ("mission", type.ToString()), ("reward", reward));
        }
        RefreshMissions();
        garage.RefreshUI();
    }

    // Botões da UI só aceitam métodos com até 1 parâmetro; um por linha deixa a ligação explícita.
    public void ClaimWeekly()
    {
        int coins = Missions.ClaimChest();
        if (coins <= 0) return;
        Sfx.I.PowerUp();
        Telemetry.Log("weekly_chest", ("coins", coins));
        Toast(Loc.F("BAÚ SEMANAL: +{0} MOEDAS!", coins));
        RefreshMissions();
        garage.RefreshUI();
    }

    public void Claim0() => Claim(0);
    public void Claim1() => Claim(1);
    public void Claim2() => Claim(2);

    void RefreshMissions()
    {
        var list = Missions.Active;
        for (int i = 0; i < rows.Length && i < list.Count; i++)
        {
            var m = list[i];
            var row = rows[i];
            row.description.text = Missions.Describe(m);
            row.progress.text = $"{m.progress}/{m.target}";
            row.bar.fillAmount = m.target > 0 ? m.progress / (float)m.target : 0f;
            row.claimButton.interactable = m.Claimable;
            row.claimLabel.text = m.claimed ? Loc.T("FEITA") : m.Done ? Loc.F("PEGAR +{0}", m.reward) : $"+{m.reward}";
        }
        if (weeklyFill != null)
        {
            weeklyFill.fillAmount = Missions.Stars / (float)Missions.WeeklyGoal;
            weeklyText.text = Missions.ChestClaimed
                ? Loc.T("BAÚ SEMANAL ABERTO! VOLTA NA SEGUNDA")
                : Loc.F("BAÚ SEMANAL: {0}/{1} MISSÕES", Missions.Stars, Missions.WeeklyGoal);
            weeklyButton.interactable = Missions.ChestReady;
            weeklyButton.GetComponentInChildren<TMP_Text>().text = Missions.ChestClaimed ? Loc.T("ABERTO") : $"+{Missions.WeeklyChestCoins}";
        }
        if (missionsRefreshText != null) missionsRefreshText.text = Loc.F("NOVAS MISSÕES EM {0}", Boosts.Clock(Missions.UntilRefresh));
        RefreshBadge();
    }

    void RefreshBadge()
    {
        missionsBadge.SetActive(Missions.AnyClaimable);
    }
}
