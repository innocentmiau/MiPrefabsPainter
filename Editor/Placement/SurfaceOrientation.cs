using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Placement
{
    // Turns a surface hit into the final transform of a painted instance, so a
    // prefab dropped on a wall or a ceiling stands on that face instead of world up.
    public static class SurfaceOrientation
    {

        private const float DIRECTION_EPSILON = 1e-6f;

        public static void Apply(Transform instance, SurfaceHit hit, PrefabPainterSettings settings, Vector3 strokeDirection)
        {
            PlacementPose pose = Solve(instance.rotation, instance.localScale, hit, settings, strokeDirection);

            instance.rotation = pose.Rotation;
            instance.localScale = pose.Scale;
            instance.position = pose.Position;

            // Seating has to come last, the measurement only means anything once
            // the instance is rotated, scaled and standing where it will stay.
            if (settings.SitOnSurface)
                instance.position += pose.Up * InstanceBounds.PivotToBase(instance, pose.Up);
        }

        // The whole placement, rolls included. The ghost calls this too, under a
        // fixed random seed, which is what lets the preview show the real spread
        // and variation without flickering a new roll every frame.
        public static PlacementPose Solve(Quaternion prefabRotation, Vector3 prefabScale, SurfaceHit hit, PrefabPainterSettings settings, Vector3 strokeDirection)
        {
            Vector3 up = ResolveUp(hit.Normal, settings);
            Quaternion rotation = ResolveRotation(prefabRotation, hit, settings, up, strokeDirection);

            if (settings.YawMode == YawMode.RANDOM)
                rotation = Quaternion.AngleAxis(Random.Range(0f, 360f), up) * rotation;

            rotation = ApplyTilt(rotation, settings, up);

            return new PlacementPose(hit.Point + hit.Normal * settings.SurfaceOffset, rotation, ResolveScale(prefabScale, settings), up);
        }

        // Normal blend of 0 keeps the prefab upright, 1 makes it fully match the face.
        public static Vector3 ResolveUp(Vector3 normal, PrefabPainterSettings settings) =>
            settings.AlignToNormal ? Vector3.Slerp(Vector3.up, normal, settings.NormalBlend).normalized : Vector3.up;

        // Everything about the rotation that is not a die roll. Both the real
        // placement and the ghost start here, so the preview cannot drift from
        // what actually lands.
        public static Quaternion ResolveRotation(Quaternion prefabRotation, SurfaceHit hit, PrefabPainterSettings settings, Vector3 up, Vector3 strokeDirection)
        {
            Quaternion rotation = prefabRotation;

            if (settings.AlignToNormal)
                rotation = Quaternion.FromToRotation(rotation * Vector3.up, up) * rotation;

            if (settings.YawMode == YawMode.FACE_TARGET)
                rotation = PointAt(rotation, settings.FaceTarget ? settings.FaceTarget.position - hit.Point : Vector3.zero, up);
            else if (settings.YawMode == YawMode.ALONG_STROKE)
                rotation = PointAt(rotation, strokeDirection, up);

            // Applied last so it corrects models whose forward axis is not +Z,
            // and so 180 turns a Face Target into a face away from target.
            if (settings.YawOffset != 0f)
                rotation = Quaternion.AngleAxis(settings.YawOffset, up) * rotation;

            return rotation;
        }

        // Points the instance forward along a direction, flattened onto the face
        // plane so only the spin changes and it keeps standing on that face.
        private static Quaternion PointAt(Quaternion rotation, Vector3 direction, Vector3 up)
        {
            Vector3 flattened = Vector3.ProjectOnPlane(direction, up);

            // No usable direction: the target is straight above or below this
            // point, or this is the opening dab of a stroke. Leave the yaw alone.
            if (flattened.sqrMagnitude < DIRECTION_EPSILON) return rotation;

            return Quaternion.LookRotation(flattened, up);
        }

        // A random lean off the face, in a random direction around it. A couple of
        // degrees is what stops a scatter of rocks looking machine placed.
        private static Quaternion ApplyTilt(Quaternion rotation, PrefabPainterSettings settings, Vector3 up)
        {
            if (settings.MaxTilt <= 0f) return rotation;

            Vector3 reference = Mathf.Abs(up.y) > .99f ? Vector3.right : Vector3.up;
            Vector3 tangent = Vector3.Cross(up, reference).normalized;
            Vector3 axis = Quaternion.AngleAxis(Random.Range(0f, 360f), up) * tangent;

            return Quaternion.AngleAxis(Random.Range(0f, settings.MaxTilt), axis) * rotation;
        }

        // Uniform rolls once and scales every axis together, which keeps a prop in
        // proportion. Per axis rolls three times, which is what makes a row of
        // bushes or rocks read as different plants rather than one plant resized.
        private static Vector3 ResolveScale(Vector3 prefabScale, PrefabPainterSettings settings)
        {
            if (!settings.RandomizeScale) return prefabScale;

            if (settings.UniformScale) return prefabScale * Random.Range(settings.MinScale.x, settings.MaxScale.x);

            return new Vector3(
                prefabScale.x * Random.Range(settings.MinScale.x, settings.MaxScale.x),
                prefabScale.y * Random.Range(settings.MinScale.y, settings.MaxScale.y),
                prefabScale.z * Random.Range(settings.MinScale.z, settings.MaxScale.z));
        }
    }
}
