using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// The closer a TA gets, the scarier it feels:
///  - a heartbeat gets louder and faster
///  - the screen edges close in (red vignette + slight distortion)
///  - emergency lights and your flashlight near the TA start to stutter
/// Works with any number of TAs. Put it on the Power Outage System (or any object).
/// </summary>
public class TAProximityEffects : MonoBehaviour
{
    [Header("Distances")]
    [Tooltip("Effects start when a TA is this close.")]
    public float startDistance = 14f;
    [Tooltip("Effects are at full strength at this distance.")]
    public float fullDistance = 3f;

    [Header("Heartbeat")]
    public bool heartbeat = true;
    public AudioClip heartbeatClip; // optional, a beat is generated if empty
    [Range(0f, 1f)] public float maxHeartbeatVolume = 0.9f;
    public Vector2 beatInterval = new Vector2(1.1f, 0.4f); // far -> close

    [Header("Screen")]
    public bool screenEffects = true;
    [Range(0f, 1f)] public float maxVignette = 0.55f;
    [Range(0f, 1f)] public float maxChromatic = 0.6f;

    [Header("Light interference")]
    public bool lightInterference = true;
    [Tooltip("Emergency lights within this distance of a TA stutter.")]
    public float lightInterferenceRadius = 7f;
    [Tooltip("Stutters per second at full strength.")]
    public float interferenceRate = 2.5f;

    /// <summary>0 = no TA nearby, 1 = TA right next to the player.</summary>
    public float Danger { get; private set; }

    private Transform player;
    private TAController[] tas = new TAController[0];
    private EmergencyLight[] emergencyLights = new EmergencyLight[0];
    private Flashlight flashlight;
    private AudioSource heartSource;
    private float nextBeat;
    private Volume volume;
    private Vignette vignette;
    private ChromaticAberration chroma;
    private float refreshTimer;

    void Start()
    {
        Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        player = cam != null ? cam.transform : null;

        heartSource = gameObject.AddComponent<AudioSource>();
        heartSource.playOnAwake = false;
        heartSource.spatialBlend = 0f;
        if (heartbeatClip == null) heartbeatClip = MakeHeartbeat();

        if (screenEffects) BuildVolume();
        Refresh();
    }

    void Update()
    {
        refreshTimer -= Time.deltaTime;
        if (refreshTimer <= 0f) { Refresh(); refreshTimer = 2f; }
        if (player == null) return;

        // how close is the nearest TA?
        float nearest = float.MaxValue;
        foreach (TAController ta in tas)
        {
            if (ta == null || !ta.isActiveAndEnabled) continue;
            float d = Vector3.Distance(Flat(ta.transform.position), Flat(player.position));
            if (d < nearest) nearest = d;
        }
        float target = nearest == float.MaxValue ? 0f
            : 1f - Mathf.Clamp01((nearest - fullDistance) / Mathf.Max(0.01f, startDistance - fullDistance));
        Danger = Mathf.MoveTowards(Danger, target, Time.deltaTime * 1.5f);

        UpdateHeartbeat();
        UpdateScreen();
        UpdateInterference();
    }

    private void UpdateHeartbeat()
    {
        if (!heartbeat || heartbeatClip == null || Danger <= 0.01f) return;
        if (Time.time >= nextBeat)
        {
            heartSource.PlayOneShot(heartbeatClip, Danger * maxHeartbeatVolume);
            nextBeat = Time.time + Mathf.Lerp(beatInterval.x, beatInterval.y, Danger);
        }
    }

    private void UpdateScreen()
    {
        if (volume == null) return;
        // pulse with the heartbeat
        float pulse = 1f + 0.15f * Mathf.Sin(Time.time * Mathf.Lerp(5f, 14f, Danger));
        volume.weight = Danger;
        vignette.intensity.value = Mathf.Clamp01(maxVignette * pulse);
        chroma.intensity.value = maxChromatic * Danger;
    }

    private void UpdateInterference()
    {
        if (!lightInterference) return;

        foreach (TAController ta in tas)
        {
            if (ta == null || !ta.isActiveAndEnabled) continue;
            Vector3 taPos = ta.transform.position;

            foreach (EmergencyLight e in emergencyLights)
            {
                if (e == null || !e.IsOn) continue;
                float d = Vector3.Distance(Flat(e.transform.position), Flat(taPos));
                if (d > lightInterferenceRadius) continue;
                float strength = 1f - d / lightInterferenceRadius;
                if (Random.value < interferenceRate * strength * Time.deltaTime)
                    e.Glitch(Random.Range(0.1f, 0.35f));
            }
        }

        // your flashlight stutters when the TA is close
        if (flashlight != null && flashlight.IsOn && Danger > 0.4f &&
            Random.value < interferenceRate * (Danger - 0.4f) * 1.6f * Time.deltaTime)
            flashlight.Glitch(Random.Range(0.1f, 0.3f));
    }

    private void Refresh()
    {
        tas = FindObjectsByType<TAController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        emergencyLights = FindObjectsByType<EmergencyLight>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (flashlight == null) flashlight = FindAnyObjectByType<Flashlight>();
    }

    private void BuildVolume()
    {
        Camera cam = Camera.main;
        var camData = cam != null ? cam.GetComponent<UniversalAdditionalCameraData>() : null;
        if (camData != null) camData.renderPostProcessing = true;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        vignette = profile.Add<Vignette>(true);
        vignette.color.Override(new Color(0.35f, 0f, 0f));
        vignette.intensity.Override(maxVignette);
        vignette.smoothness.Override(0.6f);
        chroma = profile.Add<ChromaticAberration>(true);
        chroma.intensity.Override(0f);

        volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 60f; // above the outage look
        volume.weight = 0f;
        volume.sharedProfile = profile;
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    // "lub-dub" generated in code so no audio file is needed
    private static AudioClip MakeHeartbeat()
    {
        const int rate = 44100;
        int samples = Mathf.RoundToInt(rate * 0.55f);
        var data = new float[samples];
        AddThump(data, rate, 0f, 55f, 1f);
        AddThump(data, rate, 0.17f, 48f, 0.7f);
        var clip = AudioClip.Create("Heartbeat", samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static void AddThump(float[] data, int rate, float start, float freq, float amp)
    {
        int s0 = Mathf.RoundToInt(start * rate);
        for (int i = s0; i < data.Length; i++)
        {
            float t = (i - s0) / (float)rate;
            float env = Mathf.Exp(-t * 22f) * Mathf.Clamp01(t * 400f);
            float f = freq * (1f - 0.3f * Mathf.Clamp01(t * 8f));
            data[i] += Mathf.Sin(2f * Mathf.PI * f * t) * env * amp;
        }
    }
}
