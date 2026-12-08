using System;
using System.Collections.Generic;
using UnityEngine;

public enum MissionType { CoinsTotal, NearMissInRun, DistanceInRun, NitroTotal, RunsTotal, ComboInRun }

/// <summary>
/// Missões diárias: 3 por dia, renovadas à meia-noite. Cada missão resgatada dá moedas e 1 estrela
/// para o baú semanal (abre com <see cref="WeeklyGoal"/> estrelas; zera toda segunda-feira).
/// A dificuldade sobe a cada missão resgatada (nível).
/// Missões "InRun" valem o melhor resultado numa única corrida; "Total" acumulam entre corridas.
/// </summary>
public static class Missions
{
    [Serializable]
    public class Mission
    {
        public MissionType type;
        public int target;
        public int progress;
        public int reward;
        public bool claimed;
        public bool Done => progress >= target;
        public bool Claimable => Done && !claimed;
    }

    [Serializable]
    class SaveBlob
    {
        public int level;
        public int day;
        public int week;
        public int stars;
        public bool chestClaimed;
        public List<Mission> list = new List<Mission>();
    }

    const string Key = "missions_v1";
    public const int ActiveCount = 3;
    public const int WeeklyGoal = 12;
    public const int WeeklyChestCoins = 1500;
    static SaveBlob blob;

    static int Today => ToInt(DateTime.Now.Date);
    static int ToInt(DateTime d) => d.Year * 10000 + d.Month * 100 + d.Day;
    /// <summary>Segunda-feira da semana atual.</summary>
    static int ThisWeek
    {
        get
        {
            var d = DateTime.Now.Date;
            int offset = ((int)d.DayOfWeek + 6) % 7; // segunda = 0
            return ToInt(d.AddDays(-offset));
        }
    }

    static SaveBlob Data
    {
        get
        {
            if (blob == null)
            {
                string json = PlayerPrefs.GetString(Key, "");
                blob = string.IsNullOrEmpty(json) ? new SaveBlob() : JsonUtility.FromJson<SaveBlob>(json);
            }
            Roll();
            return blob;
        }
    }

    /// <summary>Virou o dia: troca as missões (as concluídas e não resgatadas ficam até serem pegas). Virou a semana: zera o baú.</summary>
    static void Roll()
    {
        bool changed = false;
        if (blob.week != ThisWeek)
        {
            blob.week = ThisWeek;
            blob.stars = 0;
            blob.chestClaimed = false;
            changed = true;
        }
        if (blob.day != Today)
        {
            blob.day = Today;
            for (int i = 0; i < blob.list.Count; i++)
                if (!blob.list[i].Claimable) blob.list[i] = null;
            blob.list.RemoveAll(m => m == null);
            changed = true;
        }
        while (blob.list.Count < ActiveCount) { blob.list.Add(Generate()); changed = true; }
        if (changed) Save();
    }

    public static IReadOnlyList<Mission> Active => Data.list;

    public static bool AnyClaimable
    {
        get { foreach (var m in Data.list) if (m.Claimable) return true; return ChestReady; }
    }

    public static int Stars => Data.stars;
    public static bool ChestReady => Data.stars >= WeeklyGoal && !blob.chestClaimed;
    public static bool ChestClaimed => Data.chestClaimed;

    /// <summary>Tempo até as missões renovarem (meia-noite).</summary>
    public static TimeSpan UntilRefresh => DateTime.Now.Date.AddDays(1) - DateTime.Now;

    static void Save() => PlayerPrefs.SetString(Key, JsonUtility.ToJson(blob));

    /// <summary>Acumula progresso. Valores "total" são deltas; valores "InRun" são o resultado atual da corrida.</summary>
    public static void Report(int coinsDelta, int nitroDelta, int runsDelta, int nearMissInRun, int distanceInRun, int comboInRun)
    {
        foreach (var m in Data.list)
        {
            if (m.Done) continue;
            switch (m.type)
            {
                case MissionType.CoinsTotal: m.progress += coinsDelta; break;
                case MissionType.NitroTotal: m.progress += nitroDelta; break;
                case MissionType.RunsTotal: m.progress += runsDelta; break;
                case MissionType.NearMissInRun: m.progress = Mathf.Max(m.progress, nearMissInRun); break;
                case MissionType.DistanceInRun: m.progress = Mathf.Max(m.progress, distanceInRun); break;
                case MissionType.ComboInRun: m.progress = Mathf.Max(m.progress, comboInRun); break;
            }
            m.progress = Mathf.Min(m.progress, m.target);
        }
        Save();
        PlayerPrefs.Save();
    }

    /// <summary>Resgata a missão concluída: credita as moedas e dá 1 estrela do baú semanal.</summary>
    public static int Claim(int index)
    {
        var list = Data.list;
        if (index < 0 || index >= list.Count) return 0;
        var m = list[index];
        if (!m.Claimable) return 0;
        SaveData.Coins += m.reward;
        m.claimed = true;
        blob.level++;
        blob.stars = Mathf.Min(WeeklyGoal, blob.stars + 1);
        Save();
        PlayerPrefs.Save();
        return m.reward;
    }

    public static int ClaimChest()
    {
        if (!ChestReady) return 0;
        blob.chestClaimed = true;
        SaveData.Coins += WeeklyChestCoins;
        Save();
        PlayerPrefs.Save();
        return WeeklyChestCoins;
    }

    static Mission Generate()
    {
        int lv = blob.level;
        var used = new HashSet<MissionType>();
        foreach (var existing in blob.list) used.Add(existing.type);
        var types = (MissionType[])Enum.GetValues(typeof(MissionType));
        MissionType type;
        int guard = 0;
        do { type = types[UnityEngine.Random.Range(0, types.Length)]; } while (used.Contains(type) && ++guard < 50);

        int target = type switch
        {
            MissionType.CoinsTotal => 100 + lv * 30,
            MissionType.NearMissInRun => 3 + lv / 2,
            MissionType.DistanceInRun => 600 + lv * 200,
            MissionType.NitroTotal => 1 + lv / 3,
            MissionType.RunsTotal => 3 + lv / 3,
            MissionType.ComboInRun => Mathf.Min(5, 3 + lv / 3),
            _ => 1
        };
        return new Mission { type = type, target = target, reward = 80 + lv * 20 };
    }

    public static string Describe(Mission m) => m.type switch
    {
        MissionType.CoinsTotal => Loc.F("Junte {0} moedas", m.target),
        MissionType.NearMissInRun => Loc.F("Faça {0} raspões numa corrida", m.target),
        MissionType.DistanceInRun => Loc.F("Percorra {0} m numa corrida", m.target),
        MissionType.NitroTotal => Loc.F("Use o nitro {0}x", m.target),
        MissionType.RunsTotal => Loc.F("Jogue {0} partidas", m.target),
        MissionType.ComboInRun => Loc.F("Chegue ao combo x{0}", m.target),
        _ => "?"
    };
}
