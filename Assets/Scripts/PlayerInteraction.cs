
using UnityEngine;
using TMPro;

public class PlayerInteraction : MonoBehaviour
{
    public float interactionDistance = 4f;
    [Tooltip("How forgiving aiming is (meters). Bigger = easier to grab small items like the keycard.")]
    public float aimAssistRadius = 0.35f;
    public bool hasKeycard = false;

    // UI elements
    public TMP_Text interactionPrompt;
    public TMP_Text objectiveText;
    public GameObject victoryPanel;

    // Temporary locked-door message
    private float messageEndTime = 0f;

    // Prevent interactions after winning
    private bool gameWon = false;
    private GameManager gameManager;

    void Start()
    {
        gameManager = FindAnyObjectByType<GameManager>();

        // Hide victory screen when the game starts
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
        }

        // Set starting objective
        if (objectiveText != null)
        {
            objectiveText.text = "Objective: Find the keycard";
        }
    }

    void Update()
    {
        // Stop interactions after winning
        if (gameWon)
            return;

        if (gameManager != null && gameManager.GameEnded)
        {
            if (interactionPrompt != null)
                interactionPrompt.text = "";
            return;
        }

        // Clear prompt unless a temporary message is active
        if (interactionPrompt != null && Time.time >= messageEndTime)
        {
            interactionPrompt.text = "";
        }

        // Raycast from the camera
        Ray ray = new Ray(transform.position, transform.forward);

        if (FindTarget(ray, out RaycastHit hit))
        {
            // Effects/puzzle objects (batteries, fuse, breaker box) handle themselves
            IInteractable custom = hit.collider.GetComponentInParent<IInteractable>();
            if (custom != null)
            {
                if (interactionPrompt != null && Time.time >= messageEndTime)
                    interactionPrompt.text = custom.GetPrompt(this);

                if (Input.GetKeyDown(KeyCode.E))
                    custom.Interact(this);

                return;
            }

            if (!hit.collider.CompareTag("Interactable"))
                return;

            GameObject target = hit.collider.gameObject;

            // KEYCARD INTERACTION
            if (target.name == "Keycard")
            {
                if (interactionPrompt != null &&
                    Time.time >= messageEndTime)
                {
                    interactionPrompt.text =
                        "Press E to pick up keycard";
                }

                if (Input.GetKeyDown(KeyCode.E))
                {
                    hasKeycard = true;

                    if (objectiveText != null)
                    {
                        objectiveText.text =
                            "Objective: Reach the exit door";
                    }

                    Debug.Log("Keycard collected!");
                    Destroy(target);
                }
            }

            // EXIT DOOR INTERACTION
            else if (target.name == "ExitDoor")
            {
                if (interactionPrompt != null &&
                    Time.time >= messageEndTime)
                {
                    interactionPrompt.text = hasKeycard
                        ? "Press E to unlock exit"
                        : "Press E to check door";
                }

                if (Input.GetKeyDown(KeyCode.E))
                {
                    // The exit is electronic: no power, no exit
                    PowerOutageController power = FindAnyObjectByType<PowerOutageController>();
                    if (power != null && power.exitRequiresPower && !power.ExitHasPower)
                    {
                        ShowMessage("NO POWER! Restore the breaker first.", 2.5f);
                        return;
                    }

                    if (hasKeycard)
                    {
                        // Mark the game as won
                        gameWon = true;

                        Debug.Log("Door unlocked! You escaped!");

                        // Update objective
                        if (objectiveText != null)
                        {
                            objectiveText.text = "Objective Complete!";
                        }

                        // Clear interaction prompt
                        if (interactionPrompt != null)
                        {
                            interactionPrompt.text = "";
                        }

                        // Show victory screen
                        if (victoryPanel != null)
                        {
                            victoryPanel.SetActive(true);
                        }

                        if (gameManager != null)
                        {
                            gameManager.EndGame();
                        }
                        else
                        {
                            GetComponent<MouseLook>()?.EndGame();
                            Cursor.lockState = CursorLockMode.None;
                            Cursor.visible = true;
                        }

                        // Remove exit door
                        Destroy(target);
                    }
                    else
                    {
                        Debug.Log(
                            "Door is locked! Find the keycard."
                        );

                        if (interactionPrompt != null)
                        {
                            interactionPrompt.text =
                                "DOOR LOCKED! Find the keycard.";

                            messageEndTime = Time.time + 2f;
                        }
                    }
                }
            }
        }
    }

    /// <summary>Shows a temporary message in the interaction prompt.</summary>
    public void ShowMessage(string message, float seconds = 2f)
    {
        if (interactionPrompt == null) return;
        interactionPrompt.text = message;
        messageEndTime = Time.time + seconds;
    }

    /// <summary>Changes the objective line at the top of the screen.</summary>
    public void SetObjective(string text)
    {
        if (objectiveText != null) objectiveText.text = text;
    }

    // Finds what the player is looking at. A direct hit wins; otherwise the
    // interactable closest to the centre of the screen within a small radius,
    // as long as it isn't behind a wall.
    private bool FindTarget(Ray ray, out RaycastHit best)
    {
        best = default;
        float blocker = interactionDistance;

        if (Physics.Raycast(ray, out RaycastHit direct, interactionDistance, ~0, QueryTriggerInteraction.Collide))
        {
            if (IsInteractable(direct.collider)) { best = direct; return true; }
            blocker = direct.distance;
        }

        bool found = false;
        float bestAngle = float.MaxValue;
        foreach (RaycastHit h in Physics.SphereCastAll(ray, aimAssistRadius, interactionDistance, ~0, QueryTriggerInteraction.Collide))
        {
            if (!IsInteractable(h.collider)) continue;
            if (h.distance > blocker + 0.75f) continue; // behind something
            float angle = Vector3.Angle(ray.direction, h.collider.bounds.center - ray.origin);
            if (angle < bestAngle) { bestAngle = angle; best = h; found = true; }
        }
        return found;
    }

    private static bool IsInteractable(Collider c) =>
        c.CompareTag("Interactable") || c.GetComponentInParent<IInteractable>() != null;
}
