using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(P1BasicDrive))]
[DefaultExecutionOrder(-10)]
public sealed class P1DrivingScenario : MonoBehaviour
{
    [Serializable]
    private struct BodyPreset
    {
        public string label;
        [Min(0.01f)] public float mass;
        public Vector2 size;
        public Vector2 offset;
    }

    private enum StartPose
    {
        Rolling,
        Tipped,
        Drop
    }

    [SerializeField] private Rigidbody2D body;
    [SerializeField] private BoxCollider2D hull;
    [SerializeField] private Transform bodyVisuals;
    [SerializeField] private CircleCollider2D[] tires;
    [SerializeField] private BodyPreset[] bodyPresets;
    [SerializeField] private Text scenarioLabel;

    private P1BasicDrive drive;
    private Vector2 referenceSize;
    private int bodyIndex;
    private StartPose startPose;
    private bool applyStartPose;

    private void Awake()
    {
        drive = GetComponent<P1BasicDrive>();
        referenceSize = hull.size;
        drive.MachineReset += QueueStartPose;
        UpdateLabel();
    }

    private void OnDestroy()
    {
        drive.MachineReset -= QueueStartPose;
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.bKey.wasPressedThisFrame)
        {
            SelectBody((bodyIndex + 1) % bodyPresets.Length);
        }

        if (keyboard.hKey.wasPressedThisFrame)
        {
            SelectStartPose(((int)startPose + 1) % 3);
        }
    }

    public void SelectBody(int index)
    {
        if (index < 0 || index >= bodyPresets.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        BodyPreset preset = bodyPresets[index];
        bodyIndex = index;
        hull.size = preset.size;
        hull.offset = preset.offset;
        body.mass = preset.mass;
        bodyVisuals.localPosition = preset.offset;
        bodyVisuals.localScale = new Vector3(preset.size.x / referenceSize.x, preset.size.y / referenceSize.y, 1f);
        drive.ResetMachine();
        UpdateLabel();
    }

    public void SelectStartPose(int index)
    {
        if (index < 0 || index > (int)StartPose.Drop)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        startPose = (StartPose)index;
        drive.ResetMachine();
        UpdateLabel();
    }

    private void QueueStartPose()
    {
        // Layout selection resets twice. Apply the test pose after the upright wheel mounts have been saved.
        applyStartPose = startPose != StartPose.Rolling;
    }

    private void FixedUpdate()
    {
        if (!applyStartPose)
        {
            return;
        }

        applyStartPose = false;
        float angle = startPose == StartPose.Tipped ? 140f : -32f;
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
        float clearance = startPose == StartPose.Tipped ? 0.035f : 2.35f;
        Vector2 uprightOrigin = body.position;
        Vector2 rotatedCenter = rotation * hull.offset;
        Vector2 rotatedHalfWidth = rotation * (Vector2.right * hull.size.x * 0.5f);
        Vector2 rotatedHalfHeight = rotation * (Vector2.up * hull.size.y * 0.5f);
        float lowestPoint = rotatedCenter.y - Mathf.Abs(rotatedHalfWidth.y) - Mathf.Abs(rotatedHalfHeight.y);
        foreach (CircleCollider2D tire in tires)
        {
            if (tire.isActiveAndEnabled)
            {
                Vector2 rotatedTireOffset = rotation * (tire.attachedRigidbody.GetRelativePoint(tire.offset) - uprightOrigin);
                lowestPoint = Mathf.Min(lowestPoint, rotatedTireOffset.y - tire.radius);
            }
        }

        Vector2 startPosition = new Vector2(uprightOrigin.x, clearance - lowestPoint);
        body.position = startPosition;
        body.rotation = angle;
        foreach (CircleCollider2D tire in tires)
        {
            if (tire.isActiveAndEnabled)
            {
                Rigidbody2D wheel = tire.attachedRigidbody;
                Vector2 rotatedWheelOffset = rotation * (wheel.position - uprightOrigin);
                wheel.position = startPosition + rotatedWheelOffset;
                wheel.rotation += angle;
            }
        }
    }

    private void UpdateLabel()
    {
        scenarioLabel.text = $"B   Body   {bodyPresets[bodyIndex].label}     H   Start   {startPose}";
    }
}
