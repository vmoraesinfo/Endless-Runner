using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Telas da corrida: início, HUD (pontos, combo, nitro, power-ups), pausa e fim de jogo.</summary>
public class GameUI : MonoBehaviour
{
    public struct GameOverInfo
    {
        public int score, best, distance, coins, nearMisses;
        public float bestMultiplier;
        public bool newBest, canRevive, canDouble, missionsReady;
        /// <summary>Evento de época: itens da corrida, total do evento (-1 = fora do evento) e se liberou o carro.</summary>
        public int gifts, giftTotal;
        public bool giftCarUnlocked;
        /// <summary>Moedas do presente de boas-vindas (0 = nenhum).</summary>
        public int welcomeBonus;
    }

    [Header("Emoção")]
    public Image flash;
    public TMP_Text announcer;
    public TMP_Text goGiftsText;

    [Header("Painéis")]
    public GameObject startPanel;
    public GameObject hudPanel;
    public GameObject pausePanel;
    public GameObject gameOverPanel;

    [Header("Início")]
    public TMP_Text startBestText;
    public GameObject tutorialHint;
    [Tooltip("Turbinar a largada: botões Escudo, Ímã e Turbo e seus textos.")]
    public Button[] startBoostButtons;
    public TMP_Text[] startBoostLabels;
    public TMP_Text startBoostTitle;
    [Tooltip("Filtro escuro do evento Noite (atrás do HUD).")]
    public Image nightOverlay;

    [Header("HUD")]
    public TMP_Text scoreText;
    public TMP_Text coinsText;
    public TMP_Text multiplierText;
    public Image comboBar;
    public Image nitroFill;
    public TMP_Text nitroLabel;
    public GameObject nitroReadyGlow;
    public TMP_Text powerUpText;
    public RectTransform popupRoot;

    [Header("Pausa")]
    public TMP_Text vibrationText;
    public TMP_Text soundText;
    public TMP_Text musicText;
    public GameObject privacyButton;

    [Header("Fim de jogo")]
    public TMP_Text goScoreText;
    public TMP_Text goBestText;
    public GameObject goNewBest;
    public TMP_Text goCoinsText;
    public TMP_Text goStatsText;
    public GameObject reviveButton;
    public GameObject doubleButton;
    public GameObject missionsHint;

    float nextDoubleCheck;
    bool doubleActive;
    int shownScore = -1;
    int shownCoins = -1;
    float shownMultiplier = -1f;
    Coroutine punch;
    readonly List<TMP_Text> popupPool = new List<TMP_Text>();
    int popupSlot;

    public void ShowStart(int best, bool showTutorial)
    {
        SetOnly(startPanel);
        hudPanel.SetActive(true);
        startBestText.text = best > 0 ? Loc.F("RECORDE: {0:N0} pts", best) : "";
        startBestText.transform.parent.gameObject.SetActive(best > 0); // a placa some junto com o texto
        // Dica de controle só aparece até o jogador completar a primeira partida.
        tutorialHint.SetActive(showTutorial);
    }

    static readonly string[] StartBoostNames = { "ESCUDO", "ÍMÃ", "TURBO" };

    /// <summary>Botões "turbinar a largada": preço, ATIVO quando comprado e apagado sem saldo.</summary>
    public void RefreshStartBoosts(bool[] bought, int[] prices, int coins)
    {
        if (startBoostButtons == null) return;
        if (startBoostTitle != null) startBoostTitle.text = Loc.F("TURBINE A LARGADA   <color=#FFD633>(você tem {0:N0} moedas)</color>", coins);
        for (int i = 0; i < startBoostButtons.Length && i < prices.Length; i++)
        {
            string name = Loc.T(StartBoostNames[i]);
            startBoostLabels[i].text = bought[i]
                ? $"{name}\n<color=#7CFC8A>{Loc.T("ATIVO!")}</color>"
                : $"{name}\n<color=#FFD633>{prices[i]}</color> <size=70%>{Loc.T("moedas")}</size>";
            startBoostButtons[i].interactable = !bought[i] && coins >= prices[i];
        }
    }

    Coroutine nightRoutine;

    /// <summary>Evento Noite: escurece a pista (filtro atrás do HUD) com transição suave.</summary>
    public void SetNight(bool on)
    {
        if (nightOverlay == null || !isActiveAndEnabled) return;
        if (nightRoutine != null) StopCoroutine(nightRoutine);
        nightRoutine = StartCoroutine(NightRoutine(on ? 0.55f : 0f));
    }

