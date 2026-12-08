using System;
using UnityEngine;

/// <summary>
/// Recompensas por vídeo na garagem (sempre opcionais):
///  - Baú grátis: a cada 4 h, abre com um vídeo e dá moedas aleatórias.
///  - 2x moedas: com um vídeo, todas as moedas coletadas valem o dobro por 10 minutos.
/// Usa o relógio UTC salvo em PlayerPrefs (sobrevive a fechar o app).
/// </summary>
public static class Boosts
{
    public static readonly TimeSpan ChestCooldown = TimeSpan.FromHours(4);
    public static readonly TimeSpan DoubleDuration = TimeSpan.FromMinutes(10);
    const string ChestKey = "chest_next";
    const string DoubleKey = "double_until";

    static DateTime Now => DateTime.UtcNow;

    static DateTime Read(string key)
    {
        string s = PlayerPrefs.GetString(key, "");
        return long.TryParse(s, out long ticks) ? new DateTime(ticks, DateTimeKind.Utc) : DateTime.MinValue;
    }

    static void Write(string key, DateTime value)
    {
        PlayerPrefs.SetString(key, value.Ticks.ToString());
        PlayerPrefs.Save();
    }

    // ---------- Baú ----------

    public static bool ChestReady => Now >= Read(ChestKey);
    public static TimeSpan ChestIn => ChestReady ? TimeSpan.Zero : Read(ChestKey) - Now;

    /// <summary>Abre o baú (depois do vídeo). Retorna as moedas ganhas.</summary>
    public static int OpenChest()
    {
        if (!ChestReady) return 0;
        // Cresce um pouco com o progresso (recorde) para continuar valendo a pena.
        int bonus = Mathf.Min(300, SaveData.BestScore / 200);
        int coins = UnityEngine.Random.Range(120, 301) + bonus;
        SaveData.Coins += coins;
        Write(ChestKey, Now + ChestCooldown);
        return coins;
    }

    // ---------- 2x moedas ----------

    public static bool DoubleActive => Now < Read(DoubleKey);
    public static TimeSpan DoubleLeft => DoubleActive ? Read(DoubleKey) - Now : TimeSpan.Zero;

    public static void StartDouble()
    {
        var from = DoubleActive ? Read(DoubleKey) : Now;
        Write(DoubleKey, from + DoubleDuration);
    }

    public static string Clock(TimeSpan t) =>
        t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";
}
