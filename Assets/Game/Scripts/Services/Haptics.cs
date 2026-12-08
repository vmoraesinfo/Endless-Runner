using UnityEngine;

public static class Haptics
{
    public static void Crash()
    {
#if UNITY_ANDROID || UNITY_IOS
        if (SaveData.Vibration) Handheld.Vibrate();
#endif
    }

    /// <summary>Toque curto (raspão perfeito). No Android usa um pulso de 25 ms em vez da vibração longa padrão.</summary>
    public static void Tap()
    {
        if (!SaveData.Vibration) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            vibrator?.Call("vibrate", 25L);
        }
        catch (System.Exception) { }
#endif
    }
}
