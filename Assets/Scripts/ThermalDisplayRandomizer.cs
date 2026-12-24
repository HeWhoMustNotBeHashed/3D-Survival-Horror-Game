using TMPro;
using UnityEngine;

public class ThermalDisplayRandomizer : MonoBehaviour
{
    [Header("Display Reference")]
    [SerializeField] private TMP_Text digitsText;
    [SerializeField] private string numberFormat = "0.0";

    [Header("Random Reading Settings")]
    [SerializeField] private float minTemp = 34.0f;
    [SerializeField] private float maxTemp = 45.0f;
    [SerializeField] private float updateInterval = 0.75f;
    [SerializeField] private bool smoothLerp = false;
    [SerializeField] private float lerpSpeed = 8f;

    private float timer;
    private float targetTemp;
    private float currentTemp;

    private void Start()
    {
        if (digitsText == null)
        {
            digitsText = GetComponentInChildren<TMP_Text>();
        }

        targetTemp = Random.Range(minTemp, maxTemp);
        currentTemp = targetTemp;
        ApplyText(currentTemp);
    }

    private void Update()
    {
        if (digitsText == null) return;

        timer += Time.deltaTime;
        if (timer >= updateInterval)
        {
            timer = 0f;
            targetTemp = Random.Range(minTemp, maxTemp);
        }

        if (smoothLerp)
        {
            currentTemp = Mathf.Lerp(currentTemp, targetTemp, Time.deltaTime * lerpSpeed);
        }
        else
        {
            currentTemp = targetTemp;
        }

        ApplyText(currentTemp);
    }

    public void SetTemperature(float newTemp)
    {
        targetTemp = newTemp;
        if (!smoothLerp)
        {
            currentTemp = newTemp;
            ApplyText(currentTemp);
        }
    }

    private void ApplyText(float value)
    {
        digitsText.text = value.ToString(numberFormat);
    }
}