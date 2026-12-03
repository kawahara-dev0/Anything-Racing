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
    [SerializeField, Min(0f), Tooltip("Angular speed targeted by input in degrees per second. Zero leaves input torque uncapped.")]
    private float maxInputAngularSpeed;
    [SerializeField] private Camera followCamera;
    [SerializeField] private Text controlsLabel;
    [SerializeField] private Text motorStatusLabel;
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
        if (motorStatusLabel != null)
        {
            controlsLabel.enabled = false;
            motorStatusLabel.enabled = false;
        }
        foreach (Text number in wheelNumbers)
        {
            number.enabled = false;
        }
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
        if (rotationDirection == 0)
        {
            return;
        }

        float torque = bodyTorque;
        if (maxInputAngularSpeed > 0f)
        {
            float speedGap = Mathf.Max(0f, maxInputAngularSpeed - rotationDirection * body.angularVelocity);
            torque = Mathf.Min(torque, speedGap * Mathf.Deg2Rad * body.inertia / Time.fixedDeltaTime);
        }

        if (torque > 0f)
        {
            body.AddTorque(rotationDirection * torque, ForceMode2D.Force);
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
        string status = "";
        for (int i = 0; i < wheels.Length; i++)
        {
            HingeJoint2D wheel = wheels[i];
            Text number = wheelNumbers[i];
            bool active = wheel.isActiveAndEnabled;
            number.enabled = active;
            if (active)
            {
                if (status.Length > 0)
                {
                    status += "   ";
                }
                status += $"{i + 1} {(wheel.useMotor ? "ON" : "OFF")}";
                number.color = wheel.useMotor ? Color.white : new Color(1f, 0.72f, 0.30f);
            }
        }

        if (motorStatusLabel != null)
        {
            controlsLabel.enabled = true;
            motorStatusLabel.enabled = true;
            controlsLabel.text = $"1–{wheels.Length}   Toggle tire motors\n← / →   Rotate body";
            motorStatusLabel.text = status;
        }
        else
        {
            controlsLabel.text = $"1 - {wheels.Length}   Wheel motors    {status}\n← / →   Rotate body";
        }
    }
}
