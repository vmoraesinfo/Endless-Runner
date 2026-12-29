using System;
using UnityEngine;

public enum SeasonKind { None = 0, Christmas = 1, Summer = 2 }

/// <summary>
/// Eventos de época. Cada um troca o visual da Rodovia, troca as moedas por um item próprio e
/// dá um carro exclusivo a quem juntar <see cref="GiftGoal"/> itens:
///  - Natal: 1 a 25 de dezembro (presentes → Picape do Noel).
///  - Verão: 26 de dezembro a 20 de março (cocos → Jipe da Praia).
/// O progresso é por edição (ano em que começou), então cada evento recomeça no ano seguinte.
/// Para testar: argumentos -xmas ou -summer (forçam um evento) e -noevent (desliga todos).
/// </summary>
public static class Season
{
    public const int GiftGoal = 1000;

    /// <summary>Tudo que muda de um evento para o outro. Os textos são chaves do Loc.</summary>
    public class Info
    {
        public SeasonKind kind;
        public string carId, saveKey, telemetry;
        public string popupTitle, popupText;
        public string barGoal, barWon;           // faixa da garagem
        public string buttonGoal, buttonOff;     // botão principal com o carro do evento em exibição
        public string carUnlocked, gained, gainedGoal; // tela de fim
        public string reminder;                  // notificação
        public Color color, barColor;
        public BiomeManager.Biome[] biomes;      // paisagem da Rodovia
    }

    static readonly Info Christmas = new Info
    {
        kind = SeasonKind.Christmas, carId = "natal", saveKey = "xmas_gifts_", telemetry = "xmas_car_unlocked",
        popupTitle = "FELIZ NATAL!", popupText = "pegue os presentes",
        barGoal = "PICAPE DO NOEL  {0}/{1} PRESENTES\n<size=75%>NATAL: {2}</size>",
        barWon = "PICAPE DO NOEL CONQUISTADA!\n<size=75%>NATAL: {0}</size>",
        buttonGoal = "<size=70%>EVENTO DE NATAL\n{0}/{1} PRESENTES</size>", buttonOff = "<size=70%>EXCLUSIVO DO NATAL</size>",
        carUnlocked = "PICAPE DO NOEL LIBERADA NA GARAGEM!",
        gained = "+{0} presentes", gainedGoal = "+{0} presentes   ({1}/{2} para a Picape do Noel)",
        reminder = "Faltam {0} presentes para a Picape do Noel!",
        color = new Color(1f, 0.5f, 0.5f), barColor = new Color(0.62f, 0.08f, 0.13f),
        biomes = new[]
        {
            new BiomeManager.Biome { name = "NATAL NA NEVE", sky = new Color(0.78f, 0.85f, 0.94f), ground = new Color(0.94f, 0.96f, 0.99f),
                leaves = new Color(0.9f, 0.94f, 0.98f), leavesDark = new Color(0.12f, 0.36f, 0.24f),
                zenith = new Color(0.36f, 0.58f, 0.86f), hills = new Color(0.62f, 0.74f, 0.88f), sunColor = new Color(1f, 0.97f, 0.85f), hillHeight = 1.2f,
                light = new Color(0.92f, 0.95f, 1f), lightIntensity = 1.2f, ambient = new Color(0.78f, 0.82f, 0.92f) },
            new BiomeManager.Biome { name = "NOITE FELIZ", sky = new Color(0.06f, 0.08f, 0.22f), ground = new Color(0.55f, 0.6f, 0.75f),
                leaves = new Color(0.55f, 0.6f, 0.72f), leavesDark = new Color(0.06f, 0.2f, 0.16f),
                zenith = new Color(0.02f, 0.02f, 0.1f), hills = new Color(0.2f, 0.26f, 0.46f), sunColor = new Color(0.96f, 0.96f, 0.86f),
                clouds = new Color(0.3f, 0.35f, 0.55f, 0.35f), stars = 1f, hillHeight = 1.2f,
                light = new Color(0.6f, 0.68f, 1f), lightIntensity = 0.55f, ambient = new Color(0.32f, 0.36f, 0.55f) },
        },
    };

