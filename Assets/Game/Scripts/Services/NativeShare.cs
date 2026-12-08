using System;
using UnityEngine;

/// <summary>
/// Recursos nativos do Android sem plugin extra:
///  - Compartilhar um texto (WhatsApp, Instagram, etc.) pela folha de compartilhamento do sistema.
///  - Pedir avaliação dentro do jogo (Google Play In-App Review). A biblioteca
///    com.google.android.play:review entra pelo External Dependency Manager (ReviewDependencies.xml).
///    O Google decide se a janela aparece (cota por usuário); nunca dá para saber se avaliou.
/// </summary>
public static class NativeShare
{
    public const string StoreUrl = "https://play.google.com/store/apps/details?id=com.fontanamoraesgames.trafficrush";

    const string ReviewAskedKey = "review_asked";
    const string RunsKey = "runs_total";

    static bool OnAndroid => Application.platform == RuntimePlatform.Android;

    public static void ShareText(string text)
    {
        Telemetry.Log("share");
        if (!OnAndroid) { Debug.Log("[Share] " + text); return; }
        try
        {
            using var intentClass = new AndroidJavaClass("android.content.Intent");
            using var intent = new AndroidJavaObject("android.content.Intent");
            intent.Call<AndroidJavaObject>("setAction", intentClass.GetStatic<string>("ACTION_SEND"));
            intent.Call<AndroidJavaObject>("setType", "text/plain");
            intent.Call<AndroidJavaObject>("putExtra", intentClass.GetStatic<string>("EXTRA_TEXT"), text);
            using var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Compartilhar recorde");
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call("startActivity", chooser);
        }
        catch (Exception e) { Debug.LogWarning("[Share] " + e.Message); }
    }

    /// <summary>Conta uma partida (para só pedir avaliação de quem já jogou algumas).</summary>
    public static int CountRun()
    {
        int runs = PlayerPrefs.GetInt(RunsKey, 0) + 1;
        PlayerPrefs.SetInt(RunsKey, runs);
        return runs;
    }

    /// <summary>
    /// Pede avaliação num momento bom (acabou de bater o recorde), no máximo 1 vez a cada 30 dias
    /// e só depois de 5 partidas.
    /// </summary>
    public static void MaybeAskReview(bool newBest)
    {
        if (!newBest || PlayerPrefs.GetInt(RunsKey, 0) < 5) return;
        long last = long.TryParse(PlayerPrefs.GetString(ReviewAskedKey, "0"), out var t) ? t : 0;
        if (DateTime.UtcNow.Ticks - last < TimeSpan.FromDays(30).Ticks) return;
        PlayerPrefs.SetString(ReviewAskedKey, DateTime.UtcNow.Ticks.ToString());
        PlayerPrefs.Save();
        Telemetry.Log("review_prompt");
        if (OnAndroid) RequestReview();
        else Debug.Log("[Review] Pediria avaliação aqui.");
    }

    static void RequestReview()
    {
        try
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var factory = new AndroidJavaClass("com.google.android.play.core.review.ReviewManagerFactory");
            var manager = factory.CallStatic<AndroidJavaObject>("create", activity);
            var request = manager.Call<AndroidJavaObject>("requestReviewFlow");
            request.Call<AndroidJavaObject>("addOnCompleteListener", new TaskListener(task =>
            {
                if (!task.Call<bool>("isSuccessful")) return;
                var info = task.Call<AndroidJavaObject>("getResult");
                manager.Call<AndroidJavaObject>("launchReviewFlow", activity, info);
            }));
        }
        catch (Exception e) { Debug.LogWarning("[Review] " + e.Message); }
    }

    class TaskListener : AndroidJavaProxy
    {
        readonly Action<AndroidJavaObject> done;
        public TaskListener(Action<AndroidJavaObject> done) : base("com.google.android.gms.tasks.OnCompleteListener") => this.done = done;
        // Chamado pelo Java: void onComplete(Task task)
        public void onComplete(AndroidJavaObject task)
        {
            try { done(task); }
            catch (Exception e) { Debug.LogWarning("[Review] " + e.Message); }
        }
    }
}
