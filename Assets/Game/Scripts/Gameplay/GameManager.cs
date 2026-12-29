using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState { Ready, Running, Paused, GameOver }

/// <summary>
/// Controla a partida: velocidade, pontos, combo de raspões, nitro, power-ups, moedas, batida,
/// continuar (revive), pausa, missões e troca de cena.
///
/// Mecânica central: trocar de faixa no último instante antes de passar por um carro é um RASPÃO.
/// Raspões em sequência aumentam o multiplicador de pontos e enchem o nitro. Com o nitro cheio,
/// swipe para cima: o carro acelera, fica invencível e arremessa o trânsito para longe.
/// </summary>
[DefaultExecutionOrder(-50)] // configura a pista antes do Awake/Start da estrada, trânsito e biomas
public class GameManager : MonoBehaviour
{
    public const string GarageScene = "CarChose";

    public static GameManager Instance { get; private set; }

    [Header("Referências")]
    public PlayerController player;
    public TrafficSpawner traffic;
    public CameraFollow cameraFollow;
    public BiomeManager biomes;
    public TrackGenerator track;
    public GameUI ui;
    public ParticleSystem crashEffect;
    public ParticleSystem coinEffect;
    public ParticleSystem paintEffect;

    [Header("Velocidade (m/s)")]
    public float startSpeed = 27f;
    public float maxSpeed = 50f;
    [Tooltip("Quanto a velocidade sobe por segundo na largada e já perto da máxima (chega ao máximo em ~44 s).")]
    public float acceleration = 0.85f;
    public float accelerationAtMax = 0.3f;
    [Tooltip("Até esta distância o trânsito ainda está ficando pesado: começo rápido, mas justo.")]
    public float trafficWarmupDistance = 500f;

    [Header("Raspão e combo")]
    [Tooltip("Troca de faixa até este tempo antes de passar pelo carro conta como raspão.")]
    public float nearMissWindow = 0.6f;
    public float perfectWindow = 0.3f;
    [Tooltip("Tempo sem raspão até o combo zerar.")]
    public float comboWindow = 6f;
    public int maxComboSteps = 8;
    public int nearMissPoints = 50;

    [Header("Nitro")]
    public float nitroDuration = 4f;
    public float nitroSpeedFactor = 1.6f;
    public float nitroPerNearMiss = 0.2f;
    public float nitroPerPerfect = 0.34f;
    public float nitroPerCoin = 0.015f;
    public int smashPoints = 100;

    [Header("Power-ups")]
    public float magnetDuration = 8f;
    public float magnetRange = 22f;

    [Header("Continuar")]
    public float invulnerableAfterRevive = 2f;
    public float clearDistanceOnRevive = 60f;

    [Header("Emoção")]
    [Tooltip("Câmera lenta do raspão perfeito (escala de tempo e duração em segundos reais).")]
    public float perfectSlowMo = 0.3f;
    public float perfectSlowMoSeconds = 0.45f;
    [Tooltip("Intervalo mínimo entre duas câmeras lentas, para não cansar.")]
    public float slowMoCooldown = 2.5f;
    [Tooltip("Batida: câmera lenta girando em volta do carro antes da tela de fim.")]
    public float crashCinematicSeconds = 1.4f;

    // Narrador do combo: ao atingir cada número de raspões seguidos.
    static readonly (int combo, string text, Color color)[] Announcer =
    {
        (3, "BOA!", new Color(0.55f, 1f, 0.5f)),
        (5, "IRADO!", new Color(0.4f, 0.85f, 1f)),
        (8, "INSANO!", new Color(1f, 0.6f, 0.2f)),
        (12, "LENDÁRIO!", new Color(1f, 0.35f, 0.8f)),
        (20, "IMPARÁVEL!", new Color(1f, 0.85f, 0.2f)),
    };

