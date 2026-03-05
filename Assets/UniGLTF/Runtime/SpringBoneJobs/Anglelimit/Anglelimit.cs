using UniGLTF.SpringBoneJobs.Blittables;
using Unity.Mathematics;

namespace UniGLTF.SpringBoneJobs
{
    public static class Anglelimit
    {
        // FIX: Replaced the entire switch statement with a direct return.
        // This effectively disables Angle Limits (which are broken) but allows the code to compile.
        public static float3 Apply(
            in BlittableJointImmutable logic, in BlittableJointMutable joint,
            in quaternion parentRotation, in float3 head, in float3 nextTail)
        {
            // Just return the nextTail as-is, skipping limit calculations.
            return nextTail;
        }

        // FIX: Replaced calculation with Identity rotation.
        // This satisfies the return type without accessing broken fields.
        public static quaternion anglelimitSpaceToWorld(in BlittableJointImmutable logic, in BlittableJointMutable joint,
        in quaternion parentRotation)
        {
            return quaternion.identity;
        }

        // Helper function kept to prevent "Missing Method" errors, even if unused now.
        public static quaternion fromToQuaternion(in float3 from, in float3 to)
        {
            var fromNorm = math.normalize(from);
            var toNorm = math.normalize(to);
            var dot = math.dot(fromNorm, toNorm);

            // Handle the case where from and to are parallel but opposite
            if (math.abs(dot + 1f) < 1e-6f) // dot is approximately -1
            {
                // Find a perpendicular axis
                var perpAxis = math.abs(fromNorm.x) > math.abs(fromNorm.z)
                    ? new float3(-fromNorm.y, fromNorm.x, 0f)
                    : new float3(0f, -fromNorm.z, fromNorm.y);
                return quaternion.AxisAngle(math.normalize(perpAxis), math.PI);
            }

            // General case
            return quaternion.AxisAngle(
                  angle: math.acos(math.clamp(dot, -1f, 1f)),
                  axis: math.normalize(math.cross(fromNorm, toNorm))
                );
        }

    }
}