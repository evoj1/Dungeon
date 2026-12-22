using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Phase = GameSession.Phase;

public sealed class DungeonHud : MonoBehaviour
{
    [Header("Экраны")]
    [SerializeField] private GameObject intro;
    [SerializeField] private GameObject gameplay;
    [SerializeField] private GameObject dialog;

    [Header("Кнопки")]
    [SerializeField] private Button start;
    [SerializeField] private Button pause;
    [SerializeField] private Button primary;
    [SerializeField] private Button exit;

    [Header("Текст")]
    [SerializeField] private Text title;
    [SerializeField] private Text detail;
    [SerializeField] private Text action;
    [SerializeField] private Text healthValue;
    [SerializeField] private Text heatValue;
    [SerializeField] private Text banner;
    [SerializeField] private CanvasGroup announcement;
    [SerializeField] private Slider healthBar;

    private Canvas uiCanvas;
    private float lastScale;
    private int lastHealth, lastHeat, lastWave, lastSeconds;
    private float cueTime;
    private readonly string[] numerals = { "I", "II", "III" };

    private void Awake()
    {
        uiCanvas = GetComponent<Canvas>();
    }

    private void LateUpdate()
    {
        // В окне Game размер текста в пикселях меняется даже при том же формате 16:9.
        float scale = uiCanvas.scaleFactor;
        if (Mathf.Approximately(lastScale, scale)) return;

        lastScale = scale;
        foreach (Text label in GetComponentsInChildren<Text>())
            label.SetAllDirty();
    }

    public void Bind(GameSession game)
    {
        start.onClick.AddListener(game.StartAttempt);
        pause.onClick.AddListener(game.TogglePause);
        exit.onClick.AddListener(game.Quit);
        primary.onClick.AddListener(() =>
        {
            if (game.State == Phase.Pause) game.TogglePause();
            else game.StartAttempt();
        });
    }

    public void ResetStatus(int health)
    {
        lastHealth = lastHeat = lastWave = lastSeconds = -1;
        healthBar.maxValue = health;
        healthBar.value = health;
        announcement.alpha = 0;
    }

    public void Show(Phase phase, int wave, int count)
    {
        bool paused = phase == Phase.Pause;
        bool victory = phase == Phase.Victory;
        bool modal = paused || victory || phase == Phase.Defeat;

        intro.SetActive(phase == Phase.Intro);
        gameplay.SetActive(phase == Phase.Battle || paused);
        dialog.SetActive(modal);
        pause.interactable = !paused;
        if (modal)
        {
            title.text = paused ? "Пауза" : victory ? "Победа" : "Поражение";
            detail.text = victory ? "Разлом запечатан" : paused ?
                $"Волна {wave} из {count}" : $"Хранитель пал в волне {wave} из {count}";
            action.text = paused ? "Продолжить" : "Заново";
        }

        // На игровом поле Enter не должен заново нажать кнопку меню.
        if (EventSystem.current != null)
        {
            GameObject focus = phase == Phase.Intro ? start.gameObject :
                modal ? primary.gameObject : null;
            EventSystem.current.SetSelectedGameObject(focus);
        }
    }

    public void Refresh(int health, int maximum, FlamethrowerController weapon, WaveManager waves)
    {
        if (health != lastHealth)
        {
            lastHealth = health;
            healthValue.text = $"{health} / {maximum}";
        }
        if (weapon.HeatPercent != lastHeat)
        {
            lastHeat = weapon.HeatPercent;
            heatValue.text = lastHeat + "%";
        }

        int seconds = Mathf.CeilToInt(waves.BreakTimer);
        if (waves.WaveNumber != lastWave)
        {
            lastWave = waves.WaveNumber;
            cueTime = 1.55f;
            string label = lastWave <= numerals.Length ? numerals[lastWave - 1] : lastWave.ToString();
            banner.text = "Волна " + label;
        }
        if (seconds > 0 && seconds != lastSeconds)
            banner.text = $"До следующей волны   {seconds}";
        lastSeconds = seconds;
        cueTime = Mathf.Max(0f, cueTime - Time.deltaTime);
        announcement.alpha = seconds > 0 ? 1f : Mathf.Clamp01(cueTime / .4f);
    }
}
