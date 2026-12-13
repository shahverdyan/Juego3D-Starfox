using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameUI : MonoBehaviour
{
    [Header("Screens")]
    [SerializeField] CanvasGroup screens;
    [SerializeField] Transform showcase, displayShip;
    [SerializeField] GameObject menu, credits, victory, defeat;
    [SerializeField] Button play, back, victoryRetry, defeatRetry;
    [SerializeField] Image fade;

    [Header("Flight")]
    [SerializeField] Canvas hud;
    [SerializeField] Image progress;
    [SerializeField] Text sector, resources;
    [SerializeField] GameObject bossPanel;
    [SerializeField] Image bossHealth;
    [SerializeField] Text bossStatus;
    [SerializeField] Color armor = new Color(1f, 0.48f, 0.15f);
    [SerializeField] Color exposed = new Color(0.15f, 0.96f, 1f);

    [Header("Audio")]
    [SerializeField] AudioSource voice;
    [SerializeField] AudioClip selectSound, victorySound, defeatSound;

    int shownLives = -1, shownLaser;
    BossController.State shownState;
    bool shownFury;

    void LateUpdate()
    {
        if (!showcase.gameObject.activeSelf) return;
        // Match the menu's 1280x720 Expand canvas even in a 4:3 window.
        float scale = Mathf.Min(1f, 9f * Screen.width / (16f * Screen.height));
        showcase.localScale = new Vector3(scale, scale, 1f);
        float t = Time.unscaledTime;
        displayShip.localPosition = new Vector3(2.02f, 0.1f + 0.09f * Mathf.Sin(t), 4.95f);
        displayShip.localRotation = Quaternion.Euler(14f + 3f * Mathf.Sin(t * 0.7f),
            -148f + 6f * Mathf.Sin(t * 0.45f), 38f + 5f * Mathf.Sin(t * 0.8f));
    }

    public void ShowScreen(RunController.State state)
    {
        hud.enabled = false;
        bossPanel.SetActive(false);
        fade.color = Color.clear;
        screens.gameObject.SetActive(true);
        showcase.gameObject.SetActive(true);
        screens.interactable = true;
        menu.SetActive(state == RunController.State.Menu);
        credits.SetActive(state == RunController.State.Credits);
        victory.SetActive(state == RunController.State.Victory);
        defeat.SetActive(state == RunController.State.Defeat);
        Button first = state switch
        {
            RunController.State.Credits => back,
            RunController.State.Victory => victoryRetry,
            RunController.State.Defeat => defeatRetry,
            _ => play
        };
        EventSystem.current.SetSelectedGameObject(first.gameObject);
        if (state == RunController.State.Victory) voice.PlayOneShot(victorySound);
        if (state == RunController.State.Defeat) voice.PlayOneShot(defeatSound);
    }

    public void Click() => voice.PlayOneShot(selectSound);

    public void Quit() => Application.Quit();

    public void LockButtons()
    {
        screens.interactable = false;
        EventSystem.current.SetSelectedGameObject(null);
    }

    public void ShowFlight(int checkpoint)
    {
        screens.gameObject.SetActive(false);
        showcase.gameObject.SetActive(false);
        hud.enabled = true;
        bossPanel.SetActive(false);
        ShowSector(checkpoint);
    }

    public void ShowSector(int index)
    {
        sector.text = index switch
        {
            1 => "02    REFINERÍA",
            2 => "03    PINZAS",
            3 => "04    ARENA",
            _ => "01    CINTURÓN"
        };
    }

    public void Refresh(int lives, int laser, float distance, BossController boss)
    {
        progress.fillAmount = distance;
        if (shownLives != lives || shownLaser != laser)
        {
            shownLives = lives;
            shownLaser = laser;
            resources.text = $"VIDAS  {lives}   /   LÁSER  x{laser}";
        }

        bool wasVisible = bossPanel.activeSelf;
        if (wasVisible != (bool)boss) bossPanel.SetActive(boss);
        if (!boss) return;

        bossHealth.fillAmount = boss.HealthFraction;
        if (wasVisible && shownState == boss.Current && shownFury == boss.Fury) return;
        shownState = boss.Current;
        shownFury = boss.Fury;
        bossHealth.color = bossStatus.color = boss.Vulnerable ? exposed : armor;
        string status = shownState switch
        {
            BossController.State.Entering => "EN APROXIMACIÓN",
            BossController.State.Warning => "ALERTA",
            BossController.State.Attacking => "ESQUIVA",
            BossController.State.Opening => "ABRIENDO",
            BossController.State.Exposed => "NÚCLEO EXPUESTO",
            BossController.State.Dying => "NEUTRALIZADO",
            _ => "BLINDADO"
        };
        bossStatus.text = shownFury ? "FURIA   /   " + status : status;
    }

    public IEnumerator FadeTo(float target, float seconds)
    {
        Color color = Color.black;
        color.a = fade.color.a;
        while (color.a != target)
        {
            color.a = Mathf.MoveTowards(color.a, target, Time.deltaTime / seconds);
            fade.color = color;
            yield return null;
        }
    }
}