    IEnumerator NightRoutine(float target)
    {
        nightOverlay.gameObject.SetActive(true);
        var c = nightOverlay.color;
        while (!Mathf.Approximately(c.a, target))
        {
            c.a = Mathf.MoveTowards(c.a, target, Time.unscaledDeltaTime * 0.6f);
            nightOverlay.color = c;
            yield return null;
        }
        if (target <= 0f) nightOverlay.gameObject.SetActive(false);
    }

    public void ShowHud() => SetOnly(hudPanel);

    public void ShowPause(bool vibration, bool sound)
    {
        SetOnly(pausePanel);
        vibrationText.text = Loc.T(vibration ? "VIBRAÇÃO: LIGADA" : "VIBRAÇÃO: DESLIGADA");
        soundText.text = Loc.T(sound ? "SOM: LIGADO" : "SOM: DESLIGADO");
        musicText.text = Loc.T(SaveData.Music ? "MÚSICA: LIGADA" : "MÚSICA: DESLIGADA");
        // Só aparece para quem está em região que exige (ex.: Europa).
        privacyButton.SetActive(AdsManager.Instance.PrivacyOptionsRequired);
    }

    public void ShowGameOver(GameOverInfo info)
    {
        SetOnly(gameOverPanel);
        goScoreText.text = $"{info.score:N0}";
        goBestText.text = Loc.F("RECORDE: {0:N0}", info.best);
        goNewBest.SetActive(info.newBest);
        goCoinsText.text = Loc.F("+{0} moedas", info.coins)
            + (info.welcomeBonus > 0 ? "  <size=65%><color=#7CFC8A>" + Loc.F("+{0} DE BOAS-VINDAS!", info.welcomeBonus) + "</color></size>" : "");
        goStatsText.text = Loc.F("{0:N0} m   |   {1} raspões   |   combo x{2:0.#}", info.distance, info.nearMisses, info.bestMultiplier);
        reviveButton.SetActive(info.canRevive);
        doubleButton.SetActive(info.canDouble);
        missionsHint.SetActive(info.missionsReady);
        if (goGiftsText != null)
        {
            var ev = Season.Current;
            goGiftsText.gameObject.SetActive(ev != null && info.giftTotal >= 0);
            if (ev == null) return;
            goGiftsText.color = ev.color;
            goGiftsText.text = info.giftCarUnlocked
                ? Loc.T(ev.carUnlocked)
                : info.giftTotal >= Season.GiftGoal
                    ? Loc.F(ev.gained, info.gifts)
                    : Loc.F(ev.gainedGoal, info.gifts, Mathf.Min(info.giftTotal, Season.GiftGoal), Season.GiftGoal);
        }
    }

    // ---------- Emoção ----------

    Coroutine flashRoutine, announceRoutine;

