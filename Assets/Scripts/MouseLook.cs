
using UnityEngine;

public class MouseLook : MonoBehaviour
{
    public float sensitivity = 2f;
    public Transform playerBody;

    private float horizontalRotation;
    private float verticalRotation = 0f;
    private bool gameEnded = false;

    void Start()
    {
        if (playerBody != null)
        {
            Rigidbody bodyRigidbody = playerBody.GetComponent<Rigidbody>();
            if (bodyRigidbody != null)
                bodyRigidbody.constraints |= RigidbodyConstraints.FreezeRotation;
        }

        horizontalRotation = transform.eulerAngles.y;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (gameEnded)
            return;

        horizontalRotation += Input.GetAxisRaw("Mouse X") * sensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * sensitivity;

        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -80f, 80f);

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void LateUpdate()
    {
        if (!gameEnded)
            transform.rotation = Quaternion.Euler(verticalRotation, horizontalRotation, 0f);
    }

    public void EndGame()
    {
        gameEnded = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