    public GameState State { get; private set; }
    /// <summary>Velocidade base (sem nitro); define a dificuldade.</summary>
    public float BaseSpeed { get; private set; }
    public float Speed => BaseSpeed * (NitroActive ? nitroSpeedFactor : 1f);
    public float Difficulty => Mathf.InverseLerp(startSpeed, maxSpeed, BaseSpeed);
    public float Distance => player.transform.position.z - startZ;
    public int Score => Mathf.FloorToInt(points);
    public int RunCoins { get; private set; }
    public int Combo { get; private set; }
    public float Multiplier => 1f + Mathf.Min(Combo, maxComboSteps) * 0.5f;
    public int NearMisses { get; private set; }
    public float BestMultiplier { get; private set; } = 1f;
    public float Nitro01 { get; private set; }
    public bool NitroActive { get; private set; }
    public int NitrosUsed { get; private set; }
    /// <summary>Batidas que o escudo ainda aguenta (melhoria "Escudo" aumenta).</summary>
    public int ShieldCharges { get; private set; }
    public bool ShieldActive => ShieldCharges > 0;
    public float MagnetTime { get; private set; }

    float points;
    float startZ;
    float speedBeforeCrash;
    float invulnerableUntil;
    float comboTimer;
    float nitroTimer;
    bool revived;
    bool doubled;
    bool lastNewBest;
    int bankedCoins;
    int coinStreak;
    /// <summary>Itens do evento de época coletados nesta corrida (presentes ou cocos).</summary>
    public int RunGifts { get; private set; }
    int bankedGifts;
    bool giftCarUnlocked;
    float slowMoUntil = -1f;
    float lastSlowMo = -10f;
    Coroutine crashRoutine;
    // Progresso já enviado para as missões (para mandar só a diferença).
    int reportedCoins, reportedNitros;
    bool reportedRun;

    // ---------- Primeiras partidas ----------
    /// <summary>Número desta partida desde a instalação (1 = primeira).</summary>
    public int RunNumber { get; private set; }
    public const int WelcomeGift = 150;
    int welcomeBonus;
    /// <summary>Recorde antes desta partida: jogador antigo (com recorde) não ganha o presente de boas-vindas.</summary>
    int bestAtStart;
    public int WelcomeBonus => welcomeBonus;

    // ---------- Turbinar a largada (gasta moedas na tela inicial) ----------
    public enum StartBoost { Shield, Magnet, Turbo }
    public static readonly int[] StartBoostPrices = { 150, 100, 250 };
    readonly bool[] startBoosts = new bool[3];
    public bool StartBoostBought(StartBoost b) => startBoosts[(int)b];

    // ---------- Eventos durante a corrida ----------
    public enum RunEvent { None = -1, Rush, CoinRain, Night }
    public RunEvent CurrentEvent { get; private set; } = RunEvent.None;
    public int EventsStarted { get; private set; }
    public float eventSeconds = 14f;
    float eventTimeLeft;
    float nextEventAt;
    float EventScoreFactor => CurrentEvent == RunEvent.Rush ? 2f : CurrentEvent == RunEvent.Night ? 1.5f : 1f;

    void Awake()
    {
        Instance = this;
        ApplyMap();
        Time.timeScale = 1f;
        Application.targetFrameRate = 60;
    }

    /// <summary>Pista desta corrida (null se o catálogo de pistas não existir).</summary>
    public MapCatalog.Map Map { get; private set; }

    /// <summary>Troca cenário, trânsito e paleta conforme a pista escolhida na garagem.</summary>
    void ApplyMap()
    {
        var catalog = MapCatalog.Load();
        if (catalog == null || catalog.Count == 0) return;
        Map = catalog.Get(catalog.SelectedIndex);
        if (track != null && Map.segmentPrefab != null) track.segmentPrefab = Map.segmentPrefab;
        if (traffic != null) traffic.Configure(Map);
        if (biomes != null && Map.biomes != null && Map.biomes.Length > 0) biomes.biomes = Map.biomes;
        // Evento de época: a Rodovia troca de paisagem (a Cidade mantém os biomas e ganha só os itens).
        if (biomes != null && Season.Active && (Map.biomes == null || Map.biomes.Length == 0)) biomes.biomes = Season.Current.biomes;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Sfx.StopEngine();
    }

