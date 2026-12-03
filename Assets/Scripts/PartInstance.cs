using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public sealed class PartInstance : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private PolygonCollider2D outline;

    public Rect LocalBounds { get; private set; }
    public float SweepRadius { get; private set; }

    public void Apply(PartDefinition part, PartRole role)
    {
        if (part == null)
        {
            throw new ArgumentNullException(nameof(part));
        }

        Sprite sprite = part.Sprite;
        PartDefinition.RoleSettings settings = part.GetSettings(role);
        if (sprite == null || !float.IsFinite(part.BaseLongestSide) || part.BaseLongestSide <= 0f
            || !float.IsFinite(settings.Mass) || settings.Mass <= 0f || !float.IsFinite(settings.SpriteAngle)
            || !float.IsFinite(settings.NormalizedPivot.x) || !float.IsFinite(settings.NormalizedPivot.y))
        {
            throw new InvalidOperationException($"Part '{part.ObjectId}' has missing or invalid {role} data.");
        }

        Rigidbody2D rigidbody = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null || outline == null || outline.transform != spriteRenderer.transform
            || outline.transform.parent != transform
            || outline.attachedRigidbody != rigidbody || rigidbody.bodyType != RigidbodyType2D.Dynamic)
        {
            throw new InvalidOperationException($"Part instance '{name}' needs a dynamic Rigidbody2D with the sprite and collider on the same direct child.");
        }

        var paths = new Vector2[sprite.GetPhysicsShapeCount()][];
        var points = new List<Vector2>();
        Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        float signedArea = 0f;
        for (int i = 0; i < paths.Length; i++)
        {
            sprite.GetPhysicsShape(i, points);
            paths[i] = points.ToArray();
            for (int j = 0; j < points.Count; j++)
            {
                Vector2 a = points[j];
                Vector2 b = points[(j + 1) % points.Count];
                minimum = Vector2.Min(minimum, a);
                maximum = Vector2.Max(maximum, a);
                signedArea += (a.x * b.y - a.y * b.x) * 0.5f;
            }
        }

        Vector2 boundsSize = maximum - minimum;
        float scale = part.BaseLongestSide / Mathf.Max(boundsSize.x, boundsSize.y);
        float area = Mathf.Abs(signedArea) * scale * scale;
        float density = settings.Mass / area;
        if (!float.IsFinite(density) || density <= 0f)
        {
            throw new InvalidOperationException($"Part '{part.ObjectId}' needs a nonempty sprite physics outline.");
        }

        Vector2 pivot = minimum + Vector2.Scale(boundsSize, settings.NormalizedPivot);
        Quaternion rotation = Quaternion.Euler(0f, 0f, settings.SpriteAngle);
        Transform shape = spriteRenderer.transform;
        shape.SetLocalPositionAndRotation(-(rotation * (pivot * scale)), rotation);
        shape.localScale = new Vector3(scale, scale, 1f);
        spriteRenderer.sprite = sprite;
        outline.pathCount = paths.Length;
        Vector2 localMinimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 localMaximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        float radiusSquared = 0f;
        for (int i = 0; i < paths.Length; i++)
        {
            outline.SetPath(i, paths[i]);
            foreach (Vector2 point in paths[i])
            {
                Vector2 localPoint = rotation * ((point - pivot) * scale);
                localMinimum = Vector2.Min(localMinimum, localPoint);
                localMaximum = Vector2.Max(localMaximum, localPoint);
                radiusSquared = Mathf.Max(radiusSquared, localPoint.sqrMagnitude);
            }
        }

        // Sprite paths share one winding convention, so the signed area subtracts any holes.
        rigidbody.useAutoMass = true;
        outline.sharedMaterial = settings.PhysicsMaterial;
        outline.density = density;
        LocalBounds = Rect.MinMaxRect(localMinimum.x, localMinimum.y, localMaximum.x, localMaximum.y);
        SweepRadius = Mathf.Sqrt(radiusSquared);
    }
}
