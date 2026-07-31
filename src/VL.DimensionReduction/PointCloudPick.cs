namespace VL.DimensionReduction;

/// <summary>
/// Pick nearest point along a camera ray from normalized mouse (0–1).
/// Wire the same ViewProjection matrix used by SceneWindow / Camera.
/// Hit Index is -1 when nothing is within Pick Radius. Row order = entity index.
/// </summary>
[ProcessNode]
public sealed class PointCloudPick
{
    public void Update(
        out int hitIndex,
        out Vector3 hitPosition,
        out float hitDistance,
        out bool hit,
        Spread<Vector3> positions,
        Matrix viewProjection,
        Vector2 mouse,
        float pickRadius = 0.03f,
        bool enabled = true)
    {
        hitIndex = -1;
        hitPosition = Vector3.Zero;
        hitDistance = float.PositiveInfinity;
        hit = false;

        if (!enabled || positions.Count == 0)
            return;

        if (!TryBuildRay(viewProjection, mouse, out var origin, out var direction))
            return;

        var radius = Math.Max(1e-6f, pickRadius);
        var radiusSq = radius * radius;
        var bestDistSq = float.PositiveInfinity;
        var bestIndex = -1;
        var bestPos = Vector3.Zero;

        for (var i = 0; i < positions.Count; i++)
        {
            var p = positions[i];
            var toPoint = p - origin;
            var t = Vector3.Dot(toPoint, direction);
            if (t < 0f)
                continue;

            var closestOnRay = origin + direction * t;
            var delta = p - closestOnRay;
            var distSq = delta.LengthSquared();
            if (distSq > radiusSq || distSq >= bestDistSq)
                continue;

            // Prefer closer along the ray when distances are similar.
            bestDistSq = distSq;
            bestIndex = i;
            bestPos = p;
        }

        if (bestIndex < 0)
            return;

        hitIndex = bestIndex;
        hitPosition = bestPos;
        hitDistance = MathF.Sqrt(bestDistSq);
        hit = true;
    }

    static bool TryBuildRay(Matrix viewProjection, Vector2 mouse, out Vector3 origin, out Vector3 direction)
    {
        origin = Vector3.Zero;
        direction = Vector3.UnitZ;

        Matrix.Invert(ref viewProjection, out var invViewProj);
        // Determinant-zero matrices produce garbage; reject non-finite results below.

        // Mouse: 0–1, origin top-left (Gamma / screen). Projection space Y is up.
        var sx = mouse.X * 2f - 1f;
        var sy = 1f - mouse.Y * 2f;

        var near = Vector3.TransformCoordinate(new Vector3(sx, sy, 0f), invViewProj);
        var far = Vector3.TransformCoordinate(new Vector3(sx, sy, 1f), invViewProj);
        if (!IsFinite(near) || !IsFinite(far))
            return false;

        var dir = far - near;
        var len = dir.Length();
        if (len < 1e-8f)
            return false;

        origin = near;
        direction = dir / len;
        return true;
    }

    static bool IsFinite(Vector3 v) =>
        float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
}