    void Start()
    {
        var catalog = CarCatalog.Load();
        var entry = catalog.Get(SaveData.SelectedCar);
        player.SetCar(entry.prefab);
        CarPaint.Apply(player.Visual.gameObject, Paints.Selected(SaveData.SelectedCar));
        // Melhorias compradas na garagem.
        nitroDuration = Upgrades.NitroDuration(Upgrades.Level(UpgradeType.Nitro));
        magnetDuration = Upgrades.MagnetDuration(Upgrades.Level(UpgradeType.Magnet));
        player.transform.position = new Vector3(player.LaneX(1), 0f, 0f);
        startZ = player.transform.position.z;
        player.BoostRequested += TryNitro;
        traffic.RowPassed += OnRowPassed;
        if (biomes != null) biomes.BiomeChanged += name => ui.Popup(name, "", Color.white, 1.4f);

        State = GameState.Ready;
        player.InputEnabled = false;
        player.SetShield(false);
        player.SetNitro(false);
        ui.ShowStart(SaveData.BestScore, !SaveData.TutorialDone);
        ui.UpdateHud(0, 0);
        ui.UpdateCombo(1f, 0f);
        ui.UpdateNitro(0f, false, false);
        ui.UpdatePowerUps(0f, 0);
        ui.RefreshStartBoosts(startBoosts, StartBoostPrices, SaveData.Coins);
        AdsManager.Instance.HideBanner();
        Music.PlayRace();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (State == GameState.Running) Pause();
            else if (State == GameState.Paused) Resume();
        }
        if (State == GameState.Ready && kb != null && kb.spaceKey.wasPressedThisFrame) StartRun();

        Sfx.I.Engine(State == GameState.Running, Mathf.InverseLerp(startSpeed, maxSpeed * nitroSpeedFactor, Speed));
        if (State != GameState.Running) return;
        UpdateSlowMo();

        float dt = Time.deltaTime;
        BaseSpeed = Mathf.Min(maxSpeed, BaseSpeed + Mathf.Lerp(acceleration, accelerationAtMax, Difficulty) * dt);
        float step = Speed * dt;
        player.MoveForward(step);
        points += step * Multiplier * EventScoreFactor;
        UpdateEvent(dt);
        traffic.Tick(dt, Speed, Difficulty * Mathf.Clamp01(Distance / trafficWarmupDistance));
        cameraFollow.SetSpeed01(Difficulty);
        if (biomes != null) biomes.UpdateDistance(Distance);