    static readonly Info Summer = new Info
    {
        kind = SeasonKind.Summer, carId = "verao", saveKey = "summer_items_", telemetry = "summer_car_unlocked",
        popupTitle = "É VERÃO!", popupText = "pegue os cocos",
        barGoal = "JIPE DA PRAIA  {0}/{1} COCOS\n<size=75%>VERÃO: {2}</size>",
        barWon = "JIPE DA PRAIA CONQUISTADO!\n<size=75%>VERÃO: {0}</size>",
        buttonGoal = "<size=70%>EVENTO DE VERÃO\n{0}/{1} COCOS</size>", buttonOff = "<size=70%>EXCLUSIVO DO VERÃO</size>",
        carUnlocked = "JIPE DA PRAIA LIBERADO NA GARAGEM!",
        gained = "+{0} cocos", gainedGoal = "+{0} cocos   ({1}/{2} para o Jipe da Praia)",
        reminder = "Faltam {0} cocos para o Jipe da Praia!",
        color = new Color(0.45f, 0.95f, 0.6f), barColor = new Color(0f, 0.42f, 0.55f),
        biomes = new[]
        {
            new BiomeManager.Biome { name = "PRAIA", sky = new Color(0.45f, 0.82f, 0.97f), ground = new Color(0.97f, 0.87f, 0.62f),
                leaves = new Color(0.25f, 0.68f, 0.28f), leavesDark = new Color(0.14f, 0.5f, 0.28f),
                zenith = new Color(0.05f, 0.42f, 0.86f), hills = new Color(0.16f, 0.56f, 0.55f), hillHeight = 0.75f,
                light = new Color(1f, 0.97f, 0.88f), lightIntensity = 1.4f, ambient = new Color(0.78f, 0.82f, 0.85f) },
            new BiomeManager.Biome { name = "PÔR DO SOL", sky = new Color(1f, 0.6f, 0.42f), ground = new Color(0.93f, 0.7f, 0.5f),
                leaves = new Color(0.3f, 0.45f, 0.22f), leavesDark = new Color(0.2f, 0.34f, 0.24f),
                zenith = new Color(0.42f, 0.22f, 0.55f), hills = new Color(0.5f, 0.24f, 0.42f), sunColor = new Color(1f, 0.9f, 0.45f),
                sun = new Vector3(-5f, 4.2f, 2.4f), clouds = new Color(1f, 0.72f, 0.62f, 0.9f), hillHeight = 0.6f,
                light = new Color(1f, 0.76f, 0.55f), lightIntensity = 1.2f, ambient = new Color(0.8f, 0.6f, 0.6f) },
            new BiomeManager.Biome { name = "LUAU", sky = new Color(0.08f, 0.1f, 0.28f), ground = new Color(0.42f, 0.4f, 0.44f),
                leaves = new Color(0.1f, 0.3f, 0.2f), leavesDark = new Color(0.07f, 0.2f, 0.16f),
                zenith = new Color(0.02f, 0.02f, 0.12f), hills = new Color(0.03f, 0.05f, 0.16f), sunColor = new Color(0.98f, 0.96f, 0.82f),
                clouds = new Color(0.25f, 0.28f, 0.5f, 0.35f), stars = 1f, hillHeight = 0.75f,
                light = new Color(0.62f, 0.68f, 1f), lightIntensity = 0.6f, ambient = new Color(0.32f, 0.34f, 0.52f) },
        },
    };

    static DateTime Now => DateTime.Now;

    /// <summary>Evento de hoje, ou null fora de época.</summary>
    public static Info Current
    {
        get
        {
            switch (forced ??= ReadArgs())
            {
                case (int)SeasonKind.None: return null;
                case (int)SeasonKind.Christmas: return Christmas;
                case (int)SeasonKind.Summer: return Summer;
            }
            var d = Now;
            if (d.Month == 12) return d.Day <= 25 ? Christmas : Summer;
            return d.Month < 3 || (d.Month == 3 && d.Day <= 20) ? Summer : null;
        }
    }

    public static bool Active => Current != null;
    public static bool Is(SeasonKind kind) => Current != null && Current.kind == kind;

    /// <summary>Evento que dá este carro (mesmo fora de época), ou null se o carro não é de evento.</summary>
    public static Info ForCar(string exclusiveId) =>
        exclusiveId == Christmas.carId ? Christmas : exclusiveId == Summer.carId ? Summer : null;

    const int ByDate = -1;
    static int? forced;

    static int ReadArgs()
    {
        var args = Environment.GetCommandLineArgs();
        if (Array.IndexOf(args, "-noevent") >= 0) return (int)SeasonKind.None;
        if (Array.IndexOf(args, "-xmas") >= 0) return (int)SeasonKind.Christmas;
        if (Array.IndexOf(args, "-summer") >= 0) return (int)SeasonKind.Summer;
        return ByDate;
    }

    /// <summary>Ano da edição: o verão que começa em dezembro de 2026 e acaba em março de 2027 é a edição 2026.</summary>
    static int Edition => Now.Month <= 3 ? Now.Year - 1 : Now.Year;

    /// <summary>Itens do evento atual já juntados (presentes ou cocos).</summary>
    public static int Gifts => Active ? PlayerPrefs.GetInt(Current.saveKey + Edition, 0) : 0;

    /// <summary>Data/hora em que o evento atual acaba.</summary>
    static DateTime EndsAt => Is(SeasonKind.Christmas) ? new DateTime(Edition, 12, 26) : new DateTime(Edition + 1, 3, 21);

    public static string TimeLeftText
    {
        get
        {
            var left = EndsAt - Now;
            if (left.TotalDays >= 1) return Loc.F("ACABA EM {0} DIAS", (int)left.TotalDays);
            if (left.TotalHours >= 1) return Loc.F("ACABA EM {0} H", (int)left.TotalHours);
            return Loc.T("ÚLTIMAS HORAS!");
        }
    }

    /// <summary>Soma itens do evento. Retorna true se este depósito desbloqueou o carro.</summary>
    public static bool AddGifts(int count)
    {
        var ev = Current;
        if (count <= 0 || ev == null) return false;
        int before = Gifts;
        int after = before + count;
        PlayerPrefs.SetInt(ev.saveKey + Edition, after);
        PlayerPrefs.Save();
        if (before >= GiftGoal || after < GiftGoal) return false;

        var catalog = CarCatalog.Load();
        int car = catalog != null ? catalog.IndexOfExclusive(ev.carId) : -1;
        if (car < 0 || SaveData.IsCarUnlocked(car, catalog.Get(car).price)) return false;
        SaveData.UnlockCar(car);
        Telemetry.Log(ev.telemetry);
        return true;
    }
}
