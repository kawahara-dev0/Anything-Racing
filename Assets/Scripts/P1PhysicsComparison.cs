using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(P1BasicDrive))]
public sealed class P1PhysicsComparison : MonoBehaviour
{
    [Serializable]
    private struct Preset
    {
        public string label;
        [Min(0.05f)] public float tireRadius;
        [Min(0.05f)] public float bodyMass;
        [Range(0f, 1f)] public float friction;
        [Range(0f, 1f)] public float bounciness;
        public Vector2 centerOfMass;
        public float tireOffsetX;
        [Min(0f)] public float motorSpeed;
        [Min(0f)] public float maxMotorTorque;
    }

    [Serializable]
    private struct Wheel
    {
        public HingeJoint2D joint;
        public CircleCollider2D collider;
        public Transform visuals;
    }

    [SerializeField] private Rigidbody2D body;
    [SerializeField] private BoxCollider2D ground;
    [SerializeField] private Wheel[] wheels;
    [SerializeField] private Preset[] presets;
    [SerializeField] private Text selectionLabel;
    [SerializeField, Min(0f)] private float additionalDropHeight = 0.30f;

    private P1BasicDrive drive;
    private PhysicsMaterial2D baseMaterial;
    private PhysicsMaterial2D contactMaterial;
    private float originalRadius;
    private int presetIndex;

    private void Start()
    {
        drive = GetComponent<P1BasicDrive>();
        originalRadius = wheels[0].collider.radius;
        baseMaterial = ground.sharedMaterial;
        SelectPreset(0);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        int step = (keyboard.nKey.wasPressedThisFrame ? 1 : 0) - (keyboard.pKey.wasPressedThisFrame ? 1 : 0);
        if (step == 0)
        {
            return;
        }

        SelectPreset((presetIndex + step + presets.Length) % presets.Length);
    }

    private void OnDestroy()
    {
        Destroy(contactMaterial);
    }

    public void SelectPreset(int index)
    {
        if (index < 0 || index >= presets.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        presetIndex = index;
        Preset preset = presets[presetIndex];
        body.mass = preset.bodyMass;
        body.centerOfMass = preset.centerOfMass;

        var nextMaterial = Instantiate(baseMaterial);
        nextMaterial.friction = preset.friction;
        nextMaterial.bounciness = preset.bounciness;
        ground.sharedMaterial = nextMaterial;

        foreach (var wheel in wheels)
        {
            wheel.collider.sharedMaterial = nextMaterial;
            wheel.collider.radius = preset.tireRadius;
            wheel.collider.offset = new Vector2(preset.tireOffsetX, 0f);
            wheel.visuals.localPosition = wheel.collider.offset;
            wheel.visuals.localScale = Vector3.one * (preset.tireRadius / originalRadius);
            wheel.joint.motor = new JointMotor2D
            {
                motorSpeed = preset.motorSpeed,
                maxMotorTorque = preset.maxMotorTorque
            };
        }

        Destroy(contactMaterial);
        contactMaterial = nextMaterial;

        // Preserve the gap below the tires when the radius changes.
        drive.ResetMachineAtHeightOffset(additionalDropHeight + preset.tireRadius - originalRadius);
        selectionLabel.text = $"{presetIndex + 1:00}/{presets.Length:00}   {preset.label}\nN / P   Next / Previous     R   Reset";
    }
}
