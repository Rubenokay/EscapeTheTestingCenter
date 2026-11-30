using System.Collections;
using UnityEngine;

public sealed class MonitorFlicker : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float selectionChance = 0.5f;
    [SerializeField] private Vector2 flashInterval = new Vector2(3f, 6f);
    [SerializeField] private Vector2 flashDuration = new Vector2(0.5f, 0.9f);
    [SerializeField] private MeshRenderer screenFlashRenderer;
    [SerializeField] private Light linkedFlashLight;

    private PowerOutageController powerOutage;
    private Coroutine flickerRoutine;

    private void Awake()
    {
        SetFlashState(true);
    }

    public void Configure(MeshRenderer renderer, Light flashLight = null)
    {
        screenFlashRenderer = renderer;
        linkedFlashLight = flashLight;
        SetFlashState(true);
    }

    private void Start()
    {
        if (screenFlashRenderer == null)
        {
            Debug.LogError("MonitorFlicker is missing its screen flash renderer.", this);
            enabled = false;
            return;
        }

        powerOutage = FindAnyObjectByType<PowerOutageController>();
        if (powerOutage == null)
            return;

        powerOutage.onOutageStarting.AddListener(BeginOutageFlickering);
        powerOutage.onPowerRestored.AddListener(ShowStaticWhiteScreen);
        if (powerOutage.IsOutage)
            BeginOutageFlickering();
    }

    private void BeginOutageFlickering()
    {
        if (screenFlashRenderer == null)
            return;

        if (flickerRoutine != null)
        {
            StopCoroutine(flickerRoutine);
            flickerRoutine = null;
        }

        SetFlashState(false);
        if (Random.value < selectionChance)
            flickerRoutine = StartCoroutine(FlickerDuringOutage());
    }

    private IEnumerator FlickerDuringOutage()
    {
        while (true)
        {
            SetFlashState(true);
            yield return new WaitForSeconds(Random.Range(flashDuration.x, flashDuration.y));
            SetFlashState(false);
            yield return new WaitForSeconds(Random.Range(flashInterval.x, flashInterval.y));
        }
    }

    private void ShowStaticWhiteScreen()
    {
        if (flickerRoutine != null)
        {
            StopCoroutine(flickerRoutine);
            flickerRoutine = null;
        }

        SetFlashState(true);
    }

    private void SetFlashState(bool isOn)
    {
        if (screenFlashRenderer != null)
            screenFlashRenderer.enabled = isOn;
        if (linkedFlashLight != null)
            linkedFlashLight.enabled = isOn;
    }

    private void OnDestroy()
    {
        if (powerOutage != null)
        {
            powerOutage.onOutageStarting.RemoveListener(BeginOutageFlickering);
            powerOutage.onPowerRestored.RemoveListener(ShowStaticWhiteScreen);
        }

        if (flickerRoutine != null)
            StopCoroutine(flickerRoutine);
    }
}
