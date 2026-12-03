using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(P1BasicDrive))]
[DefaultExecutionOrder(10)]
public sealed class P1DrivingControls : MonoBehaviour
{
    private static readonly Key[] WheelKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };

    [SerializeField] private Rigidbody2D body;
    [SerializeField] private HingeJoint2D[] wheels;
    [SerializeField, Min(0f)] private float bodyTorque = 24f;
    [SerializeField] private Camera followCamera;
    [SerializeField] private Text controlsLabel;
    [SerializeField] private Text[] wheelNumbers;

    private P1BasicDrive drive;
    private int rotationDirection;

    private void OnEnable()
    {
        drive = GetComponent<P1BasicDrive>();
        drive.MachineReset += UpdateLabel;
        UpdateLabel();
    }

    private void OnDisable()
    {
        drive.MachineReset -= UpdateLabel;
        rotationDirection = 0;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        rotationDirection = 0;
        if (keyboard == null)
        {
            return;
        }

        rotationDirection = (keyboard.leftArrowKey.isPressed ? 1 : 0) - (keyboard.rightArrowKey.isPressed ? 1 : 0);
        for (int i = 0; i < wheels.Length; i++)
        {
            HingeJoint2D wheel = wheels[i];
            if (wheel.isActiveAndEnabled && keyboard[WheelKeys[i]].wasPressedThisFrame)
            {
                // Leave the hinge and its motor settings in place while the tire freewheels.
                wheel.useMotor = !wheel.useMotor;
                UpdateLabel();
            }
        }
    }

    private void FixedUpdate()
    {
        if (rotationDirection != 0)
        {
            body.AddTorque(rotationDirection * bodyTorque, ForceMode2D.Force);
        }
    }

    private void LateUpdate()
    {
        for (int i = 0; i < wheels.Length; i++)
        {
            Text number = wheelNumbers[i];
            if (number.enabled)
            {
                Vector2 position = followCamera.WorldToViewportPoint(wheels[i].transform.position);
                number.rectTransform.anchorMin = number.rectTransform.anchorMax = position;
            }
        }
    }

    private void UpdateLabel()
    {
        string status = "1 - 4   Wheel motors";
        for (int i = 0; i < wheels.Length; i++)
        {
            HingeJoint2D wheel = wheels[i];
            Text number = wheelNumbers[i];
            bool active = wheel.isActiveAndEnabled;
            number.enabled = active;
            if (active)
            {
                status += $"    {i + 1} {(wheel.useMotor ? "ON" : "OFF")}";
                number.color = wheel.useMotor ? Color.white : new Color(1f, 0.72f, 0.30f);
            }
        }

        controlsLabel.text = status + "\n← / →   Rotate body";
    }
}
