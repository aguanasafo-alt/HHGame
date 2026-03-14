using UnityEngine;
using System.Collections;

public class CharacterControllerLina : MonoBehaviour
{
    [Header("Configuration")]
    public SkinnedMeshRenderer faceRenderer;
    public Animator bodyAnimator;
    
    [Header("Manual Head Look")]
    public Transform headBone;
    public float maxAngle = 85.0f;
    public float lookSpeed = 5.0f;    
    public float returnSpeed = 2.0f;  

    [Header("Interaction")]
    public Transform rightHandSocket;
    
    [Header("Lip Sync")]
    public float talkSpeed = 8f; 
    public float mouthIntensity = 40f;
    public float secondsPerCharacter = 0.06f; // Adjust this to match voice speed
    
    private string[] vowels = { "Fcl_MTH_A", "Fcl_MTH_I", "Fcl_MTH_U", "Fcl_MTH_E", "Fcl_MTH_O" };
    private int[] cachedVowelIndices;
    private int activeExpressionIndex = -1;
    private Coroutine talkingRoutine;

    // Internal state
    private bool isTrackingPlayer = false;
    private Transform trackingTarget;
    private float currentWeight = 0.0f;

    void Start()
    {
        if (faceRenderer != null)
        {
            Mesh mesh = faceRenderer.sharedMesh;
            cachedVowelIndices = new int[vowels.Length];
            for (int i = 0; i < vowels.Length; i++)
                cachedVowelIndices[i] = mesh.GetBlendShapeIndex(vowels[i]);
        }
    }

    void LateUpdate()
    {
        // (Keep exact same head tracking logic as before)
        if (headBone == null) return;
        float targetWeight = 0.0f;
        Quaternion animationRotation = headBone.rotation;
        Quaternion targetLookRotation = animationRotation;

        if (isTrackingPlayer && trackingTarget != null)
        {
            Vector3 dirToPlayer = trackingTarget.position - headBone.position;
            float angle = Vector3.Angle(transform.forward, dirToPlayer);
            if (dirToPlayer != Vector3.zero) targetLookRotation = Quaternion.LookRotation(dirToPlayer);
            if (angle < maxAngle) targetWeight = 1.0f;
        }

        float speedToUse = (targetWeight > currentWeight) ? lookSpeed : returnSpeed;
        currentWeight = Mathf.Lerp(currentWeight, targetWeight, Time.deltaTime * speedToUse);

        if (currentWeight > 0.001f)
            headBone.rotation = Quaternion.Slerp(animationRotation, targetLookRotation, currentWeight);
    }

    // --- UPDATED TALKING LOGIC ---

    public void StartTalking(string text)
    {
        if (string.IsNullOrEmpty(text) || !ContainsLetters(text)) 
        {
            ResetMouth();
            return;
        }

        // NO BUFFER: Purely length based. 
        // If text is 3 letters (0.12s), she speaks for exactly 0.12s.
        float duration = text.Length * secondsPerCharacter; 

        if (talkingRoutine != null) StopCoroutine(talkingRoutine);
        talkingRoutine = StartCoroutine(AnimateMouthProcess(duration));
    }

    // Helper to check if there are actual words
    bool ContainsLetters(string t)
    {
        foreach (char c in t)
        {
            if (char.IsLetterOrDigit(c)) return true;
        }
        return false;
    }

    public void StopTalking()
    {
        if (talkingRoutine != null) StopCoroutine(talkingRoutine);
        ResetMouth();
    }

    public void GrabObject(Transform objectToGrab)
    {
        if (rightHandSocket == null || objectToGrab == null) return;

        // 1. Disable Physics (if the object has a Rigidbody)
        Rigidbody rb = objectToGrab.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true; // Stop gravity
            rb.detectCollisions = false; // Stop bumping into things
        }

        // 2. Parent it to the hand (This is the magic!)
        objectToGrab.SetParent(rightHandSocket);

        // 3. Snap Position/Rotation to the socket
        objectToGrab.localPosition = Vector3.zero;
        objectToGrab.localRotation = Quaternion.identity;
    }

    IEnumerator AnimateMouthProcess(float duration)
    {
        if (cachedVowelIndices == null || cachedVowelIndices.Length == 0) yield break;

        float endTime = Time.time + duration;

        // Loop until time runs out
        while (Time.time < endTime)
        {
            int targetIndex = cachedVowelIndices[Random.Range(0, cachedVowelIndices.Length)];
            if (targetIndex == -1) { yield return null; continue; }

            // 1. OPEN MOUTH
            float t = 0;
            while (t < 1f)
            {
                // FORCE STOP: If time is up, break immediately
                if (Time.time >= endTime) break;

                t += Time.deltaTime * talkSpeed;
                faceRenderer.SetBlendShapeWeight(targetIndex, Mathf.Lerp(0, mouthIntensity, t));
                yield return null;
            }

            // 2. CLOSE MOUTH
            t = 0;
            while (t < 1f)
            {
                // We typically let it close even if time is up, so it doesn't snap, 
                // but we speed it up slightly to finish clean.
                t += Time.deltaTime * (talkSpeed * 1.5f); 
                faceRenderer.SetBlendShapeWeight(targetIndex, Mathf.Lerp(mouthIntensity, 0, t));
                yield return null;
            }
            
            yield return null; 
        }
        
        ResetMouth();
    }

    void ResetMouth()
    {
        if (faceRenderer == null || cachedVowelIndices == null) return;
        for (int i = 0; i < cachedVowelIndices.Length; i++)
        {
            if (cachedVowelIndices[i] != -1) faceRenderer.SetBlendShapeWeight(cachedVowelIndices[i], 0);
        }
    }

    // (Keep SetHeadTracking, SetExpression, PlayAnimation same as before)
    public void SetHeadTracking(bool isActive, Transform target) { isTrackingPlayer = isActive; trackingTarget = target; }
    public void SetExpression(string expressionName, float intensity) {
        if (faceRenderer == null) return;
        // Only reset the previously active expression — avoids killing lip sync
        if (activeExpressionIndex != -1) faceRenderer.SetBlendShapeWeight(activeExpressionIndex, 0);
        activeExpressionIndex = -1;
        if (!string.IsNullOrEmpty(expressionName)) {
            int index = faceRenderer.sharedMesh.GetBlendShapeIndex(expressionName);
            if (index != -1) { faceRenderer.SetBlendShapeWeight(index, intensity); activeExpressionIndex = index; }
        }
    }
    public void PlayAnimation(string triggerName) {
        if (bodyAnimator != null && !string.IsNullOrEmpty(triggerName) && bodyAnimator.gameObject.activeInHierarchy) bodyAnimator.SetTrigger(triggerName);
    }
}