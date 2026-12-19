using UnityEngine;
using UnityEngine.UI;

public class FlamethrowerController : MonoBehaviour
{
    [SerializeField] private GameObject flame;
    [SerializeField] private float maxHeat = 100f;
    [SerializeField] private float currentHeat = 0f;
    [SerializeField] private float heatPerSecond = 20f;
    [SerializeField] private float coolingDelay = 0.5f;
    [SerializeField] private float coolingDuration = 3f;
    [SerializeField] private Slider heatBar;
    [SerializeField] private Image heatFill;
    [SerializeField] private Text heatLabel;
    [SerializeField] private Color normalColor;
    [SerializeField] private Color overheatedColor;
    private bool isFiring = false;
    private bool isOverheated = false;
    private float coolingTimer = 0f;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void BeginFire()
    {
        if (isOverheated || isFiring) return;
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
    // Update is called once per frame
    void Update()
    {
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
            currentHeat = Mathf.MoveTowards(currentHeat, 0f, (maxHeat / coolingDuration) * Time.deltaTime);
            if (currentHeat <= 0f)
            {
                isOverheated = false;
            }
        }
        UpdateHeatUI();
    }
    private void UpdateHeatUI()
    {
        heatBar.value = currentHeat;
        if (isOverheated)
        {
            heatFill.color = overheatedColor;
            heatLabel.text = "ПЕРЕГРЕВ";
        }
        else
        {
            heatFill.color = normalColor;
            heatLabel.text = "Нагрев";
        }
    }
}
