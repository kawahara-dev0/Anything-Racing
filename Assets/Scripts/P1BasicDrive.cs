using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class P1BasicDrive : MonoBehaviour
{
    [SerializeField] private Rigidbody2D body;
    [SerializeField] private Transform followCamera;
    [SerializeField] private Vector2 drivingCameraOffset;
    [SerializeField] private bool followHeight;

    private (Rigidbody2D Body, Vector2 Position, float Rotation)[] startingPoses;
    private Vector3 startingCameraPosition;
    private float startingBodyX;
    private float startingBodyY;
    private float resetHeightOffset;

    public bool HandleRetryInput { get; set; } = true;

    public event Action MachineReset;

    private void Awake()
    {
        CaptureResetPoses();
        startingBodyX = body.position.x;
        startingCameraPosition = followCamera.position;
    }

    public void CaptureResetPoses()
    {
        startingBodyY = body.position.y;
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
        if (HandleRetryInput && Keyboard.current?.rKey.wasPressedThisFrame == true)
        {
            ResetMachine();
        }
    }

    private void LateUpdate()
    {
        Vector3 cameraPosition = startingCameraPosition + (Vector3)drivingCameraOffset;
        cameraPosition.x += body.transform.position.x - startingBodyX;
        if (followHeight)
        {
            cameraPosition.y += Mathf.Max(0f, body.position.y - startingBodyY);
        }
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
