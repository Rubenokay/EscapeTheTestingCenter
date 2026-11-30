using System.Collections;
using UnityEngine;

/// <summary>
/// Creepy sound for the blackout, all generated in code (no audio files needed):
///  - a low, ominous drone that fades in when the power goes out
///  - on every power surge / flicker: the drone swells and you hear slow
///    footsteps somewhere in the room that aren't yours
/// Put it on the Power Outage System.
/// </summary>
public class OutageAmbience : MonoBehaviour
{
    public PowerOutageController power;

    [Header("Drone")]
    [Range(0f, 1f)] public float droneVolume = 0.35f;
    public float droneFadeTime = 6f;
    [Tooltip("How much louder the drone gets during a flicker.")]
    [Range(1f, 3f)] public float surgeSwell = 1.3f;

    [Header("Footsteps on each flicker")]
    public bool footsteps = true;
    [Range(0f, 1f)] public float footstepVolume = 0.35f;
    public Vector2 footstepCount = new Vector2(4, 7);
    public float footstepInterval = 0.6f;
    [Tooltip("How far away the footsteps sound.")]
    public Vector2 footstepDistance = new Vector2(10f, 20f);

    private AudioSource drone;
    private AudioSource steps;
    private AudioClip stepClip;
    private float swell = 1f;
    private Transform listener;

    void Start()
    {
        if (power == null) power = FindAnyObjectByType<PowerOutageController>();
        Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        listener = cam != null ? cam.transform : transform;

        drone = gameObject.AddComponent<AudioSource>();
        drone.clip = MakeDrone();
        drone.loop = true;
        drone.spatialBlend = 0f;
        drone.volume = 0f;
        drone.Play();

        var stepObject = new GameObject("Phantom Footsteps");
        steps = stepObject.AddComponent<AudioSource>();
        steps.spatialBlend = 1f; // 3D, so you can tell which direction they come from
        steps.rolloffMode = AudioRolloffMode.Linear;
        steps.minDistance = 4f;
        steps.maxDistance = 45f;
        stepClip = MakeStep();

        if (power != null) power.onSurge.AddListener(OnSurge);
    }

    void OnDestroy()
    {
        if (power != null) power.onSurge.RemoveListener(OnSurge);
    }

    void Update()
    {
        bool outage = power != null && power.IsOutage;
        float target = outage ? droneVolume * swell : 0f;
        float speed = swell > 1.01f
            ? droneVolume * surgeSwell / 2f                // swell up gently on a flicker
            : droneVolume / Mathf.Max(0.1f, droneFadeTime); // slow fade otherwise
        drone.volume = Mathf.MoveTowards(drone.volume, target, Time.deltaTime * speed);
        swell = Mathf.MoveTowards(swell, 1f, Time.deltaTime * 0.4f);
    }

    private void OnSurge()
    {
        swell = surgeSwell;
        if (footsteps) StartCoroutine(Footsteps());
    }

    private IEnumerator Footsteps()
    {
        // somewhere around you, out of sight
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float dist = Random.Range(footstepDistance.x, footstepDistance.y);
        Vector3 start = listener.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * dist;
        Vector3 walk = Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * (listener.position - start).normalized;

        int count = Random.Range((int)footstepCount.x, (int)footstepCount.y + 1);
        for (int i = 0; i < count; i++)
        {
            steps.transform.position = start + walk * (i * 0.9f);
            steps.pitch = Random.Range(0.9f, 1.05f);
            steps.PlayOneShot(stepClip, footstepVolume * Random.Range(0.8f, 1f));
            yield return new WaitForSeconds(footstepInterval * Random.Range(0.9f, 1.15f));
        }
    }

    // ---------- sounds generated in code ----------

    // 20 s seamless loop: detuned low tones that slowly beat against each other
    private static AudioClip MakeDrone()
    {
        const int rate = 22050;
        const float length = 20f;
        int n = (int)(rate * length);
        var data = new float[n];
        // every frequency fits a whole number of cycles in 20 s, so the loop is seamless
        float[] freqs = { 55f, 55.4f, 82.4f, 110.3f, 41.2f };
        float[] amps = { 0.35f, 0.3f, 0.18f, 0.08f, 0.25f };
        float low = 0f;
        var rng = new System.Random(7);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            float lfo = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 0.1f * t);
            float v = 0f;
            for (int k = 0; k < freqs.Length; k++) v += Mathf.Sin(2f * Mathf.PI * freqs[k] * t) * amps[k];
            // dark rumble: heavily filtered noise
            low += ((float)rng.NextDouble() * 2f - 1f - low) * 0.01f;
            v = v * lfo + low * 0.6f;
            data[i] = Mathf.Clamp(v * 0.6f, -1f, 1f);
        }
        // tiny crossfade at the seam for the noise part
        int fade = rate / 10;
        for (int i = 0; i < fade; i++)
        {
            float w = i / (float)fade;
            data[i] = Mathf.Lerp(data[n - fade + i], data[i], w);
        }
        var clip = AudioClip.Create("Outage Drone", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // one heavy footstep: low thud + soft scuff
    private static AudioClip MakeStep()
    {
        const int rate = 22050;
        int n = rate / 3;
        var data = new float[n];
        var rng = new System.Random(3);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)rate;
            float thud = Mathf.Sin(2f * Mathf.PI * (75f - 90f * t) * t) * Mathf.Exp(-t * 22f);
            float scuff = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 60f) * 0.03f;
            data[i] = (thud * 0.8f + scuff) * Mathf.Clamp01(t * 60f); // slow attack = no click
        }
        var clip = AudioClip.Create("Footstep", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
