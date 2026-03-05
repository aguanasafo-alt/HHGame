//using UniGLTF.Runtime.Utils; // Not needed anymore
using UniGLTF.SpringBoneJobs.Blittables;
using Unity.Mathematics;

namespace UniGLTF.SpringBoneJobs
{
    public static class SpringBoneCollision
    {
        public static bool TryCollide(
            in BlittableJointImmutable logic, in BlittableJointMutable joint, in BlittableTransform headTransform,
            in BlittableCollider collider, in BlittableTransform colliderTransform, float maxColliderScale,
            in float3 colliderWorldTail, in float3 colliderWorldPosition,
            in float3 nextTail, out float3 newNextTail)
        {
            switch (collider.colliderType)
            {
                case BlittableColliderType.Sphere:
                    return TryResolveSphereCollision(joint, collider, colliderWorldPosition, headTransform, maxColliderScale, logic, nextTail, out newNextTail);

                case BlittableColliderType.Capsule:
                    return TryResolveCapsuleCollision(colliderWorldTail, colliderWorldPosition, headTransform, joint, collider, maxColliderScale, logic, nextTail, out newNextTail);

                case BlittableColliderType.Plane:
                    return TryResolvePlaneCollision(joint, collider, colliderTransform, nextTail, out newNextTail);

                case BlittableColliderType.SphereInside:
                    return TryResolveSphereCollisionInside(joint, collider, colliderTransform, nextTail, out newNextTail);

                case BlittableColliderType.CapsuleInside:
                    return TryResolveCapsuleCollisionInside(joint, collider, colliderTransform, nextTail, out newNextTail);

                default:
                    throw new System.NotImplementedException();
            }
        }

        private static bool TryResolveSphereCollision(
            in BlittableJointMutable joint,
            in BlittableCollider collider,
            in float3 worldPosition,
            in BlittableTransform headTransform,
            in float maxColliderScale,
            in BlittableJointImmutable logic,
            in float3 nextTail, out float3 newNextTail)
        {
            var r = joint.radius + collider.radius * maxColliderScale;
            if (math.lengthsq(nextTail - worldPosition) <= (r * r))
            {
                // Hit. Push out in the direction of the collider radius
                var normal = math.normalize(nextTail - worldPosition);
                var posFromCollider = worldPosition + normal * r;
                // Force length to boneLength
                newNextTail = (float3)headTransform.position + math.normalize(posFromCollider - (float3)headTransform.position) * logic.length;
                return true;
            }
            else
            {
                newNextTail = default;
                return false;
            }
        }

        private static bool TryResolveCapsuleCollision(
            float3 worldTail,
            float3 worldPosition,
            BlittableTransform headTransform,
            BlittableJointMutable joint,
            BlittableCollider collider,
            float maxColliderScale,
            BlittableJointImmutable logic,
            in float3 nextTail, out float3 newNextTail)
        {
            var direction = worldTail - worldPosition;
            if (math.lengthsq(direction) == 0)
            {
                // Sphere check on head side hemisphere
                return TryResolveSphereCollision(joint, collider, worldPosition, headTransform, maxColliderScale, logic, nextTail, out newNextTail);
            }
            var P = math.normalize(direction);
            var Q = (float3)headTransform.position - worldPosition;
            var dot = math.dot(P, Q);
            if (dot <= 0)
            {
                // Sphere check on head side hemisphere
                return TryResolveSphereCollision(joint, collider, worldPosition, headTransform, maxColliderScale, logic, nextTail, out newNextTail);
            }
            if (dot >= math.length(direction))
            {
                // Sphere check on tail side hemisphere
                return TryResolveSphereCollision(joint, collider, worldTail, headTransform, maxColliderScale, logic, nextTail, out newNextTail);
            }

            // Closest point to m_transform.position on head-tail
            var p = worldPosition + P * dot;
            return TryResolveSphereCollision(joint, collider, p, headTransform, maxColliderScale, logic, nextTail, out newNextTail);
        }

        private static bool TryResolvePlaneCollision(
            in BlittableJointMutable joint,
            in BlittableCollider collider,
            in BlittableTransform colliderTransform,
            in float3 nextTail, out float3 newNextTail)
        {
            // REPLACED MathHelper.MultiplyPoint with math.transform
            var transformedOffset = math.transform(colliderTransform.localToWorldMatrix, collider.offset);
            
            // REPLACED MathHelper.MultiplyVector with math.rotate (for vectors/directions)
            var transformedNormal = math.normalize(math.rotate(colliderTransform.localToWorldMatrix, collider.tailOrNormal));
            
            var delta = nextTail - transformedOffset;

            // Distance between joint and collider. Negative value indicates collision
            var distance = math.dot(delta, transformedNormal) - joint.radius;

            if (distance < 0)
            {
                // Direction of distance between joint and collider. If colliding, push joint in this direction
                var direction = transformedNormal;
                newNextTail = nextTail - direction * distance;
                return true;
            }
            else
            {
                newNextTail = default;
                return false;
            }
        }

        private static bool TryResolveSphereCollisionInside(
            in BlittableJointMutable joint,
            in BlittableCollider collider,
            in BlittableTransform colliderTransform,
            in float3 nextTail, out float3 newNextTail)
        {
            // REPLACED MathHelper.MultiplyPoint
            var transformedOffset = math.transform(colliderTransform.localToWorldMatrix, collider.offset);
            
            var delta = nextTail - transformedOffset;

            // Distance between joint and collider. Negative value indicates collision
            var distance = collider.radius - joint.radius - math.length(delta);

            // Direction of distance between joint and collider. If colliding, push joint in this direction
            if (distance < 0)
            {
                var direction = -1 * math.normalize(delta);
                newNextTail = nextTail - direction * distance;
                return true;
            }
            else
            {
                newNextTail = default;
                return false;
            }
        }

        private static bool TryResolveCapsuleCollisionInside(
            in BlittableJointMutable joint,
            in BlittableCollider collider,
            in BlittableTransform colliderTransform,
            in float3 nextTail, out float3 newNextTail)
        {
            // REPLACED MathHelper.MultiplyPoint
            var transformedOffset = math.transform(colliderTransform.localToWorldMatrix, collider.offset);
            // REPLACED MathHelper.MultiplyPoint
            var transformedTail = math.transform(colliderTransform.localToWorldMatrix, collider.tailOrNormal);
            
            var offsetToTail = transformedTail - transformedOffset;
            var lengthSqCapsule = math.lengthsq(offsetToTail);

            var delta = nextTail - transformedOffset;
            var dot = math.dot(offsetToTail, delta);

            if (dot < 0.0)
            {
                // Joint is on the start point side of the capsule
                // Do nothing
            }
            else if (dot > lengthSqCapsule)
            {
                // Joint is on the end point side of the capsule
                delta -= offsetToTail;
            }
            else
            {
                // Joint is between start and end of the capsule
                delta -= offsetToTail * (dot / lengthSqCapsule);
            }

            // Distance between joint and collider. Negative value indicates collision
            var distance = collider.radius - joint.radius - math.length(delta);

            // Direction of distance between joint and collider. If colliding, push joint in this direction
            if (distance < 0)
            {
                var direction = -1 * math.normalize(delta);
                newNextTail = nextTail - direction * distance;
                return true;
            }
            else
            {
                newNextTail = default;
                return false;
            }
        }
    }
}