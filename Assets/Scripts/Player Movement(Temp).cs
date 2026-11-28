
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float speed = 5f;
    public float sprintMultiplier = 1.7f;
    public float sneakMultiplier = 0.5f;

    private Rigidbody playerRigidbody;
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
        Vector3 movement = transform.forward * movementInput.y +
            transform.right * movementInput.x;
        Vector3 velocity = movement * currentSpeed;
        velocity.y = playerRigidbody.linearVelocity.y;
        playerRigidbody.linearVelocity = velocity;
    }
}
