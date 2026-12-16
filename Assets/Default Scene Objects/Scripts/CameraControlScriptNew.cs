using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

public class CameraControlScriptNew : MonoBehaviour 
{
	public float speed;
    public float sensitivity = 100f;
    public bool RelativeMouseMovement = true;
    public float Turbo = 2.5f;
    private Vector3 lastMousePos;
    private float _turbo = 1.0f;

    public void Start() {
        // Disable jobs and leak detection warnings in console
        Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobDebuggerEnabled = false;
        Unity.Collections.NativeLeakDetection.Mode = Unity.Collections.NativeLeakDetectionMode.Disabled;
    }

    public void Update()
    {
        //// Keep the camera from moving when in a UI text box or some other element
        //if (EventSystem.current.currentSelectedGameObject != null) return;

        // If Shift is held down, enable turbo
        if (Input.GetKeyDown(KeyCode.LeftShift))
        {
            _turbo = Turbo;
        }
        if (Input.GetKeyUp(KeyCode.LeftShift))
        {
            _turbo = 1.0f;
        }

        // Move left/right and forward/back
        transform.position += transform.forward * Input.GetAxis("Vertical") * speed * Time.deltaTime * _turbo;
        transform.position += transform.right * Input.GetAxis("Horizontal") * speed * Time.deltaTime * _turbo;

        if (RelativeMouseMovement)
        {
            // Move up and down
            if (Input.GetKey("e"))
            {
                transform.position += transform.up * speed * Time.deltaTime * _turbo;
            }
            else if (Input.GetKey("q"))
            {
                transform.position -= transform.up * speed * Time.deltaTime * _turbo;
            }

            if (Input.GetMouseButtonDown(1))
            {
                lastMousePos = Camera.main.ScreenToViewportPoint(Input.mousePosition);
            }

            // Mouse movement on right click - dragging
            if (Input.GetMouseButton(1))
            {
                Vector3 currentMousePos = Camera.main.ScreenToViewportPoint(Input.mousePosition);
                float GetAxisX = currentMousePos.x - lastMousePos.x;
                float GetAxisY = currentMousePos.y - lastMousePos.y;
                float moveY = GetAxisY * sensitivity;
                float moveX = GetAxisX * sensitivity;
                if (moveY != 0 || moveX != 0)
                {
                    // Rotate only on the X and Y axis, keep Z axis at 0
                    // This allows the camera to rotate down through 90 deg and continue to upside down with no issues.
                    // Create a quaternion for X and Y rotation
                    Quaternion xRotation = Quaternion.Euler(-moveY, 0, 0);
                    Quaternion yRotation = Quaternion.Euler(0, moveX, 0);

                    // Apply the rotations to the camera
                    transform.Rotate(xRotation.eulerAngles, Space.Self);
                    transform.Rotate(yRotation.eulerAngles, Space.World); // Use Space.World for Y rotation
                }
            }
        }
        lastMousePos = Camera.main.ScreenToViewportPoint(Input.mousePosition);
        GetComponent<Rigidbody>().velocity = Vector3.zero;
    }
}
