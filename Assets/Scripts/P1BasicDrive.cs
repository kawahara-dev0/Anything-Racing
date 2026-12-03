using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class P1BasicDrive : MonoBehaviour
{
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private Transform followCamera;

    private (Rigidbody2D Body, Vector2 Position, float Rotation)[] startingPoses;
    private Vector3 startingCameraPosition;
    private float startingBodyX;
    private float resetHeightOffset;

    public event Action MachineReset;

    private void Awake()
    {
        CaptureResetPoses();
        startingBodyX = body.position.x;
        startingCameraPosition = followCamera.position;
    }

    public void CaptureResetPoses()
    {
        Rigidbody2D[] bodies = GetComponentsInChildren<Rigidbody2D>();
        startingPoses = new (Rigidbody2D, Vector2, float)[bodies.Length];
        for (int i = 0; i < bodies.Length; i++)
        {
            Rigidbody2D part = bodies[i];
            startingPoses[i] = (part, part.position, part.rotation);
        }
    }

    private void Update()
    {
        if (Keyboard.current?.rKey.wasPressedThisFrame == true)
        {
            ResetMachine();
        }
    }

    private void LateUpdate()
    {
        Vector3 cameraPosition = startingCameraPosition;
        cameraPosition.x += body.transform.position.x - startingBodyX;
        followCamera.position = cameraPosition;
    }

    public void ResetMachineAtHeightOffset(float heightOffset)
    {
        resetHeightOffset = heightOffset;
        ResetMachine();
    }

    public void ResetMachine()
    {
        // Disabling simulation clears existing contacts and joint constraints together.
        foreach (var pose in startingPoses)
        {
            pose.Body.simulated = false;
        }

        Vector2 heightOffset = new Vector2(0f, resetHeightOffset);
        foreach (var pose in startingPoses)
        {
            pose.Body.simulated = true;
            pose.Body.position = pose.Position + heightOffset;
            pose.Body.rotation = pose.Rotation;
            pose.Body.linearVelocity = Vector2.zero;
            pose.Body.angularVelocity = 0f;
        }

        MachineReset?.Invoke();
    }
}
