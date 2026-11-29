using UnityEngine;

/// <summary>A spare fuse hidden somewhere in the map. Needed for the breaker box.</summary>
public class FusePickup : MonoBehaviour, IInteractable
{
    public static bool PlayerHasFuse { get; private set; }

    void Awake() { PlayerHasFuse = false; }

    public string GetPrompt(PlayerInteraction player) => "Press E to pick up fuse";

    public void Interact(PlayerInteraction player)
    {
        PlayerHasFuse = true;
        player.ShowMessage("Picked up a fuse", 2f);
        player.SetObjective("Objective: Put the fuse in the breaker box");
        Destroy(gameObject);
    }

    public static void UseFuse() { PlayerHasFuse = false; }

    void Update()
    {
        transform.Rotate(Vector3.up, 60f * Time.deltaTime, Space.World);
    }
}
