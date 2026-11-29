using UnityEngine;

/// <summary>A battery lying around the map. Look at it and press E to recharge the flashlight.</summary>
public class BatteryPickup : MonoBehaviour, IInteractable
{
    [Range(0f, 100f)] public float charge = 40f;

    public string GetPrompt(PlayerInteraction player) => "Press E to pick up battery";

    public void Interact(PlayerInteraction player)
    {
        Flashlight light = player.GetComponentInChildren<Flashlight>();
        if (light == null) light = FindAnyObjectByType<Flashlight>();
        if (light != null) light.AddBattery(charge);
        Destroy(gameObject);
    }

    void Update()
    {
        // slow spin + bob so it's easy to spot
        transform.Rotate(Vector3.up, 60f * Time.deltaTime, Space.World);
    }
}
