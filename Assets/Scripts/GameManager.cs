using System.Collections;
using TMPro;
using UnityEngine;
using NaughtyAttributes;
using System;

public class GameManager : MonoBehaviour
{
    public TextFormatter textFormatter = new();
    public Action OnFormattingChange;

    private DataSaver dataSaver = new();
    private readonly ITimeProvider timeProvider = new SystemTimeProvider();
    [HideInInspector] public Data data = new Data();

    //star
    [SerializeField] private TMP_Text starText;
    [SerializeField] private TMP_Text starGainText;
    [SerializeField] private GameObject AdvancedUpgrades;

    //planet
    [SerializeField] private GameObject planetTabButton;
    [SerializeField] private TMP_Text planetText;

    //nova
    [SerializeField] private GameObject novaTabButton;
    [SerializeField] private TMP_Text novaText;

    private AutobuyManager autoBuyManager;
    private Coroutine multiplierProduction;
    private bool isPaused;
    private bool initialized;

    private void Awake()
    {
        SaveData saveData = dataSaver.LoadGameData().SaveData;
        data = DataConverter.FromSave(saveData);
        autoBuyManager = FindAnyObjectByType<AutobuyManager>();
        ApplyOfflineProgress();
        SetStarGain();
        Save();
        initialized = true;
    }

    private void ApplyOfflineProgress()
    {
        long nowTicks = timeProvider.UtcNow.Ticks;
        if (data.lastSaveUtcTicks <= 0 || data.lastSaveUtcTicks >= nowTicks) return;

        // The online production coroutines award progress once per second.
        double secondsAway = (nowTicks - data.lastSaveUtcTicks) / TimeSpan.TicksPerSecond;
        if (secondsAway <= 0) return;
        double buyCost = autoBuyManager != null ? autoBuyManager.StarUpgradeCost : double.PositiveInfinity;
        OfflineProgress.Apply(data, secondsAway, buyCost);
    }
    void Start()
    {
        OnFormattingChange += UpdateText;

        if (autoBuyManager == null)
        {
            autoBuyManager = FindAnyObjectByType<AutobuyManager>();
        }

        SetStarGain();
        UpdateText();

        StartCoroutine(StarGainPerSecond());

        StartCoroutine(CheckMilestones());
        
        RestoreMilestoneButtons();
        if (data.produceStarGainMult) StartMultiplierProduction();

        if (autoBuyManager != null) autoBuyManager.ActiveAutobuyerRestart();
    }

    public IEnumerator StarGainPerSecond()
    {
        while (true)
        {
            yield return new WaitForSeconds(1);
            data.stars += data.totalStarGain;
            UpdateText();
        }
    }

    public IEnumerator StarGainMultPerSecond()
    {
        while (true)
        {
            yield return new WaitForSeconds(1);
            data.starGainMult += data.starGainMultRate;
            SetStarGain();
            UpdateText();
        }
    }

    public void StartMultiplierProduction()
    {
        if (multiplierProduction == null)
            multiplierProduction = StartCoroutine(StarGainMultPerSecond());
    }

    private void StopMultiplierProduction()
    {
        if (multiplierProduction == null) return;
        StopCoroutine(multiplierProduction);
        multiplierProduction = null;
    }

    private void RestoreMilestoneButtons()
    {
        if (data.milestones[0]) planetTabButton.SetActive(true);
        if (data.milestones[1]) AdvancedUpgrades.SetActive(true);
        if (data.milestones[2]) novaTabButton.SetActive(true);
    }

    private IEnumerator CheckMilestones()
    {
        while (true)
        {
            yield return null;
            //M0
            if (!data.milestones[0] && data.stars >= 1e6)
            {
                data.milestones[0] = true;
                planetTabButton.SetActive(true);
                Save();
            }
            //M1
            if (!data.milestones[1] && data.stars >= 1e10)
            {
                data.milestones[1] = true;
                AdvancedUpgrades.SetActive(true);
                Save();
            }
            //M2
            if (!data.milestones[2] && data.planets >= 1e7)
            {
                data.milestones[2] = true;
                novaTabButton.SetActive(true);
                Save();
            }

            if (data.milestones[0] && data.milestones[1] && data.milestones[2])
            {
                yield break;
            }
        }
    }

