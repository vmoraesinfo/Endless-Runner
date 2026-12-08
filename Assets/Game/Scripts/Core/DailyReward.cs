using System;
using UnityEngine;

/// <summary>
/// Calendário de 7 dias seguidos. O dia 7 da primeira semana completa dá o carro exclusivo
/// do calendário (Lenda Dourada); depois disso o dia 7 dá moedas.
/// Perder um dia volta a sequência para o dia 1. Dá para dobrar o prêmio em moedas com um vídeo.
/// </summary>
public static class DailyReward
{
    public const string CalendarCarId = "calendario";
    public const int Days = 7;
    const string LastKey = "daily_last";
    const string StreakKey = "daily_streak";
    static readonly int[] Rewards = { 50, 75, 100, 150, 200, 250, 500 };

    static int Today => ToInt(DateTime.Now.Date);
    static int Yesterday => ToInt(DateTime.Now.Date.AddDays(-1));
    static int ToInt(DateTime d) => d.Year * 10000 + d.Month * 100 + d.Day;

    public static bool Available => PlayerPrefs.GetInt(LastKey, 0) != Today;

    /// <summary>Dia da sequência (1..7) que será resgatado agora.</summary>
    public static int NextDay
    {
        get
        {
            int last = PlayerPrefs.GetInt(LastKey, 0);
            int streak = PlayerPrefs.GetInt(StreakKey, 0);
            if (last != Yesterday) return 1;
            return streak % Rewards.Length + 1;
        }
    }

    /// <summary>Último dia resgatado da sequência atual (0 se ainda não resgatou nenhum ou a sequência quebrou).</summary>
    public static int ClaimedDay
    {
        get
        {
            int last = PlayerPrefs.GetInt(LastKey, 0);
            if (last == Today) return PlayerPrefs.GetInt(StreakKey, 0);
            return NextDay - 1;
        }
    }

    public static int RewardFor(int day) => Rewards[Mathf.Clamp(day, 1, Rewards.Length) - 1];

    static int CalendarCar
    {
        get
        {
            var catalog = CarCatalog.Load();
            return catalog != null ? catalog.IndexOfExclusive(CalendarCarId) : -1;
        }
    }

    /// <summary>O dia 7 ainda dá o carro exclusivo?</summary>
    public static bool CarPending
    {
        get
        {
            int car = CalendarCar;
            return car >= 0 && !SaveData.IsCarUnlocked(car, CarCatalog.Load().Get(car).price);
        }
    }

    public static string CarName => CalendarCar >= 0 ? Loc.T(CarCatalog.Load().Get(CalendarCar).displayName) : "";

    /// <summary>Resgata o dia. Retorna as moedas dadas; carUnlocked indica se liberou o carro exclusivo.</summary>
    public static int Claim(out bool carUnlocked)
    {
        carUnlocked = false;
        if (!Available) return 0;
        int day = NextDay;
        int reward = RewardFor(day);
        if (day == Days && CarPending)
        {
            SaveData.UnlockCar(CalendarCar);
            carUnlocked = true;
        }
        PlayerPrefs.SetInt(LastKey, Today);
        PlayerPrefs.SetInt(StreakKey, day);
        SaveData.Coins += reward;
        return reward;
    }

    public static int Claim() => Claim(out _);
}
