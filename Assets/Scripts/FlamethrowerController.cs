using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class FlamethrowerController : MonoBehaviour
{
    [SerializeField] private GameObject flame;
    [SerializeField, Min(1)] private float maxHeat = 100f;
    [SerializeField] private float currentHeat;
    [SerializeField] private float heatPerSecond = 20f;
    [SerializeField] private float coolingDelay = 0.5f;
    [SerializeField, Min(.01f)] private float coolingDuration = 3f;
    [SerializeField] private Slider heatBar;
    [SerializeField] private Image heatFill;
    [SerializeField] private Text heatLabel;
    [SerializeField] private Color normalColor;
    [SerializeField] private Color overheatedColor;
    [SerializeField] private RectTransform pauseButton;

    private bool isFiring, isOverheated;
    private bool inputAllowed = true;
    private int ignoreThroughFrame = -1;
    private float coolingTimer;
    public bool Firing => isFiring;
    public bool Overheated => isOverheated;
    public int HeatPercent => Mathf.RoundToInt(100f * currentHeat / maxHeat);

    public void SetInput(bool allowed)
    {
        inputAllowed = allowed;
        if (!allowed) EndFire();
        // Одно и то же нажатие не должно закрывать меню и включать огонь.
        ignoreThroughFrame = Time.frameCount;
    }

    public void ResetWeapon()
    {
        isFiring = isOverheated = false;
        currentHeat = coolingTimer = 0f;
        flame.SetActive(false);
        flame.GetComponent<FlameDamage>().ResetTicks();
        UpdateHeatUI();
    }

    // Вызывается из KeeperMovement по событию Attack / On Pressed.
    public void BeginFire()
    {
        if (!inputAllowed || Time.frameCount <= ignoreThroughFrame || isOverheated || isFiring) return;
        if (pauseButton && Mouse.current != null &&
            RectTransformUtility.RectangleContainsScreenPoint(pauseButton, Mouse.current.position.ReadValue()))
            return;

        isFiring = true;
        coolingTimer = 0f;
        flame.SetActive(true);
    }

    public void EndFire()
    {
        if (!isFiring) return;

        isFiring = false;
        flame.SetActive(false);
        coolingTimer = coolingDelay;
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (isFiring)
        {
            currentHeat = Mathf.MoveTowards(currentHeat, maxHeat, heatPerSecond * Time.deltaTime);
            if (currentHeat >= maxHeat)
            {
                isOverheated = true;
                EndFire();
            }
        }
        else if (coolingTimer > 0f)
        {
            coolingTimer -= Time.deltaTime;
        }
        else
        {
            currentHeat = Mathf.MoveTowards(currentHeat, 0f, maxHeat / coolingDuration * Time.deltaTime);
            if (currentHeat <= 0f) isOverheated = false;
        }
        UpdateHeatUI();
    }

    private void UpdateHeatUI()
    {
        heatBar.value = currentHeat;
        heatFill.color = isOverheated ? overheatedColor : normalColor;
        heatLabel.text = isOverheated ? "Перегрев" : "Нагрев";
        heatLabel.color = isOverheated ? overheatedColor : new Color32(251, 236, 209, 255);
    }
}