    public void UpdateText()
    {
        if (data.currentNotation == notationType.shortend || data.currentNotation == notationType.normal)
        {
            if (data.stars >= 1e36)
            {
                data.currentNotation = notationType.scientific;
            }
        }
        //stars
        var starsString = textFormatter.ReturnText(data.currentNotation, data.stars);
        var starGainString = textFormatter.ReturnText(data.currentNotation, data.totalStarGain) + " stars/s";

        starText.text = starsString;
        starGainText.text = starGainString;

        //planets
        var planetsString = textFormatter.ReturnText(data.currentNotation, data.planets);

        planetText.text = planetsString;

        //nova
        var novaString = textFormatter.ReturnText(data.currentNotation, data.nova);
        novaText.text = novaString;
    }


    public double GetStars()
    {
        return data.stars;
    }
    public void DecereaseStars(double amount)
    {
        data.stars -= amount;
        UpdateText();
    }

    public void SetStarGain()
    {
        data.totalStarGain = data.baseStarGain * data.starGainMult * data.planetStargainMult /* * Math.Pow(2, data.planetStarGainPower)*/;
    }
    public double GetPlanets()
    {
        return data.planets;
    }
    public void DecereasePlanets(int amount)
    {
        data.planets -= amount;
        UpdateText();
    }

    public void ResetStars()
    {
        data.stars = 0;
        data.baseStarGain = 1;
        data.starGainMult = 1;
        data.produceStarGainMult = false;
        data.starGainMultRate = 0;
        data.starPlanetGainIncrease = 0;
        StopMultiplierProduction();
        SetStarGain();
        UpdateText();
    }

    public void ResetPlanets()
    {
        if (autoBuyManager != null) autoBuyManager.StopAutobuyers();
        data.planets = 0;
        data.planetGainBonus = 0;
        data.planetGainMult = 1;
        data.planetStargainMult = 1;
        //data.planetStarGainPower = 0;
        data.autobuyers = new Autobuyer[]
        {
            new Autobuyer{ type = AutobuyerType.StarGainAddition, isActive = false, buyAmount = 1, buyDelay = 1f},
            new Autobuyer{ type = AutobuyerType.StarGainMultProducer, isActive = false, buyAmount = 1, buyDelay = 1f },
            new Autobuyer{ type = AutobuyerType.StarPlanetGain, isActive = false, buyAmount = 1, buyDelay = 1f }
        };
        if (autoBuyManager != null) autoBuyManager.ResetAutobuyerUI();
        ResetStars();
    }

    public void FormatChangeTrigger()
    {
        OnFormattingChange?.Invoke();
    }

    private void OnApplicationPause(bool pause)
    {
        if (!initialized) return;
        if (pause && !isPaused)
        {
            isPaused = true;
            Save();
        }
        else if (!pause && isPaused)
        {
            isPaused = false;
            ApplyOfflineProgress();
            SetStarGain();
            if (data.produceStarGainMult) StartMultiplierProduction();
            UpdateText();
            Save();
        }
    }

    private void OnApplicationFocus(bool focus)
    {
        if (!focus && initialized && !isPaused)
        {
            Save();
        }
    }
    private void OnApplicationQuit()
    {
        if (initialized && !isPaused) Save();
    }

    private void Save()
    {
        data.lastSaveUtcTicks = timeProvider.UtcNow.Ticks;
        SaveData saveData = DataConverter.ToSave(data);
        dataSaver.SaveGameData(saveData);
    }

    [Button]
    public void ResetData()
    {
        dataSaver.ResetData();
    }
}
