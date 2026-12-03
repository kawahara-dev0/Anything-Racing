using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(P1BasicDrive), typeof(P1DrivingControls))]
public sealed class AssemblyPrototype : MonoBehaviour
{
    private struct TireMount
    {
        public PartDefinition Part;
        public Vector2 Position;
        public float Angle;
    }

    [SerializeField] private PartCatalog catalog;
    [SerializeField] private PartDefinition startingBody;
    [SerializeField] private PartDefinition startingTire;
    [SerializeField] private PartInstance body;
    [SerializeField] private PartInstance[] tires;
    [SerializeField] private Collider2D track;
    [SerializeField] private Camera followCamera;
    [SerializeField] private AssemblyPanel panel;
    [SerializeField] private bool resetTireMotorsOnRetry;

    private P1BasicDrive drive;
    private P1DrivingControls drivingControls;
    private Rigidbody2D chassis;
    private Collider2D bodyOutline;
    private Rigidbody2D[] tireBodies;
    private Collider2D[] tireOutlines;
    private SpriteRenderer[] tireRenderers;
    private HingeJoint2D[] joints;
    private TireMount[] mounts;
    private Vector2[] sampleAxles;
    private PartDefinition bodyPart;
    private Vector3 editCameraPosition;
    private Vector2 dragOrigin;
    private Vector2 grabOffset;
    private int draggedSlot = -1;
    private float startX;
    private float startingGroundY;
    private int bodySortingOrder;

    public int SelectedSlot { get; private set; }
    public bool IsDriving { get; private set; }
    public bool CanDrive { get; private set; }
    public string Feedback { get; private set; }
    public PartDefinition BodyPart => bodyPart;
    public float BodyAngle { get; private set; }
    public int SlotCount => mounts.Length;

    public PartDefinition TireAt(int slot) => mounts[slot].Part;
    public float TireAngleAt(int slot) => mounts[slot].Angle;

    private void OnEnable()
    {
        drive = GetComponent<P1BasicDrive>();
        drive.MachineReset += IgnoreTireCollisions;
    }

    private void OnDisable()
    {
        drive.MachineReset -= IgnoreTireCollisions;
    }

    private void Start()
    {
        catalog.Validate();
        if (startingBody == null || startingTire == null
            || catalog.IndexOf(startingBody.ObjectId) < 0 || catalog.IndexOf(startingTire.ObjectId) < 0)
        {
            throw new InvalidOperationException("The sample machine parts must be available in the assembly catalog.");
        }

        drivingControls = GetComponent<P1DrivingControls>();
        drive.HandleRetryInput = false;
        chassis = body.GetComponent<Rigidbody2D>();
        bodyOutline = body.GetComponentInChildren<Collider2D>();
        bodySortingOrder = body.GetComponentInChildren<SpriteRenderer>().sortingOrder;
        startX = chassis.position.x;
        // Every prototype course shares the height of the flat starting area.
        startingGroundY = track.bounds.max.y;
        editCameraPosition = followCamera.transform.position;
        mounts = new TireMount[tires.Length];
        joints = new HingeJoint2D[tires.Length];
        tireBodies = new Rigidbody2D[tires.Length];
        tireOutlines = new Collider2D[tires.Length];
        tireRenderers = new SpriteRenderer[tires.Length];
        for (int i = 0; i < tires.Length; i++)
        {
            joints[i] = tires[i].GetComponent<HingeJoint2D>();
            tireBodies[i] = joints[i].attachedRigidbody;
            tireOutlines[i] = tires[i].GetComponentInChildren<Collider2D>(true);
            tireRenderers[i] = tires[i].GetComponentInChildren<SpriteRenderer>(true);
        }
        sampleAxles = new[] { joints[0].connectedAnchor, joints[1].connectedAnchor };

        panel.Initialize(this, catalog);
        RestoreSample();
    }

