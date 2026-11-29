/// <summary>
/// Anything the player can look at and press E on (batteries, fuse, breaker box...).
/// PlayerInteraction checks for this before its own keycard/door logic.
/// </summary>
public interface IInteractable
{
    /// <summary>Text shown while looking at it, e.g. "Press E to pick up battery".</summary>
    string GetPrompt(PlayerInteraction player);

    /// <summary>Called when the player presses E while looking at it.</summary>
    void Interact(PlayerInteraction player);
}
