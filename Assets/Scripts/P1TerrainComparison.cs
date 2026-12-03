using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(P1BasicDrive))]
public sealed class P1TerrainComparison : MonoBehaviour
{
    [SerializeField] private GameObject[] terrains;
    [SerializeField] private Text terrainLabel;

    private P1BasicDrive drive;
    private int terrainIndex;

    private void Awake()
    {
        drive = GetComponent<P1BasicDrive>();
    }

    private void Start()
    {
        UpdateLabel();
    }

    private void Update()
    {
        if (Keyboard.current?.tKey.wasPressedThisFrame == true)
        {
            SelectTerrain((terrainIndex + 1) % terrains.Length);
        }
    }

    public void SelectTerrain(int index)
    {
        if (index < 0 || index >= terrains.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        terrains[terrainIndex].SetActive(false);
        terrainIndex = index;
        terrains[terrainIndex].SetActive(true);
        drive.ResetMachine();
        UpdateLabel();
    }

    private void UpdateLabel()
    {
        terrainLabel.text = $"T   Terrain   {terrains[terrainIndex].name}";
    }
}
