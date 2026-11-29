using System.Collections;
using UnityEngine;

/// <summary>
/// The breaker box. With a fuse, the player can get power back to the EXIT DOOR only:
/// the room stays dark, the exit lights up green, and the loud breaker + alarm
/// makes every TA rush over to investigate.
/// </summary>
public class BreakerBox : MonoBehaviour, IInteractable
{
    public PowerOutageController power;
    [Tooltip("Optional: a lamp on the box that turns green when fixed.")]
    public Renderer statusLamp;

    [Header("Noise")]
    [Tooltip("Every TA comes to the breaker when it's flipped.")]
    public bool alertTAs = true;
    [Tooltip("How long the TAs search around the breaker before going back to patrol.")]
    public float taSearchTime = 12f;
    public AudioClip switchSound; // optional, a soft clunk is generated if empty
    [Range(0f, 1f)] public float clunkVolume = 0.35f;

    [Header("Exit")]
    public Color exitLightColor = new Color(0.1f, 1f, 0.3f);
    public float exitLightIntensity = 8f;
    public float exitLightRange = 12f;

    private bool fixedPower;
    private AudioSource audioSource;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    void Start()
    {
        if (power == null) power = FindAnyObjectByType<PowerOutageController>();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.3f; // mostly 2D so you always hear it, a bit directional
        SetLamp(new Color(1f, 0.1f, 0.05f) * 3f);
    }

    public string GetPrompt(PlayerInteraction player)
    {
        if (fixedPower) return "Breaker box: exit door has power";
        if (power != null && !power.IsOutage) return "Breaker box";
        return FusePickup.PlayerHasFuse
            ? "Press E to install fuse and restore power"
            : "Breaker box: a fuse is missing";
    }

    public void Interact(PlayerInteraction player)
    {
        if (fixedPower || power == null || !power.IsOutage) return;

        if (!FusePickup.PlayerHasFuse)
        {
            player.ShowMessage("A fuse is missing. Find one.", 2f);
            player.SetObjective("Objective: Find a fuse for the breaker box");
            return;
        }

        FusePickup.UseFuse();
        fixedPower = true;
        StartCoroutine(RestoreSequence(player));
    }

    private IEnumerator RestoreSequence(PlayerInteraction player)
    {
        audioSource.PlayOneShot(switchSound != null ? switchSound : MakeBreakerSound(), clunkVolume);

        // the room stutters as the breaker kicks in, but stays dark
        foreach (EmergencyLight e in FindObjectsByType<EmergencyLight>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            e.Glitch(Random.Range(0.6f, 1.2f));

        // the noise brings the TAs running
        if (alertTAs)
            foreach (TAController ta in FindObjectsByType<TAController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                ta.HearNoise(transform.position, taSearchTime);

        yield return new WaitForSeconds(0.8f);

        power.RestoreExitPower();
        SetLamp(new Color(0.1f, 1f, 0.2f) * 3f);
        LightUpExit();

        player.ShowMessage("Exit door has power... but the TA heard that. RUN!", 3.5f);
        player.SetObjective(player.hasKeycard
            ? "Objective: Get to the exit - the TA is coming!"
            : "Objective: Find the keycard - the TA is coming!");
    }

    private void LightUpExit()
    {
        GameObject door = GameObject.Find("ExitDoor");
        if (door == null) return;

        var go = new GameObject("Exit Powered Light");
        go.transform.SetParent(door.transform, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.position = door.transform.position + Vector3.up * 1.5f;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = exitLightColor;
        l.intensity = exitLightIntensity;
        l.range = exitLightRange;
        l.shadows = LightShadows.None;
    }

    private void SetLamp(Color c)
    {
        if (statusLamp == null) return;
        var block = new MaterialPropertyBlock();
        statusLamp.GetPropertyBlock(block);
        block.SetColor(BaseColorId, c);
        statusLamp.SetPropertyBlock(block);
    }

    // a short, soft breaker "clunk", generated in code
    private static AudioClip MakeBreakerSound()
    {
        const int rate = 44100;
        int samples = rate / 4;
        var data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Exp(-t * 35f);
            data[i] = (Mathf.Sin(2f * Mathf.PI * 65f * t) * 0.6f + (Random.value * 2f - 1f) * 0.15f) * env;
        }
        var clip = AudioClip.Create("Breaker Clunk", samples, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
