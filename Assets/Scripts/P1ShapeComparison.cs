using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(P1BasicDrive))]
public sealed class P1ShapeComparison : MonoBehaviour
{
    [SerializeField] private GameObject[] bodyShapes;
    [SerializeField] private GameObject[] rearWheelShapes;
    [SerializeField] private GameObject[] frontWheelShapes;
    [SerializeField] private Text selectionLabel;

    private P1BasicDrive drive;
    private int bodyIndex;
    private int tireIndex;

    private void Awake()
    {
        drive = GetComponent<P1BasicDrive>();
        UpdateLabel();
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
        if (!changeBody && !changeTires)
        {
            return;
        }

        if (changeBody)
        {
            bodyIndex = AdvanceShape(bodyShapes, bodyIndex);
        }

        if (changeTires)
        {
            AdvanceShape(frontWheelShapes, tireIndex);
            tireIndex = AdvanceShape(rearWheelShapes, tireIndex);
        }

        drive.ResetMachine();
        UpdateLabel();
    }

    private static int AdvanceShape(GameObject[] shapes, int current)
    {
        int next = (current + 1) % shapes.Length;
        shapes[current].SetActive(false);
        shapes[next].SetActive(true);
        return next;
    }

    private void UpdateLabel()
    {
        selectionLabel.text = $"B   Body   {bodyShapes[bodyIndex].name}\n"
            + $"T   Tires   {rearWheelShapes[tireIndex].name}\n"
            + "R   Reset";
    }
}
