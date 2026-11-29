
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float speed = 5f;
    public float sprintMultiplier = 1.7f;
    public float sneakMultiplier = 0.5f;

    private Rigidbody playerRigidbody;
    private Transform movementReference;
    private Vector2 movementInput;
    private float currentSpeed;

    protected void Start()
    {
        playerRigidbody = GetComponent<Rigidbody>();
        if (playerRigidbody == null)
        {
            playerRigidbody = gameObject.AddComponent<Rigidbody>();
        }

        playerRigidbody.constraints |= RigidbodyConstraints.FreezeRotation;
        playerRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        playerRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        Camera playerCamera = GetComponentInChildren<Camera>();
        movementReference = playerCamera != null ? playerCamera.transform : transform;
    }

    protected void Update()
    {
        movementInput = new Vector2(
            (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f),
            (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f));
        movementInput = Vector2.ClampMagnitude(movementInput, 1f);

        currentSpeed = speed;
        if (Input.GetKey(KeyCode.LeftControl))
        {
            currentSpeed *= sneakMultiplier;
        }
        else if (Input.GetKey(KeyCode.LeftShift))
        {
            currentSpeed *= sprintMultiplier;
        }
    }

    protected void FixedUpdate()
    {
        Quaternion movementRotation = Quaternion.Euler(
            0f, movementReference.eulerAngles.y, 0f);
        Vector3 movement = movementRotation *
            new Vector3(movementInput.x, 0f, movementInput.y);
        Vector3 velocity = movement * currentSpeed;
        velocity.y = playerRigidbody.linearVelocity.y;
        playerRigidbody.linearVelocity = velocity;
    }
}
