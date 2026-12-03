using System;
using UnityEngine;

public enum PartRole
{
    Body,
    Tire
}

[CreateAssetMenu(menuName = "Anything Racing/Part Definition")]
public sealed class PartDefinition : ScriptableObject
{
    [Serializable]
    public struct RoleSettings
    {
        [SerializeField, Min(0.01f)] private float mass;
        [SerializeField] private PhysicsMaterial2D physicsMaterial;
        [SerializeField, Tooltip("Rotation pivot measured from the bottom left of the physics outline bounds in normalized coordinates.")]
        private Vector2 normalizedPivot;
        [SerializeField] private float spriteAngle;

        public float Mass => mass;
        public PhysicsMaterial2D PhysicsMaterial => physicsMaterial;
        public Vector2 NormalizedPivot => normalizedPivot;
        public float SpriteAngle => spriteAngle;

        public RoleSettings(float mass)
        {
            this.mass = mass;
            physicsMaterial = null;
            normalizedPivot = new Vector2(0.5f, 0.5f);
            spriteAngle = 0f;
        }
    }

    [SerializeField] private string objectId;
    [SerializeField] private string displayName;
    [SerializeField] private Sprite sprite;
    [SerializeField, Min(0.01f), Tooltip("Longest side of the unrotated physics outline in Unity units.")]
    private float baseLongestSide = 1f;
    [SerializeField] private RoleSettings body = new RoleSettings(2f);
    [SerializeField] private RoleSettings tire = new RoleSettings(0.55f);

    public string ObjectId => objectId;
    public string DisplayName => displayName;
    public Sprite Sprite => sprite;
    public float BaseLongestSide => baseLongestSide;

    public RoleSettings GetSettings(PartRole role)
    {
        return role switch
        {
            PartRole.Body => body,
            PartRole.Tire => tire,
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };
    }
}
