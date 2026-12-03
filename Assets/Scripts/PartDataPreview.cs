using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(P1BasicDrive))]
public sealed class PartDataPreview : MonoBehaviour
{
    private const float MountSpacingFraction = 0.33f;
    private const float GroundClearance = 0.05f;

    [SerializeField] private PartCatalog catalog;
    [SerializeField] private string startingBodyId;
    [SerializeField] private string startingTireId;
    [SerializeField] private PartInstance body;
    [SerializeField] private PartInstance rearTire;
    [SerializeField] private PartInstance frontTire;
    [SerializeField] private Collider2D flatGround;
    [SerializeField] private Text selectionLabel;

    private P1BasicDrive drive;
    private int bodyIndex;
    private int tireIndex;
    private bool preferTwoTires = true;
    private float startX;

    private void Start()
    {
        drive = GetComponent<P1BasicDrive>();
        startX = body.GetComponent<Rigidbody2D>().position.x;
        catalog.Validate();
        bodyIndex = catalog.IndexOf(startingBodyId);
        tireIndex = catalog.IndexOf(startingTireId);
        if (bodyIndex < 0 || tireIndex < 0)
        {
            throw new InvalidOperationException($"The starting body and tire IDs must both exist in the {catalog.ThemeName} catalog.");
        }

        ApplySelection();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        bool changeBody = keyboard.bKey.wasPressedThisFrame;
        bool changeTires = keyboard.tKey.wasPressedThisFrame;
        bool changeLayout = keyboard.nKey.wasPressedThisFrame;
        if (!changeBody && !changeTires && !changeLayout)
        {
            return;
        }

        if (changeBody)
        {
            bodyIndex = (bodyIndex + 1) % catalog.Parts.Count;
        }

        if (changeTires)
        {
            tireIndex = (tireIndex + 1) % catalog.Parts.Count;
        }

        if (changeLayout)
        {
            preferTwoTires = !preferTwoTires;
        }

        ApplySelection();
    }

    private void ApplySelection()
    {
        PartDefinition bodyPart = catalog.Parts[bodyIndex];
        PartDefinition tirePart = catalog.Parts[tireIndex];
        frontTire.gameObject.SetActive(true);
        body.Apply(bodyPart, PartRole.Body);
        rearTire.Apply(tirePart, PartRole.Tire);
        frontTire.Apply(tirePart, PartRole.Tire);

        int bodyOrder = body.GetComponentInChildren<SpriteRenderer>().sortingOrder;
        int tireOrder = bodyOrder + (tirePart.BaseLongestSide <= bodyPart.BaseLongestSide ? 1 : -1);
        rearTire.GetComponentInChildren<SpriteRenderer>().sortingOrder = tireOrder;
        frontTire.GetComponentInChildren<SpriteRenderer>().sortingOrder = tireOrder;

        // This fixture keeps both test mounts on the body and avoids overlapping tire sweep paths.
        Rect hull = body.LocalBounds;
        Rect tire = rearTire.LocalBounds;
        float halfSpacing = hull.width * MountSpacingFraction;
        bool pairFits = halfSpacing >= rearTire.SweepRadius;
        bool usePair = preferTwoTires && pairFits;
        frontTire.gameObject.SetActive(usePair);

        float mountY = hull.yMin + Mathf.Min(hull.height * 0.16f, tire.height * 0.4f);
        float bottom = Mathf.Min(hull.yMin, mountY + tire.yMin);
        var origin = new Vector2(startX, flatGround.bounds.max.y - bottom + GroundClearance);
        Rigidbody2D chassis = body.GetComponent<Rigidbody2D>();
        chassis.position = origin;
        chassis.rotation = 0f;
        PlaceTire(rearTire, origin, new Vector2(hull.center.x - (usePair ? halfSpacing : 0f), mountY));
        if (usePair)
        {
            PlaceTire(frontTire, origin, new Vector2(hull.center.x + halfSpacing, mountY));
        }

        drive.CaptureResetPoses();
        drive.ResetMachine();
        string layout = usePair ? "2 tires" : "1 tire";
        if (!pairFits && preferTwoTires)
        {
            layout += " (two need more clearance)";
        }

        selectionLabel.text = $"B   Body   {bodyPart.DisplayName}   ({bodyPart.ObjectId})\n"
            + $"T   Tires   {tirePart.DisplayName}   ({tirePart.ObjectId})\n"
            + $"N   Layout   {layout}     R   Reset";
    }

    private static void PlaceTire(PartInstance tire, Vector2 origin, Vector2 mount)
    {
        var joint = tire.GetComponent<HingeJoint2D>();
        joint.connectedAnchor = mount;
        Rigidbody2D wheel = joint.attachedRigidbody;
        wheel.position = origin + mount - joint.anchor;
        wheel.rotation = 0f;
    }
}
