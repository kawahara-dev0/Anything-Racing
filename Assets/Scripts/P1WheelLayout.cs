using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(P1BasicDrive))]
public sealed class P1WheelLayout : MonoBehaviour
{
    [Serializable]
    private struct Layout
    {
        public string label;
        public Vector2[] mounts;
        public bool ignoreWheelContact;
    }

    [SerializeField] private Rigidbody2D body;
    [SerializeField] private HingeJoint2D[] wheels;
    [SerializeField] private Layout[] layouts;
    [SerializeField] private Text selectionLabel;

    private P1BasicDrive drive;
    private CircleCollider2D[] tireColliders;
    private int layoutIndex;

    private void Start()
    {
        drive = GetComponent<P1BasicDrive>();
        tireColliders = new CircleCollider2D[wheels.Length];
        for (int i = 0; i < wheels.Length; i++)
        {
            tireColliders[i] = wheels[i].GetComponent<CircleCollider2D>();
        }

        drive.MachineReset += ApplyWheelContact;
        SelectLayout(0);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        int step = (keyboard.nKey.wasPressedThisFrame ? 1 : 0) - (keyboard.pKey.wasPressedThisFrame ? 1 : 0);
        if (step != 0)
        {
            SelectLayout((layoutIndex + step + layouts.Length) % layouts.Length);
        }
    }

    private void OnDestroy()
    {
        if (drive != null)
        {
            drive.MachineReset -= ApplyWheelContact;
        }
    }

    public void SelectLayout(int index)
    {
        if (index < 0 || index >= layouts.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        Layout layout = layouts[index];
        if (layout.mounts == null || layout.mounts.Length == 0 || layout.mounts.Length > wheels.Length)
        {
            throw new InvalidOperationException("A layout must use one to four wheel mounts.");
        }

        // Restore the chassis before using its local space to place the selected wheels.
        drive.ResetMachine();
        for (int i = 0; i < wheels.Length; i++)
        {
            HingeJoint2D joint = wheels[i];
            bool active = i < layout.mounts.Length;
            joint.gameObject.SetActive(active);
            if (!active)
            {
                continue;
            }

            joint.connectedAnchor = layout.mounts[i];
            Rigidbody2D wheel = joint.attachedRigidbody;
            wheel.rotation = body.rotation;
            wheel.position = body.GetRelativePoint(joint.connectedAnchor - joint.anchor);
        }

        layoutIndex = index;
        drive.CaptureResetPoses();
        drive.ResetMachine();
        selectionLabel.text = $"{index + 1:00}/{layouts.Length:00}   {layout.label}\nN / P   Next / Previous     R   Reset";
    }

    private void ApplyWheelContact()
    {
        Layout layout = layouts[layoutIndex];
        for (int i = 0; i < layout.mounts.Length; i++)
        {
            for (int j = i + 1; j < layout.mounts.Length; j++)
            {
                if (tireColliders[i].isActiveAndEnabled && tireColliders[j].isActiveAndEnabled)
                {
                    Physics2D.IgnoreCollision(tireColliders[i], tireColliders[j], layout.ignoreWheelContact);
                }
            }
        }
    }
}