    private void Update()
    {
        if (IsDriving)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard?.escapeKey.wasPressedThisFrame == true)
            {
                ReturnToAssembly();
            }
            else if (keyboard?.rKey.wasPressedThisFrame == true)
            {
                Retry();
            }
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            if (draggedSlot >= 0)
            {
                mounts[draggedSlot].Position = dragOrigin;
                draggedSlot = -1;
                PositionMachine();
                RefreshFeedback();
            }
            return;
        }

        Vector2 screen = mouse.position.ReadValue();
        bool onPanel = panel.ContainsPointer(screen);
        Vector3 world = followCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -followCamera.transform.position.z));

        if (draggedSlot < 0 && mouse.leftButton.wasPressedThisFrame && !onPanel)
        {
            draggedSlot = PickTire(world);
            if (draggedSlot >= 0)
            {
                SelectedSlot = draggedSlot;
                dragOrigin = mounts[draggedSlot].Position;
                grabOffset = dragOrigin - chassis.GetPoint(world);
                RefreshFeedback();
            }
        }

        if (draggedSlot < 0)
        {
            return;
        }

        if (!onPanel)
        {
            mounts[draggedSlot].Position = chassis.GetPoint(world) + grabOffset;
            tireBodies[draggedSlot].position = chassis.GetRelativePoint(mounts[draggedSlot].Position);
            Physics2D.SyncTransforms();
        }

        if (mouse.leftButton.isPressed)
        {
            RefreshFeedback();
        }
        else
        {
            bool accepted = !onPanel && HasMount(mounts[draggedSlot].Position);
            if (!accepted)
            {
                mounts[draggedSlot].Position = dragOrigin;
            }

            draggedSlot = -1;
            PositionMachine();
            RefreshFeedback(accepted ? null : "Drop the axle on the solid part of the body.");
        }
    }

    public void SelectBody(PartDefinition part)
    {
        bodyPart = part;
        body.Apply(part, PartRole.Body);
        PositionMachine();
        RefreshFeedback();
    }

    public void SelectTire(PartDefinition part)
    {
        SetTire(SelectedSlot, part, mounts[SelectedSlot].Position);
        PositionMachine();
        RefreshFeedback();
    }

    public void SelectSlot(int slot)
    {
        SelectedSlot = slot;
        RefreshFeedback();
    }

    public void SetBodyAngle(float degrees)
    {
        if (IsDriving || draggedSlot >= 0 || !float.IsFinite(degrees))
        {
            return;
        }

        BodyAngle = Mathf.Clamp(degrees, -180f, 180f);
        PositionMachine();
        RefreshFeedback();
    }

    public void SetSelectedTireAngle(float degrees)
    {
        if (IsDriving || draggedSlot >= 0 || TireAt(SelectedSlot) == null || !float.IsFinite(degrees))
        {
            return;
        }

        mounts[SelectedSlot].Angle = Mathf.Clamp(degrees, -180f, 180f);
        PositionMachine();
        RefreshFeedback();
    }

    public void AddTire()
    {
        int slot = Array.FindIndex(mounts, mount => mount.Part == null);
        if (slot < 0)
        {
            return;
        }

        PartDefinition part = TireAt(SelectedSlot) ?? startingTire;
        SetTire(slot, part, FindMount());
        SelectedSlot = slot;
        PositionMachine();
        RefreshFeedback();
    }

    public void RemoveTire()
    {
        mounts[SelectedSlot] = default;
        tires[SelectedSlot].gameObject.SetActive(false);
        int remaining = Array.FindIndex(mounts, mount => mount.Part != null);
        if (remaining >= 0)
        {
            SelectedSlot = remaining;
        }

        PositionMachine();
        RefreshFeedback();
    }

    public void RestoreSample()
    {
        for (int i = 0; i < mounts.Length; i++)
        {
            mounts[i] = default;
            tires[i].gameObject.SetActive(false);
        }

        bodyPart = startingBody;
        BodyAngle = 0f;
        body.Apply(bodyPart, PartRole.Body);
        Physics2D.SyncTransforms();
        for (int i = 0; i < sampleAxles.Length; i++)
        {
            Vector2 mount = sampleAxles[i];
            SetTire(i, startingTire, HasMount(mount) ? mount : FindMount());
        }

        SelectedSlot = 0;
        ReturnToAssembly();
    }

    public void StartDrive()
    {
        RefreshFeedback();
        if (!CanDrive || draggedSlot >= 0)
        {
            return;
        }

        PositionMachine();
        IsDriving = true;
        for (int i = 0; i < mounts.Length; i++)
        {
            if (mounts[i].Part == null)
            {
                continue;
            }

            joints[i].connectedAnchor = mounts[i].Position;
            joints[i].useMotor = true;
            joints[i].enabled = true;
        }

        SetDrivingPhysics(true);
        drive.CaptureResetPoses();
        drive.ResetMachine();
        panel.Refresh();
    }

    public void Retry()
    {
        if (!IsDriving)
        {
            return;
        }

        if (resetTireMotorsOnRetry)
        {
            foreach (HingeJoint2D joint in joints)
            {
                if (joint.isActiveAndEnabled)
                {
                    joint.useMotor = true;
                }
            }
        }

        SetDrivingPhysics(true);
        drive.ResetMachine();
    }

    public void StopAtCurrentPose()
    {
        SetDrivingPhysics(false);
    }

    private void SetDrivingPhysics(bool running)
    {
        drive.enabled = running;
        drivingControls.enabled = running;
        var constraints = running ? RigidbodyConstraints2D.None : RigidbodyConstraints2D.FreezeAll;
        chassis.constraints = constraints;
        for (int i = 0; i < mounts.Length; i++)
        {
            if (mounts[i].Part != null)
            {
                tireBodies[i].constraints = constraints;
            }
        }
    }

    private void IgnoreTireCollisions()
    {
        if (!IsDriving)
        {
            return;
        }

        // ResetMachine reenables simulation before raising MachineReset.
        for (int i = 0; i < mounts.Length; i++)
        {
            if (mounts[i].Part == null)
            {
                continue;
            }

            for (int j = 0; j < i; j++)
            {
                if (mounts[j].Part != null)
                {
                    Physics2D.IgnoreCollision(tireOutlines[i], tireOutlines[j]);
                }
            }
        }
    }

    public void ReturnToAssembly()
    {
        IsDriving = false;
        drivingControls.enabled = false;
        drive.enabled = false;
        followCamera.transform.position = editCameraPosition;
        PositionMachine();
        RefreshFeedback();
    }

    public Vector2 AxleScreenPosition(int slot)
    {
        return followCamera.WorldToScreenPoint(tireBodies[slot].position);
    }

    private void SetTire(int slot, PartDefinition part, Vector2 mount)
    {
        tires[slot].gameObject.SetActive(true);
        tires[slot].Apply(part, PartRole.Tire);
        mounts[slot].Part = part;
        mounts[slot].Position = mount;
    }

    private void PositionMachine()
    {
        chassis.position = new Vector2(startX, startingGroundY);
        chassis.rotation = BodyAngle;
        chassis.linearVelocity = Vector2.zero;
        chassis.angularVelocity = 0f;
        chassis.constraints = RigidbodyConstraints2D.FreezeAll;
        Physics2D.SyncTransforms();
        for (int i = 0; i < mounts.Length; i++)
        {
            if (mounts[i].Part == null)
            {
                continue;
            }

            joints[i].enabled = false;
            Rigidbody2D tire = tireBodies[i];
            tire.constraints = RigidbodyConstraints2D.FreezeAll;
            tire.position = chassis.GetRelativePoint(mounts[i].Position);
            tire.rotation = mounts[i].Angle;
            tire.linearVelocity = Vector2.zero;
            tire.angularVelocity = 0f;
        }

        Physics2D.SyncTransforms();
        // Set the entire rotated machine above the start grid using its actual collider extents.
        float bottom = bodyOutline.bounds.min.y;
        for (int i = 0; i < mounts.Length; i++)
        {
            if (mounts[i].Part != null)
            {
                bottom = Mathf.Min(bottom, tireOutlines[i].bounds.min.y);
            }
        }

        Vector2 lift = Vector2.up * (startingGroundY + 0.06f - bottom);
        chassis.position += lift;
        for (int i = 0; i < mounts.Length; i++)
        {
            if (mounts[i].Part != null)
            {
                tireBodies[i].position += lift;
            }
        }
        Physics2D.SyncTransforms();
    }

    private Vector2 FindMount()
    {
        Rect hull = body.LocalBounds;
        Vector2 best = hull.center;
        float bestSpacing = -1f;
        foreach (float height in new[] { 0.16f, 0.35f, 0.55f, 0.75f })
        {
            foreach (float width in new[] { 0.16f, 0.33f, 0.5f, 0.67f, 0.84f })
            {
                var candidate = hull.min + Vector2.Scale(hull.size, new Vector2(width, height));
                if (!HasMount(candidate))
                {
                    continue;
                }

                float spacing = float.PositiveInfinity;
                foreach (TireMount mount in mounts)
                {
                    if (mount.Part != null)
                    {
                        spacing = Mathf.Min(spacing, Vector2.SqrMagnitude(candidate - mount.Position));
                    }
                }

                if (spacing > bestSpacing)
                {
                    best = candidate;
                    bestSpacing = spacing;
                }
            }
        }

        return best;
    }

    private bool HasMount(Vector2 position) => bodyOutline.OverlapPoint(chassis.GetRelativePoint(position));

    private int PickTire(Vector2 world)
    {
        if (TireAt(SelectedSlot) != null && tireOutlines[SelectedSlot].OverlapPoint(world))
        {
            return SelectedSlot;
        }

        int chosen = -1;
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < mounts.Length; i++)
        {
            float distance = Vector2.SqrMagnitude(tireBodies[i].position - world);
            if (mounts[i].Part != null && tireOutlines[i].OverlapPoint(world) && distance < nearest)
            {
                chosen = i;
                nearest = distance;
            }
        }

        return chosen;
    }

    private void RefreshFeedback(string placementFeedback = null)
    {
        int count = 0;
        bool invalidAxle = false;
        bool tireAboveBodyBottom = false;
        float bodyBottom = bodyOutline.bounds.min.y;
        for (int i = 0; i < mounts.Length; i++)
        {
            if (mounts[i].Part == null)
            {
                continue;
            }

            count++;
            int layerOffset = mounts[i].Part.BaseLongestSide <= bodyPart.BaseLongestSide ? 2 : -2;
            tireRenderers[i].sortingOrder = bodySortingOrder + layerOffset + (i == SelectedSlot ? 1 : 0);
            invalidAxle |= !HasMount(mounts[i].Position);
            tireAboveBodyBottom |= tireOutlines[i].bounds.min.y > bodyBottom;
        }

        CanDrive = count > 0 && !invalidAxle;
        if (placementFeedback != null)
        {
            Feedback = placementFeedback;
        }
        else if (count == 0)
        {
            Feedback = "Add at least one tire to start a test drive.";
        }
        else if (invalidAxle)
        {
            Feedback = "Move each axle onto the solid part of the body.";
        }
        else if (tireAboveBodyBottom)
        {
            Feedback = "Some tires may not reach the ground.";
        }
        else
        {
            Feedback = "Drag a tire to move its axle.";
        }

        panel.Refresh();
    }
}
