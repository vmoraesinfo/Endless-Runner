using System;
using UnityEngine;

/// <summary>
/// Evento de Natal: de 1º de dezembro a 6 de janeiro.
/// Durante o evento a pista ganha neve e luzes, as moedas viram presentes e cada presente coletado
/// conta para desbloquear o carro exclusivo do evento (Picape do Noel).
/// O progresso é por edição (ano do dezembro), então o evento recomeça a cada Natal.
/// Para testar fora da época: argumento de linha de comando -xmas, ou PlayerPrefs "force_xmas" = 1.
/// </summary>
public static class Season
{
    public const string ChristmasCarId = "natal";
    public const int GiftGoal = 1000;

    static DateTime Now => DateTime.Now;

    public static bool ChristmasActive
    {
        get
        {
            if (Forced) return true;
            if (ForcedOff) return false;
            var d = Now;
            return d.Month == 12 || (d.Month == 1 && d.Day <= 6);
        }
    }

    static bool? forced, forcedOff;
    /// <summary>-noxmas: desliga o evento (screenshots da loja que valem o ano todo).</summary>
    static bool ForcedOff => forcedOff ??= Array.IndexOf(Environment.GetCommandLineArgs(), "-noxmas") >= 0;
    static bool Forced => forced ??= Array.IndexOf(Environment.GetCommandLineArgs(), "-xmas") >= 0 || PlayerPrefs.GetInt("force_xmas", 0) == 1;

    /// <summary>Liga/desliga o evento à força (testes).</summary>
    public static void Force(bool on) => forced = on;

    /// <summary>Ano da edição: dezembro de 2026 e janeiro de 2027 são a edição 2026.</summary>
    static int Edition => Now.Month == 1 ? Now.Year - 1 : Now.Year;
    static string GiftsKey => "xmas_gifts_" + Edition;

    public static int Gifts => PlayerPrefs.GetInt(GiftsKey, 0);

    /// <summary>Data/hora em que o evento acaba (fim de 6 de janeiro).</summary>
    public static DateTime EndsAt => new DateTime(Edition + 1, 1, 7);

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

    /// <summary>Soma presentes. Retorna true se este depósito desbloqueou o carro do evento.</summary>
    public static bool AddGifts(int count)
    {
        if (count <= 0 || !ChristmasActive) return false;
        int before = Gifts;
        int after = before + count;
        PlayerPrefs.SetInt(GiftsKey, after);
        PlayerPrefs.Save();
        if (before >= GiftGoal || after < GiftGoal) return false;

        var catalog = CarCatalog.Load();
        int car = catalog != null ? catalog.IndexOfExclusive(ChristmasCarId) : -1;
        if (car < 0 || SaveData.IsCarUnlocked(car, catalog.Get(car).price)) return false;
        SaveData.UnlockCar(car);
        Telemetry.Log("xmas_car_unlocked");
        return true;
    }

    /// <summary>Biomas da Rodovia durante o Natal: dia de neve e noite com luzes.</summary>
    public static BiomeManager.Biome[] ChristmasBiomes => new[]
    {
        new BiomeManager.Biome { name = "NATAL NA NEVE", sky = new Color(0.78f, 0.85f, 0.94f), ground = new Color(0.94f, 0.96f, 0.99f),
            leaves = new Color(0.9f, 0.94f, 0.98f), leavesDark = new Color(0.12f, 0.36f, 0.24f),
            light = new Color(0.92f, 0.95f, 1f), lightIntensity = 1.2f, ambient = new Color(0.78f, 0.82f, 0.92f) },
        new BiomeManager.Biome { name = "NOITE FELIZ", sky = new Color(0.06f, 0.08f, 0.22f), ground = new Color(0.55f, 0.6f, 0.75f),
            leaves = new Color(0.55f, 0.6f, 0.72f), leavesDark = new Color(0.06f, 0.2f, 0.16f),
            light = new Color(0.6f, 0.68f, 1f), lightIntensity = 0.55f, ambient = new Color(0.32f, 0.36f, 0.55f) },
    };
}
