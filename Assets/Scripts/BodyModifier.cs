using UnityEngine;

[RequireComponent(typeof(Animator))]
public class BodyModifier : MonoBehaviour
{
    [Header("Tiptoe Settings")]
    [Range(0, 1)] public float tiptoeAmount = 0.65f; // 0 = Flat, 1 = Full Tiptoe
    public float maxFootAngle = 45f;   // How many degrees to bend the foot
    public float hipHeightOffset = 0.15f; // How high to lift the body

    private Animator anim;
    private Transform leftFoot;
    private Transform rightFoot;
    private Transform hips;

    void Start()
    {
        anim = GetComponent<Animator>();
        
        // Automatically find the bones using Unity's Humanoid system
        leftFoot = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
        rightFoot = anim.GetBoneTransform(HumanBodyBones.RightFoot);
        hips = anim.GetBoneTransform(HumanBodyBones.Hips);
    }

    // LateUpdate runs AFTER the animation has played for this frame.
    // This allows us to override the animation's result.
    void LateUpdate()
    {
        if (tiptoeAmount > 0)
        {
            ApplyTiptoe();
        }
    }

    void ApplyTiptoe()
    {
        if (leftFoot == null || rightFoot == null || hips == null) return;

        // 1. Lift the Hips
        // We move the hips UP locally or globally depending on your setup.
        // Usually, adding to the Y axis works best.
        Vector3 hipPos = hips.position;
        hipPos.y += hipHeightOffset * tiptoeAmount;
        hips.position = hipPos;

        // 2. Rotate the Feet
        // We rotate around the local axis (usually Right/X axis for feet)
        // We use Slerp to blend smoothy based on 'tiptoeAmount'
        
        // Left Foot
        Quaternion leftRot = leftFoot.rotation;
        // Calculate the rotation: Rotate X axis by maxFootAngle
        Quaternion targetRotL = leftRot * Quaternion.Euler(maxFootAngle, 0, 0); 
        leftFoot.rotation = Quaternion.Slerp(leftRot, targetRotL, tiptoeAmount);

        // Right Foot
        Quaternion rightRot = rightFoot.rotation;
        Quaternion targetRotR = rightRot * Quaternion.Euler(maxFootAngle, 0, 0);
        rightFoot.rotation = Quaternion.Slerp(rightRot, targetRotR, tiptoeAmount);
    }
}