    /// <summary>Clarão rápido na tela inteira (raspão perfeito, batida).</summary>
    public void Flash(Color color)
    {
        if (flash == null) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine(color));
    }

    IEnumerator FlashRoutine(Color color)
    {
        flash.gameObject.SetActive(true);
        float t = 0f;
        const float duration = 0.35f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            flash.color = new Color(color.r, color.g, color.b, color.a * (1f - t / duration));
            yield return null;
        }
        flash.gameObject.SetActive(false);
    }

    /// <summary>Narrador do combo: palavra grande que entra girando e some ("INSANO!").</summary>
    public void Announce(string text, Color color, string subtitle = "")
    {
        if (announcer == null) return;
        if (announceRoutine != null) StopCoroutine(announceRoutine);
        string full = Loc.T(text);
        if (!string.IsNullOrEmpty(subtitle)) full += "\n<size=32%>" + Loc.T(subtitle) + "</size>";
        announceRoutine = StartCoroutine(AnnounceRoutine(full, color));
    }

    IEnumerator AnnounceRoutine(string text, Color color)
    {
        announcer.gameObject.SetActive(true);
        announcer.text = text;
        var rt = announcer.rectTransform;
        float t = 0f;
        const float duration = 1.1f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = t / duration;
            float scale = k < 0.18f ? Mathf.Lerp(2.4f, 0.9f, k / 0.18f) : k < 0.3f ? Mathf.Lerp(0.9f, 1f, (k - 0.18f) / 0.12f) : 1f + (k - 0.3f) * 0.15f;
            rt.localScale = Vector3.one * scale;
            rt.localRotation = Quaternion.Euler(0f, 0f, k < 0.18f ? Mathf.Lerp(-14f, -4f, k / 0.18f) : -4f);
            announcer.color = new Color(color.r, color.g, color.b, k < 0.75f ? 1f : 1f - (k - 0.75f) / 0.25f);
            yield return null;
        }
        announcer.gameObject.SetActive(false);
    }

    public void UpdateHud(int score, int coins)
    {
        if (score != shownScore) { shownScore = score; scoreText.text = score.ToString("N0"); }
        if (coins != shownCoins) { shownCoins = coins; coinsText.text = coins.ToString(); }
    }

    public void UpdateCombo(float multiplier, float timer01)
    {
        if (!Mathf.Approximately(multiplier, shownMultiplier))
        {
            bool up = multiplier > shownMultiplier;
            shownMultiplier = multiplier;
            multiplierText.text = $"x{multiplier:0.#}";
            multiplierText.color = multiplier >= 3f ? new Color(1f, 0.5f, 0.2f) : multiplier > 1f ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 1f, 1f, 0.6f);
            if (up && multiplier > 1f) StartCoroutine(Punch(multiplierText.transform, 0.5f));
        }
        comboBar.fillAmount = timer01;
    }

    public void UpdateNitro(float fill01, bool ready, bool active)
    {
        nitroFill.fillAmount = fill01;
        nitroFill.color = active ? new Color(1f, 0.55f, 0.15f) : ready ? new Color(0.35f, 0.85f, 1f) : new Color(0.25f, 0.55f, 0.9f);
        nitroReadyGlow.SetActive(ready);
        nitroLabel.text = Loc.T(active ? "NITRO!" : ready ? "NITRO PRONTO" : "NITRO");
    }

    public void UpdatePowerUps(float magnetSeconds, int shieldCharges, string eventLabel = "")
    {
        if (Time.unscaledTime >= nextDoubleCheck)
        {
            nextDoubleCheck = Time.unscaledTime + 1f;
            doubleActive = Boosts.DoubleActive;
        }
        string text = doubleActive ? "<color=#FFD633>" + Loc.T("2X MOEDAS") + "</color>" : "";
        if (magnetSeconds > 0f) text += (text.Length > 0 ? "   " : "") + Loc.F("ÍMÃ {0}s", Mathf.CeilToInt(magnetSeconds));
        if (shieldCharges > 0) text += (text.Length > 0 ? "   " : "") + (shieldCharges > 1 ? Loc.F("ESCUDO x{0}", shieldCharges) : Loc.T("ESCUDO"));
        if (!string.IsNullOrEmpty(eventLabel)) text += (text.Length > 0 ? "   " : "") + "<color=#FF9A40>" + eventLabel + "</color>";
        if (powerUpText.text != text) powerUpText.text = text;
    }

    /// <summary>Texto que sobe e some no meio da tela (raspão, nitro, bioma...).</summary>
    public void Popup(string title, string subtitle, Color color, float scale)
    {
        if (popupPool.Count < 4)
        {
            var t = Instantiate(popupRoot.GetChild(0).GetComponent<TMP_Text>(), popupRoot);
            popupPool.Add(t);
        }
        var text = popupPool[popupSlot];
        popupSlot = (popupSlot + 1) % popupPool.Count;
        title = Loc.T(title);
        subtitle = Loc.T(subtitle);
        text.text = string.IsNullOrEmpty(subtitle) ? title : $"{title}\n<size=60%>{subtitle}</size>";
        text.color = color;
        StartCoroutine(AnimatePopup(text, scale));
    }

    IEnumerator AnimatePopup(TMP_Text text, float scale)
    {
        text.gameObject.SetActive(true);
        var rt = (RectTransform)text.transform;
        float t = 0f;
        const float duration = 0.9f;
        Color c = text.color;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = t / duration;
            rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, 160f, k));
            float pop = k < 0.15f ? Mathf.Lerp(0.5f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, (k - 0.15f) / 0.2f);
            rt.localScale = Vector3.one * scale * pop;
            text.color = new Color(c.r, c.g, c.b, k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f);
            yield return null;
        }
        text.gameObject.SetActive(false);
    }

    public void PunchCoins()
    {
        if (punch != null) StopCoroutine(punch);
        punch = StartCoroutine(Punch(coinsText.transform, 0.35f));
    }

    IEnumerator Punch(Transform t, float amount)
    {
        float time = 0f;
        while (time < 0.15f)
        {
            time += Time.unscaledDeltaTime;
            t.localScale = Vector3.one * (1f + amount * Mathf.Sin(time / 0.15f * Mathf.PI));
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    void SetOnly(GameObject panel)
    {
        startPanel.SetActive(panel == startPanel);
        hudPanel.SetActive(panel == hudPanel);
        pausePanel.SetActive(panel == pausePanel);
        gameOverPanel.SetActive(panel == gameOverPanel);
    }
}