        UpdateCombo(dt);
        UpdateNitro(dt);
        UpdateMagnet(dt);
        ui.UpdateHud(Score, RunCoins);
    }

    public void StartRun()
    {
        if (State != GameState.Ready) return;
        SaveData.TutorialDone = true;
        State = GameState.Running;
        BaseSpeed = startSpeed;
        player.InputEnabled = true;
        ui.ShowHud();
        Sfx.I.Click();
        RunNumber = NativeShare.CountRun();
        bestAtStart = SaveData.BestScore;
        // Primeiras 3 partidas: trânsito mais espaçado, para o jogador pegar o jeito (1 → 0,67 → 0,33 → 0).
        traffic.beginnerEase = RunNumber <= 3 ? (4 - RunNumber) / 3f : 0f;
        nextEventAt = Random.Range(450f, 650f);
        ApplyStartBoosts();
        if (Boosts.DoubleActive) ui.Popup("2X MOEDAS ATIVO!", Boosts.Clock(Boosts.DoubleLeft), new Color(1f, 0.85f, 0.2f), 0.9f);
        else if (Season.Active) ui.Popup(Season.Current.popupTitle, Season.Current.popupText, Season.Current.color, 0.9f);
        Telemetry.Log("run_start", ("map", Map?.id ?? "rodovia"), ("car", SaveData.SelectedCar), ("run", RunNumber));
    }

    // ---------- Turbinar a largada ----------

    public void BuyStartShield() => BuyStartBoost(StartBoost.Shield);
    public void BuyStartMagnet() => BuyStartBoost(StartBoost.Magnet);
    public void BuyStartTurbo() => BuyStartBoost(StartBoost.Turbo);

    public void BuyStartBoost(StartBoost b)
    {
        int i = (int)b;
        if (State != GameState.Ready || startBoosts[i]) return;
        if (!SaveData.TrySpend(StartBoostPrices[i]))
        {
            Sfx.I.Click();
            ui.Popup("MOEDAS INSUFICIENTES", "", new Color(1f, 0.45f, 0.4f), 0.8f);
            return;
        }
        startBoosts[i] = true;
        Sfx.I.PowerUp();
        Telemetry.Log("start_boost", ("boost", b.ToString()), ("price", StartBoostPrices[i]));
        ui.RefreshStartBoosts(startBoosts, StartBoostPrices, SaveData.Coins);
    }

    void ApplyStartBoosts()
    {
        if (startBoosts[(int)StartBoost.Shield])
        {
            ShieldCharges = Upgrades.ShieldCharges(Upgrades.Level(UpgradeType.Shield));
            player.SetShield(true);
        }
        if (startBoosts[(int)StartBoost.Magnet]) MagnetTime = magnetDuration + 10f;
        if (startBoosts[(int)StartBoost.Turbo])
        {
            // Largada turbo: nitro cheio disparado na hora e mais longo que o normal.
            Nitro01 = 1f;
            TryNitro();
            nitroTimer += 3f;
            ui.Announce("LARGADA TURBO!", new Color(0.4f, 0.85f, 1f));
        }
    }

    // ---------- Eventos da corrida ----------

    void UpdateEvent(float dt)
    {
        if (CurrentEvent != RunEvent.None)
        {
            eventTimeLeft -= dt;
            if (eventTimeLeft <= 0f) EndEvent();
            return;
        }
        if (Distance >= nextEventAt) StartEvent((RunEvent)Random.Range(0, 3));
    }

    /// <summary>Começa um evento curto: hora do rush (pontos x2), chuva de moedas ou noite (pontos x1,5).</summary>
    public void StartEvent(RunEvent e)
    {
        if (e == RunEvent.None) return;
        if (CurrentEvent != RunEvent.None) EndEvent();
        CurrentEvent = e;
        EventsStarted++;
        eventTimeLeft = eventSeconds;
        switch (e)
        {
            case RunEvent.Rush:
                traffic.eventTwoLaneBonus = 0.3f;
                ui.Announce("HORA DO RUSH!", new Color(1f, 0.55f, 0.2f), "trânsito pesado = pontos x2");
                break;
            case RunEvent.CoinRain:
                traffic.eventCoinChance = 1f;
                ui.Announce("CHUVA DE MOEDAS!", new Color(1f, 0.85f, 0.2f), "pegue tudo!");
                break;
            case RunEvent.Night:
                ui.SetNight(true);
                ui.Announce("NOITE!", new Color(0.55f, 0.65f, 1f), "pontos x1,5 no escuro");
                break;
        }
        Sfx.I.PowerUp();
        Telemetry.Log("run_event", ("event", e.ToString()), ("distance", Mathf.FloorToInt(Distance)));
    }

    void EndEvent()
    {
        if (CurrentEvent == RunEvent.None) return;
        CurrentEvent = RunEvent.None;
        traffic.eventTwoLaneBonus = 0f;
        traffic.eventCoinChance = -1f;
        ui.SetNight(false);
        nextEventAt = Distance + Random.Range(600f, 900f);
    }

    string EventLabel => CurrentEvent switch
    {
        RunEvent.Rush => Loc.F("RUSH {0}s", Mathf.CeilToInt(eventTimeLeft)),
        RunEvent.CoinRain => Loc.F("MOEDAS {0}s", Mathf.CeilToInt(eventTimeLeft)),
        RunEvent.Night => Loc.F("NOITE {0}s", Mathf.CeilToInt(eventTimeLeft)),
        _ => "",
    };

    // ---------- Câmera lenta ----------

    void SlowMo()
    {
        if (Time.unscaledTime - lastSlowMo < slowMoCooldown) return;
        lastSlowMo = Time.unscaledTime;
        slowMoUntil = Time.unscaledTime + perfectSlowMoSeconds;
        Time.timeScale = perfectSlowMo;
    }

    /// <summary>Segura a câmera lenta e depois volta suave ao normal (em tempo real).</summary>
    void UpdateSlowMo()
    {
        if (slowMoUntil < 0f || Time.unscaledTime < slowMoUntil) return;
        Time.timeScale = Mathf.MoveTowards(Time.timeScale, 1f, Time.unscaledDeltaTime * 4f);
        if (Time.timeScale >= 1f) slowMoUntil = -1f;
    }

    // ---------- Raspão e combo ----------

    void OnRowPassed(TrafficSpawner.Row row, float minDx)
    {
        if (State != GameState.Running || NitroActive) return;
        // Carro na faixa vizinha + troca de faixa bem em cima da hora.
        if (minDx > player.laneWidth * 1.3f) return;
        float sinceChange = Time.time - player.LastLaneChangeTime;
        if (sinceChange > nearMissWindow) return;
        NearMiss(sinceChange <= perfectWindow);
    }

    void NearMiss(bool perfect)
    {
        Combo++;
        NearMisses++;
        comboTimer = comboWindow;
        BestMultiplier = Mathf.Max(BestMultiplier, Multiplier);
        int bonus = Mathf.RoundToInt((perfect ? nearMissPoints * 2 : nearMissPoints) * Multiplier);
        points += bonus;

        bool wasReady = Nitro01 >= 1f;
        Nitro01 = Mathf.Min(1f, Nitro01 + (perfect ? nitroPerPerfect : nitroPerNearMiss));
        if (!wasReady && Nitro01 >= 1f) ui.Popup("NITRO PRONTO!", "deslize para cima", new Color(0.4f, 0.85f, 1f), 1.2f);

        ui.Popup(perfect ? "TIROU TINTA!" : "RASPÃO!", $"+{bonus}   x{Multiplier:0.#}", perfect ? new Color(1f, 0.85f, 0.2f) : Color.white, 0.9f);
        cameraFollow.Kick(perfect ? 7f : 4f);
        if (paintEffect != null)
        {
            paintEffect.transform.position = player.transform.position + Vector3.up * 0.7f + Vector3.forward * 1.5f;
            paintEffect.Emit(perfect ? 40 : 20);
        }
        Sfx.I.NearMiss(Combo);
        if (perfect)
        {
            Sfx.I.Perfect();
            SlowMo();
            ui.Flash(new Color(1f, 0.95f, 0.7f, 0.35f));
            Haptics.Tap();
        }

        foreach (var a in Announcer)
        {
            if (Combo != a.combo) continue;
            ui.Announce(a.text, a.color);
            Sfx.I.PowerUp();
            Telemetry.Log("combo_announce", ("combo", Combo));
        }
    }

    void UpdateCombo(float dt)
    {
        if (Combo > 0)
        {
            comboTimer -= dt;
            if (comboTimer <= 0f) Combo = 0;
        }
        ui.UpdateCombo(Multiplier, Combo > 0 ? comboTimer / comboWindow : 0f);
    }

    // ---------- Nitro ----------

    public void TryNitro()
    {
        if (State != GameState.Running || NitroActive || Nitro01 < 1f) return;
        NitroActive = true;
        NitrosUsed++;
        nitroTimer = nitroDuration;
        player.SetNitro(true);
        cameraFollow.SetBoost(true);
        Sfx.I.Nitro();
        ui.Popup("NITRO!", "", new Color(0.4f, 0.85f, 1f), 0.8f);
    }

    void UpdateNitro(float dt)
    {
        if (NitroActive)
        {
            nitroTimer -= dt;
            Nitro01 = Mathf.Clamp01(nitroTimer / nitroDuration);
            if (nitroTimer <= 0f) EndNitro();
        }
        ui.UpdateNitro(Nitro01, !NitroActive && Nitro01 >= 1f, NitroActive);
    }

    void EndNitro()
    {
        NitroActive = false;
        Nitro01 = 0f;
        player.SetNitro(false);
        cameraFollow.SetBoost(false);
        // Pequena carência para não bater no carro que estava logo à frente.
        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + 0.8f);
    }

    // ---------- Moedas e power-ups ----------

    public void CollectCoin(Coin coin)
    {
        if (State != GameState.Running) return;
        int value = Map != null ? Mathf.Max(1, Map.coinValue) : 1;
        if (Boosts.DoubleActive) value *= 2;
        RunCoins += value;
        if (Season.Active) RunGifts++;
        coinStreak++;
        if (!NitroActive) Nitro01 = Mathf.Min(1f, Nitro01 + nitroPerCoin);
        if (coinEffect != null)
        {
            coinEffect.transform.position = coin.transform.position;
            coinEffect.Emit(8);
        }
        traffic.ReturnCoin(coin.gameObject);
        ui.PunchCoins();
        Sfx.I.Coin(coinStreak % 12);
    }

    public void CollectPickup(Pickup pickup)
    {
        if (State != GameState.Running) return;
        switch (pickup.type)
        {
            case PickupType.Magnet:
                MagnetTime = magnetDuration;
                ui.Popup("ÍMÃ!", "puxa as moedas", new Color(1f, 0.45f, 0.4f), 0.9f);
                break;
            case PickupType.Shield:
                ShieldCharges = Upgrades.ShieldCharges(Upgrades.Level(UpgradeType.Shield));
                player.SetShield(true);
                ui.Popup("ESCUDO!", ShieldCharges == 1 ? "aguenta uma batida" : Loc.F("aguenta {0} batidas", ShieldCharges), new Color(0.45f, 0.75f, 1f), 0.9f);
                break;
        }
        traffic.ReturnPickup(pickup);
        Sfx.I.PowerUp();
    }

    void UpdateMagnet(float dt)
    {
        if (MagnetTime > 0f)
        {
            MagnetTime -= dt;
            Vector3 target = player.transform.position + Vector3.up;
            float pull = (Speed + 30f) * dt;
            foreach (var coin in traffic.ActiveCoins())
            {
                float dz = coin.transform.position.z - target.z;
                if (dz < -3f || dz > magnetRange) continue;
                coin.transform.position = Vector3.MoveTowards(coin.transform.position, target, pull);
            }
        }
        ui.UpdatePowerUps(Mathf.Max(0f, MagnetTime), ShieldCharges, EventLabel);
    }

    // ---------- Batida ----------

    public void OnPlayerHit(Obstacle obstacle)
    {
        if (State != GameState.Running) return;

        if (NitroActive)
        {
            Smash(obstacle, "BOOM!");
            return;
        }
        if (Time.time < invulnerableUntil) return;
        if (ShieldActive)
        {
            ShieldCharges--;
            player.SetShield(ShieldActive);
            invulnerableUntil = Time.time + 1f;
            Smash(obstacle, "ESCUDO SALVOU!");
            return;
        }

        Crash();
    }

    void Smash(Obstacle obstacle, string label)
    {
        int bonus = Mathf.RoundToInt(smashPoints * Multiplier);
        points += bonus;
        traffic.Knock(obstacle.gameObject, Speed);
        cameraFollow.Shake(0.2f, 0.25f);
        Sfx.I.Smash();
        ui.Popup(label, $"+{bonus}", new Color(1f, 0.55f, 0.2f), 0.7f);
        if (crashEffect != null)
        {
            crashEffect.transform.position = obstacle.transform.position + Vector3.up;
            crashEffect.Play();
        }
    }

    void Crash()
    {
        State = GameState.GameOver;
        speedBeforeCrash = BaseSpeed;
        BaseSpeed = 0f;
        Combo = 0;
        MagnetTime = 0f;
        slowMoUntil = -1f;
        EndEvent();
        player.Crash();
        cameraFollow.Shake(0.35f, 0.35f);
        Haptics.Crash();
        Sfx.I.Crash();
        if (crashEffect != null)
        {
            crashEffect.transform.position = player.transform.position + Vector3.up + Vector3.forward * 2f;
            crashEffect.Play();
        }

        int best = SaveData.BestScore;
        bool newBest = Score > best;
        var maps = MapCatalog.Load();
        int lockedBefore = CountLockedMaps(maps);
        if (Map != null) SaveData.ReportDistance(Map.id, Mathf.FloorToInt(Distance));
        if (CountLockedMaps(maps) < lockedBefore) Telemetry.Log("map_unlocked", ("from_map", Map?.id ?? ""));
        Telemetry.Log("run_end", ("map", Map?.id ?? "rodovia"), ("score", Score), ("distance", Mathf.FloorToInt(Distance)),
            ("coins", RunCoins), ("near_misses", NearMisses), ("nitros", NitrosUsed), ("revived", revived));
        if (newBest) SaveData.BestScore = Score;
        GiveWelcomeGift();
        BankCoins();
        ReportProgress();
        lastNewBest = newBest;
        // Batida cinematográfica: câmera lenta girando em volta do carro, depois a tela de fim.
        crashRoutine = StartCoroutine(CrashCinematic(newBest, Mathf.Max(best, Score)));
    }

    /// <summary>Presente de boas-vindas na primeira batida de quem acabou de instalar: dá para comprar o 2º carro na hora.</summary>
    void GiveWelcomeGift()
    {
        if (PlayerPrefs.GetInt("welcome_gift", 0) == 1 || RunNumber > 3 || bestAtStart > 0) return;
        PlayerPrefs.SetInt("welcome_gift", 1);
        SaveData.Coins += WelcomeGift;
        welcomeBonus = WelcomeGift;
        Telemetry.Log("welcome_gift", ("run", RunNumber));
    }

    System.Collections.IEnumerator CrashCinematic(bool newBest, int best)
    {
        cameraFollow.StartOrbit();
        Time.timeScale = 0.25f;
        ui.Flash(new Color(1f, 0.35f, 0.25f, 0.22f));
        for (float t = 0f; t < crashCinematicSeconds; t += Time.unscaledDeltaTime) yield return null;
        Time.timeScale = 1f;
        crashRoutine = null;
        ShowGameOver(newBest, best);
        NativeShare.MaybeAskReview(newBest);
    }

    void ShowGameOver(bool newBest, int best)
    {
        ui.ShowGameOver(new GameUI.GameOverInfo
        {
            score = Score,
            best = best,
            newBest = newBest,
            distance = Mathf.FloorToInt(Distance),
            coins = RunCoins,
            nearMisses = NearMisses,
            bestMultiplier = BestMultiplier,
            canRevive = !revived && AdsManager.Instance.IsRewardedReady,
            canDouble = !doubled && RunCoins >= 10 && AdsManager.Instance.IsRewardedReady,
            missionsReady = Missions.AnyClaimable,
            gifts = RunGifts,
            giftTotal = Season.Active ? Season.Gifts : -1,
            giftCarUnlocked = giftCarUnlocked,
            welcomeBonus = welcomeBonus,
        });
    }

    public void ShareScore()
    {
        string map = Loc.T(Map != null ? Map.displayName : "RODOVIA");
        NativeShare.ShareText(Loc.F("Fiz {0:N0} pontos na {1} do Tira Tinta! Consegue me passar? {2}", Mathf.Max(Score, SaveData.BestScore), map, NativeShare.StoreUrl));
    }

    // ---------- Botões ----------

    public void Revive()
    {
        if (State != GameState.GameOver || revived) return;
        AdsManager.Instance.ShowRewarded(DoRevive);
    }

    static int CountLockedMaps(MapCatalog maps)
    {
        if (maps == null) return 0;
        int n = 0;
        for (int i = 0; i < maps.Count; i++) if (!maps.IsUnlocked(i)) n++;
        return n;
    }

    void DoRevive()
    {
        revived = true;
        Telemetry.Log("revive", ("map", Map?.id ?? "rodovia"), ("distance", Mathf.FloorToInt(Distance)));
        cameraFollow.StopOrbit();
        Time.timeScale = 1f;
        traffic.ClearUntil(player.transform.position.z, clearDistanceOnRevive);
        BaseSpeed = Mathf.Max(startSpeed, speedBeforeCrash * 0.85f);
        invulnerableUntil = Time.time + invulnerableAfterRevive;
        player.Revive(invulnerableAfterRevive);
        State = GameState.Running;
        ui.ShowHud();
    }

    public void DoubleCoins()
    {
        if (State != GameState.GameOver || doubled || RunCoins == 0) return;
        AdsManager.Instance.ShowRewarded(() =>
        {
            doubled = true;
            Telemetry.Log("double_coins", ("coins", RunCoins));
            RunCoins *= 2;
            BankCoins();
            ShowGameOver(lastNewBest, SaveData.BestScore);
            Sfx.I.PowerUp();
        });
    }

    public void Pause()
    {
        if (State != GameState.Running) return;
        State = GameState.Paused;
        Time.timeScale = 0f;
        ui.ShowPause(SaveData.Vibration, SaveData.Sound);
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        State = GameState.Running;
        Time.timeScale = 1f;
        slowMoUntil = -1f;
        ui.ShowHud();
    }

    public void ToggleVibration()
    {
        SaveData.Vibration = !SaveData.Vibration;
        ui.ShowPause(SaveData.Vibration, SaveData.Sound);
    }

    public void ShowPrivacyOptions() => AdsManager.Instance.ShowPrivacyOptions();

    public void ToggleSound()
    {
        Sfx.ToggleSound();
        ui.ShowPause(SaveData.Vibration, SaveData.Sound);
    }

    public void ToggleMusic()
    {
        SaveData.Music = !SaveData.Music;
        ui.ShowPause(SaveData.Vibration, SaveData.Sound);
    }

    public void Restart()
    {
        LeaveTo(SceneManager.GetActiveScene().name);
    }

    public void GoToGarage()
    {
        LeaveTo(GarageScene);
    }

    void LeaveTo(string scene)
    {
        Time.timeScale = 1f;
        bool fromGameOver = State == GameState.GameOver;
        BankCoins();
        if (State != GameState.Ready) ReportProgress();
        if (fromGameOver) AdsManager.Instance.OnGameOverThen(() => SceneManager.LoadScene(scene));
        else SceneManager.LoadScene(scene);
    }

    /// <summary>Guarda no save as moedas desta corrida que ainda não foram guardadas.</summary>
    void BankCoins()
    {
        if (RunGifts != bankedGifts)
        {
            if (Season.AddGifts(RunGifts - bankedGifts)) giftCarUnlocked = true;
            bankedGifts = RunGifts;
        }
        if (RunCoins == bankedCoins) return;
        SaveData.Coins += RunCoins - bankedCoins;
        bankedCoins = RunCoins;
    }

    /// <summary>Envia para as missões só o que mudou desde o último envio.</summary>
    void ReportProgress()
    {
        Missions.Report(
            coinsDelta: RunCoins - reportedCoins,
            nitroDelta: NitrosUsed - reportedNitros,
            runsDelta: reportedRun ? 0 : 1,
            nearMissInRun: NearMisses,
            distanceInRun: Mathf.FloorToInt(Distance),
            comboInRun: Mathf.FloorToInt(BestMultiplier));
        reportedCoins = RunCoins;
        reportedNitros = NitrosUsed;
        reportedRun = true;
    }

    void OnApplicationPause(bool paused)
    {
        if (paused && State == GameState.Running) Pause();
        if (paused)
        {
            BankCoins();
            if (State != GameState.Ready) ReportProgress();
        }
    }

    void OnApplicationQuit()
    {
        BankCoins();
    }
}
