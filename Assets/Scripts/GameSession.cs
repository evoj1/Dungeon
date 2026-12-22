using UnityEngine;
using UnityEngine.InputSystem;
using Unity.VisualScripting;

// Единственное место, где переключаются экраны и останавливается игровое время.
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(WaveManager), typeof(DungeonAudio))]
public sealed class GameSession : MonoBehaviour
{
    public enum Phase { Intro, Battle, Pause, Victory, Defeat }

    [SerializeField] private Rigidbody2D keeper;
    [SerializeField] private SpriteRenderer aimPivot;
    [SerializeField] private DungeonHud hud;

    private WaveManager waves;
    private FlamethrowerController weapon;
    private ScriptMachine controls;
    private DungeonAudio sounds;
    private VariableDeclarations stats;
    private Vector2 startPosition;
    private int startHealth;
    private float priorTimeScale;

    public Phase State { get; private set; }
    public int Health => (int)stats.Get("Health");

    private void Awake()
    {
        priorTimeScale = Time.timeScale;
        waves = GetComponent<WaveManager>();
        sounds = GetComponent<DungeonAudio>();
        controls = keeper.GetComponent<ScriptMachine>();
        weapon = keeper.GetComponent<FlamethrowerController>();
        startPosition = keeper.position;
        controls.enabled = false;
        waves.enabled = false;
        Time.timeScale = 0f;
    }

    private void Start()
    {
        stats = keeper.GetComponent<Variables>().declarations;
        startHealth = Health;
        hud.Bind(this);
        Show(Phase.Intro);
    }

    public void StartAttempt()
    {
        if (State == Phase.Battle || State == Phase.Pause) return;

        stats.Set("Health", startHealth);
        keeper.position = startPosition;
        aimPivot.transform.localRotation = Quaternion.identity;
        aimPivot.flipY = false;
        weapon.ResetWeapon();
        waves.BeginRun(keeper.transform);
        hud.ResetStatus(startHealth);
        Show(Phase.Battle);
    }

    public void TogglePause()
    {
        if (State == Phase.Battle && Health > 0 && !waves.Completed) Show(Phase.Pause);
        else if (State == Phase.Pause) Show(Phase.Battle);
    }

    private void Show(Phase next)
    {
        State = next;
        bool playing = next == Phase.Battle;
        Time.timeScale = playing ? 1f : 0f;
        weapon.SetInput(playing);
        controls.enabled = playing;
        keeper.linearVelocity = Vector2.zero;
        aimPivot.enabled = next != Phase.Intro;

        if (next == Phase.Victory || next == Phase.Defeat)
            waves.EndRun();

        hud.Show(next, waves.WaveNumber, waves.WaveCount);
        sounds.StateChanged(next);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            TogglePause();
    }

    private void LateUpdate()
    {
        if (State != Phase.Battle) return;

        // KeeperMovement поворачивает огнемёт в сторону мыши.
        aimPivot.flipY = aimPivot.transform.right.x < 0f;
        int health = Health;
        hud.Refresh(health, startHealth, weapon, waves);
        sounds.Combat(weapon.Firing, health, weapon.Overheated);

        // При одновременной гибели героя и последнего врага приоритет у поражения.
        if (health <= 0) Show(Phase.Defeat);
        else if (waves.Completed) Show(Phase.Victory);
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!Application.isEditor && !focused && State == Phase.Battle)
            TogglePause();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && State == Phase.Battle) TogglePause();
    }

    private void OnDestroy()
    {
        Time.timeScale = priorTimeScale;
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
