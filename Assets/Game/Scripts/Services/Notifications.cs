using System;
using UnityEngine;
#if UNITY_ANDROID
using Unity.Notifications.Android;
#endif

/// <summary>
/// Notificações locais (sem servidor), agendadas quando o jogador sai do jogo e canceladas quando volta:
///  - Recompensa diária pronta (19h do próximo dia que ainda não foi resgatado).
///  - Baú grátis pronto (quando o tempo de espera acabar).
///  - Saudade: 3 dias sem jogar (19h).
/// No Android 13+ pede permissão uma vez, depois da primeira partida (nunca na primeira abertura).
/// </summary>
public class Notifications : MonoBehaviour
{
    const string Channel = "lembretes";
    const int ReminderHour = 19;
    static Notifications instance;

    /// <summary>Chamado pela garagem. Cria o serviço uma vez e cancela o que estava agendado (o jogador voltou).</summary>
    public static void Init()
    {
        if (instance != null || Application.isBatchMode) return;
        var go = new GameObject("Notifications");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Notifications>();
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    bool ready;

    void Start()
    {
        try
        {
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
            {
                Id = Channel,
                Name = Loc.T("Lembretes"),
                Importance = Importance.Default,
                Description = Loc.T("Recompensa diária, baú grátis e eventos"),
            });
            ready = true;
            AndroidNotificationCenter.CancelAllNotifications();
            // Só pede permissão para quem já jogou pelo menos uma partida.
            if (PlayerPrefs.GetInt("runs_total", 0) >= 1 && PlayerPrefs.GetInt("notif_asked", 0) == 0)
            {
                PlayerPrefs.SetInt("notif_asked", 1);
                PlayerPrefs.Save();
                _ = new PermissionRequest();
            }
        }
        catch (Exception e) { Debug.LogWarning("[Notif] " + e.Message); }
    }

    void OnApplicationPause(bool paused)
    {
        if (!ready) return;
        if (paused) Schedule();
        else AndroidNotificationCenter.CancelAllNotifications();
    }

    void OnApplicationQuit()
    {
        if (ready) Schedule();
    }

    static void Send(string title, string text, DateTime when)
    {
        if (when <= DateTime.Now.AddMinutes(1)) return;
        AndroidNotificationCenter.SendNotification(new AndroidNotification
        {
            Title = title,
            Text = text,
            FireTime = when,
        }, Channel);
    }

    static void Schedule()
    {
        try
        {
            AndroidNotificationCenter.CancelAllScheduledNotifications();
            var now = DateTime.Now;

            // Recompensa diária: hoje às 19h se ainda não pegou, senão amanhã às 19h.
            var dailyAt = now.Date.AddHours(ReminderHour);
            if (!DailyReward.Available || dailyAt <= now) dailyAt = dailyAt.AddDays(1);
            int day = DailyReward.Available ? DailyReward.NextDay : Mathf.Min(DailyReward.ClaimedDay + 1, DailyReward.Days);
            string dailyText = day == DailyReward.Days && DailyReward.CarPending
                ? Loc.F("Hoje é o dia 7: o carro {0} te espera!", DailyReward.CarName)
                : Loc.F("Dia {0} do calendário: venha pegar suas moedas.", day);
            if (Season.ChristmasActive && Season.Gifts < Season.GiftGoal)
                dailyText += " " + Loc.F("Faltam {0} presentes para a Picape do Noel!", Season.GiftGoal - Season.Gifts);
            Send(Loc.T("Recompensa diária pronta! 🎁"), dailyText, dailyAt);

            // Baú grátis.
            if (!Boosts.ChestReady)
                Send(Loc.T("Baú grátis liberado!"), Loc.T("Abra agora e ganhe moedas para o próximo carro."), now + Boosts.ChestIn);

            // Saudade: 3 dias sem jogar.
            int best = SaveData.BestScore;
            Send(Loc.T("O trânsito está te esperando 🏁"),
                best > 0 ? Loc.F("Seu recorde é {0:N0}. Consegue passar hoje?", best) : Loc.T("Faça raspões e acelere com nitro!"),
                now.Date.AddDays(3).AddHours(ReminderHour));
        }
        catch (Exception e) { Debug.LogWarning("[Notif] " + e.Message); }
    }
#endif
}
