using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using System.Collections;
using UnityEngine.SceneManagement;

public class SceneDirector : MonoBehaviour
{
    [Header("Configuration")]
    public FirstPersonController playerScript;
    public CharacterControllerLina linaScript;
    public GameObject markerPrefab;
    
    [Header("Settings")]
    public float playerAutoMoveSpeed = 3.0f;
    public float missionDistanceThreshold = 1.0f;
    public float markerHeightOffset = 0.5f;
    public float lookAtPrecision = 0.95f; // Higher = Requires more precise looking
    public float walkSpeed = 0.5f;

    [Header("Scene Sequence")]
    public List<GameAction> sequence = new List<GameAction>();

    [Header("UI & Visuals")]
    public MissionZoneVisualizer missionRing;

    // Internal State
    private int currentIndex = 0;
    private GameAction currentAction;
    private GameObject activeMarker;
    private bool isSceneActive = false;
    private Coroutine activeMarkerRoutine;
    private float currentWaitTimer = 0f; // NEW: Timer
    
    // NEW: Prevents completing the mission while marker is still flying
    private bool isMarkerAnimating = false; 

    void Start()
    {
        if (markerPrefab != null)
        {
            activeMarker = Instantiate(markerPrefab);
            activeMarker.SetActive(false);
        }
        
        if (sequence.Count > 0)
        {
            isSceneActive = true;
            PlayAction(sequence[0]);
        }
    }

    bool CheckPlayerLookingAt(Transform target)
    {
        // 1. Precise Raycast (Touching with crosshair)
        Ray ray = new Ray(playerScript.playerCamera.transform.position, playerScript.playerCamera.transform.forward);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, 50.0f)) // Increased range
        {
            // Check if we hit the target OR a child of the target (like hitting the chest when target is root)
            if (hit.transform == target || hit.transform.IsChildOf(target))
            {
                return true;
            }
        }

        // 2. Forgiving "General Direction" check
        Vector3 dirToTarget = (target.position - playerScript.playerCamera.transform.position).normalized;
        float dot = Vector3.Dot(playerScript.playerCamera.transform.forward, dirToTarget);
        if (dot > lookAtPrecision) return true;

        return false;
    }

    void PlayAction(GameAction action)
    {
        if (missionRing != null) missionRing.HideZone();
        currentAction = action;
        Debug.Log($"[DIRECTOR] Starting Action: '{action.actionName}' | Type: {action.type} | Trigger: {action.trigger}");

        if (linaScript != null) linaScript.StopTalking();

        if (playerScript != null)
        {
            playerScript.canMove = action.canMove;
            playerScript.canLook = action.canLook;
        }

        if (action.type != ActionType.MovePlayer)
        {
            // Ensure physics are on (just in case)
            CharacterController cc = playerScript.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;
            playerScript.enabled = true;
        }

        if (action.type == ActionType.MovePlayer)
        {
            playerScript.canMove = false;
            playerScript.canLook = false;
        }

        switch (action.type)
        {
            case ActionType.SceneStart:
                UIManager.Instance.HideDialog();
                StartCoroutine(ExecuteSceneStart(action.waitDuration));
                break;
            case ActionType.SceneFinish:
                UIManager.Instance.HideDialog();
                StartCoroutine(ExecuteSceneFinish(action.nextSceneName));
                break;
            case ActionType.Walk:
                UIManager.Instance.HideDialog();
                if (linaScript != null && action.targetObject != null) StartCoroutine(ExecuteWalk(action.targetObject));
                else NextAction();
                break;
            case ActionType.PickUp:
                UIManager.Instance.HideDialog();
                if (linaScript != null && action.targetObject != null) linaScript.GrabObject(action.targetObject);
                NextAction();
                break;
            case ActionType.Dialog:
                string name = action.actor == Actor.Lina ? "Lina" : "Player";
                UIManager.Instance.ShowDialog(name, action.dialogText, action.dialogType == DialogType.Thought);
                if (linaScript != null) {
                    ApplyLinaState(action);
                    if (action.actor == Actor.Lina && action.dialogType == DialogType.Spoken) linaScript.StartTalking(action.dialogText);
                }
                break;
            case ActionType.Mission:
                UIManager.Instance.HideDialog();
                if (!string.IsNullOrEmpty(action.missionDescription)) UIManager.Instance.ShowMission(action.missionDescription);
                if (activeMarker && action.targetObject != null) {
                    if (activeMarkerRoutine != null) StopCoroutine(activeMarkerRoutine);
                    Vector3 targetPos = action.targetObject.position + Vector3.up * markerHeightOffset;
                    activeMarkerRoutine = StartCoroutine(AnimateMarkerProcess(targetPos));
                }
                // IMPORTANT: Mission usually auto-advances, but let's log it
                Debug.Log("[DIRECTOR] Mission Setup Complete. Waiting for trigger logic...");
                break;
            case ActionType.SpawnCharacter:
                if (linaScript != null && action.targetObject != null) {
                    linaScript.gameObject.SetActive(true);
                    linaScript.transform.position = action.targetObject.position;
                    linaScript.transform.rotation = action.targetObject.rotation;
                    ApplyLinaState(action);
                }
                break;
            case ActionType.LinaAction:
                UIManager.Instance.HideDialog();
                if (linaScript != null) ApplyLinaState(action);
                break;
            case ActionType.Wait:
                UIManager.Instance.HideDialog();
                currentWaitTimer = action.waitDuration;
                Debug.Log($"[DIRECTOR] Wait Action Started. Timer Set to: {currentWaitTimer}");
                break;
            case ActionType.MovePlayer:
                UIManager.Instance.HideDialog();
                if (action.targetObject != null)
                {
                    StartCoroutine(ExecutePlayerMove(action.targetObject));
                }
                else
                {
                    NextAction();
                }
                break;
        }
    }

    IEnumerator ExecutePlayerMove(Transform target)
    {
        Debug.Log($"[MOVE PLAYER] Starting Move to '{target.name}'...");

        Transform playerTrans = playerScript.transform;
        Vector3 startPos = playerTrans.position;
        Quaternion startRot = playerTrans.rotation;

        // 1. Calculate how long it should take
        // Distance / Speed = Time (e.g., 5 meters / 3 speed = 1.66 seconds)
        float distance = Vector3.Distance(startPos, target.position);
        float duration = distance / playerAutoMoveSpeed;
        
        // Safety: Ensure duration is at least 0.1s to avoid divide-by-zero errors
        if (duration < 0.1f) duration = 0.5f; 

        // 2. Disable Controls
        // IMPORTANT: Disable the SCRIPT itself so it stops calculating physics/input
        playerScript.enabled = false; 
        CharacterController cc = playerScript.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        // 3. The Time Loop (Guaranteed to finish)
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float percent = elapsed / duration; // 0 to 1
            
            // Smooth movement (Ease In/Out looks nicer)
            float smoothPercent = Mathf.SmoothStep(0f, 1f, percent);

            // Lerp Position
            playerTrans.position = Vector3.Lerp(startPos, target.position, smoothPercent);

            // Lerp Rotation
            playerTrans.rotation = Quaternion.Slerp(startRot, target.rotation, smoothPercent);

            yield return null;
        }

        // 4. Force exact final position
        playerTrans.position = target.position;
        playerTrans.rotation = target.rotation;

        // 5. Re-enable Controls
        if (cc != null) cc.enabled = true;
        playerScript.enabled = true; // Turn the script back on

        Debug.Log("[MOVE PLAYER] Finished! Calling NextAction...");
        
        // 6. Proceed
        NextAction();
    }

    void Update()
    {
        if (!isSceneActive) return;
        if (isMarkerAnimating) return; 
        if (currentAction.type == ActionType.MovePlayer) return;

        // CRITICAL FIX: Ignore Special Actions
        // These actions run Coroutines that call NextAction() automatically.
        // If we let Update() touch them, they will fire twice!
        if (currentAction.type == ActionType.SceneStart || 
            currentAction.type == ActionType.SceneFinish || 
            currentAction.type == ActionType.Walk || 
            currentAction.type == ActionType.PickUp||
            currentAction.type == ActionType.MovePlayer)
        {
            return; // STOP HERE. Do not check triggers.
        }

        bool shouldAdvance = false;

        // Existing Wait Logic
        if (currentAction.type == ActionType.Wait && currentAction.waitDuration > 0)
        {
            currentWaitTimer -= Time.deltaTime;
            if (currentWaitTimer <= 0) shouldAdvance = true;
        }
        else 
        {
            switch (currentAction.trigger)
            {
                case TriggerType.Click:
                    if (Mouse.current.leftButton.wasPressedThisFrame) shouldAdvance = true;
                    break;

                case TriggerType.Distance:
                    if (currentAction.targetObject != null)
                    {
                        // 1. Get the Zone Size (Radius)
                        float zoneRadius = currentAction.customDistance > 0 ? currentAction.customDistance : missionDistanceThreshold;

                        // 2. Calculate Distance (Skin to Center)
                        float currentDist = GetDistancePlayerSkinToSphere(currentAction.targetObject);

                        // --- VISUALIZE ---
                        if (missionRing != null)
                        {
                            // Show the bubble at the Target's real position (floating or floor)
                            missionRing.ShowZone(currentAction.targetObject.position, zoneRadius);
                        }
                        // -----------------

                        // 3. Check Trigger
                        // If distance to skin is LESS than the Zone Radius, we are inside!
                        if (currentDist <= zoneRadius) 
                        {
                            shouldAdvance = true;
                            if (activeMarker) activeMarker.SetActive(false);
                            if (missionRing != null) missionRing.HideZone();
                            UIManager.Instance.HideMission();
                        }
                    }
                    break;

                case TriggerType.LookAtTarget:
                    if (currentAction.targetObject != null && CheckPlayerLookingAt(currentAction.targetObject)) shouldAdvance = true;
                    break;

                case TriggerType.Auto:
                    shouldAdvance = true;
                    break;
            }
        }

        if (shouldAdvance) NextAction();
    }

    // Calculates distance from PLAYER'S SKIN to TARGET'S SKIN
    float GetSmartDistance(Vector3 playerPos, Transform target)
    {
        // 1. Get Player Radius
        float playerRadius = 0.5f;
        var cc = playerScript.GetComponent<CharacterController>();
        if (cc != null) playerRadius = cc.radius * playerScript.transform.lossyScale.x;
        else 
        {
            var col = playerScript.GetComponent<CapsuleCollider>();
            if (col != null) playerRadius = col.radius * playerScript.transform.lossyScale.x;
        }

        Vector3 flatPlayerPos = playerPos;
        flatPlayerPos.y = 0;

        // 2. SMART SEARCH: Look for collider on Parent OR Children
        Collider targetCol = target.GetComponentInChildren<Collider>(); // CHANGED THIS LINE
        
        Vector3 targetPoint;

        if (targetCol != null)
        {
            // Found a collider (maybe on a child mesh)! 
            // Calculate closest point on THAT surface.
            Vector3 closestPoint3D = targetCol.ClosestPoint(playerPos);
            targetPoint = closestPoint3D;
            targetPoint.y = 0;
            
            // Debug: Prove we found it
            // Debug.Log($"[SMART DIST] Found Collider on: {targetCol.name}"); 
        }
        else
        {
            // Still no collider? Use position, but warn the user.
            targetPoint = target.position;
            targetPoint.y = 0;
        }

        float rawDistance = Vector3.Distance(flatPlayerPos, targetPoint);
        return Mathf.Max(0, rawDistance - playerRadius);
    }

    void OnDrawGizmos()
    {
        if (currentAction == null || currentAction.targetObject == null) return;
        
        // Only draw if we are waiting for distance
        if (currentAction.trigger == TriggerType.Distance && isSceneActive)
        {
            // Draw the Target Center
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(currentAction.targetObject.position, 0.2f);

            // Draw the Trigger Zone
            float radius = currentAction.customDistance > 0 ? currentAction.customDistance : missionDistanceThreshold;
            
            Gizmos.color = Color.yellow;
            // Draw a flat disc on the floor to show the area
            Vector3 center = currentAction.targetObject.position;
            center.y = playerScript != null ? playerScript.transform.position.y : center.y; // Draw at player height
            
            Gizmos.DrawWireSphere(center, radius);
        }
    }

    IEnumerator ExecuteWalk(Transform target)
    {
        // 1. Trigger the Walk Animation
        // (Make sure you have a Trigger named "Walk" in Animator)
        if (linaScript != null) linaScript.PlayAnimation("Walk");

        // 2. Move Loop
        while (Vector3.Distance(linaScript.transform.position, target.position) > 0.05f)
        {
            // Rotate to look at target
            Vector3 direction = (target.position - linaScript.transform.position).normalized;
            if (direction != Vector3.zero)
            {
                Quaternion lookRot = Quaternion.LookRotation(direction);
                // Smooth rotation
                linaScript.transform.rotation = Quaternion.Slerp(linaScript.transform.rotation, lookRot, Time.deltaTime * 5f);
            }

            // Move forward
            linaScript.transform.position = Vector3.MoveTowards(
                linaScript.transform.position, 
                target.position, 
                walkSpeed * Time.deltaTime
            );

            yield return null; // Wait for next frame
        }

        // 3. Arrived! Force return to Idle
        // (Make sure you have a Trigger named "Idle" in Animator to break the walk loop)
        if (linaScript != null) linaScript.PlayAnimation("Idle");

        // 4. Go to next action
        NextAction();
    }

    IEnumerator ExecuteSceneStart(float delay)
    {
        // 1. Black Screen Hold (The Delay)
        if (delay > 0)
        {
            // Optional: You could show a "Loading..." text here if you wanted
            yield return new WaitForSeconds(delay);
        }

        // 2. Fade Process (Black -> Clear)
        // We keep the fade itself at 2.0 seconds, or you could add a variable for this too.
        yield return StartCoroutine(UIManager.Instance.FadeProcess(1f, 0f, 2.0f));
        
        // 3. Start Game
        NextAction();
    }

    IEnumerator ExecuteSceneFinish(string sceneName)
    {
        // 1. Wait for fade
        yield return StartCoroutine(UIManager.Instance.FadeProcess(0f, 1f, 2.0f));
        
        // 2. Load Scene
        if (!string.IsNullOrEmpty(sceneName))
        {
            SceneManager.LoadScene(sceneName);
        }
        else
        {
            Debug.Log("[SceneDirector] Finish! No next scene defined.");
        }
    }

    void ApplyLinaState(GameAction action)
    {
        // 1. Head Tracking
        if (action.lookAtPlayer)
             linaScript.SetHeadTracking(true, playerScript.playerCamera.transform);
        else
             linaScript.SetHeadTracking(false, null);

        // 2. Expression
        if (!string.IsNullOrEmpty(action.expressionName))
             linaScript.SetExpression(action.expressionName, action.expressionIntensity);

        // 3. Animation
        if (!string.IsNullOrEmpty(action.animationTrigger))
             linaScript.PlayAnimation(action.animationTrigger);
    }

    IEnumerator AnimateMarkerProcess(Vector3 finalPosition)
    {
        isMarkerAnimating = true; // LOCK TRIGGERS
        
        activeMarker.SetActive(true);
        activeMarker.transform.SetParent(playerScript.playerCamera.transform);
        activeMarker.transform.localPosition = new Vector3(0, 0, 1.0f);
        
        yield return new WaitForSeconds(1.0f); // Hover time

        activeMarker.transform.SetParent(null);
        
        while (Vector3.Distance(activeMarker.transform.position, finalPosition) > 0.05f)
        {
            activeMarker.transform.position = Vector3.MoveTowards(activeMarker.transform.position, finalPosition, 10.0f * Time.deltaTime); // Increased speed slightly
            yield return null;
        }
        activeMarker.transform.position = finalPosition;
        
        isMarkerAnimating = false; // UNLOCK TRIGGERS
    }

    public void NextAction()
    {
        currentIndex++;
        if (currentIndex < sequence.Count)
        {
            PlayAction(sequence[currentIndex]);
        }
        else
        {
            Debug.Log("Scene Finished!");
            isSceneActive = false;
            UIManager.Instance.HideDialog();
            playerScript.canMove = true;
            playerScript.canLook = true;
            if (activeMarker) activeMarker.SetActive(false);
        }
    }

    // Calculates the distance from the closest point on the Player's surface 
    // to the center of the Target Sphere.
    float GetDistancePlayerSkinToSphere(Transform target)
    {
        Vector3 playerPos = playerScript.transform.position;
        Vector3 targetPos = target.position;

        // 1. Get Player Dimensions (Fallback to standard sizes if missing)
        float playerHeight = 1.8f; 
        float playerRadius = 0.5f;

        // Try to get real values from CharacterController
        var cc = playerScript.GetComponent<CharacterController>();
        if (cc != null)
        {
            playerHeight = cc.height * playerScript.transform.lossyScale.y;
            playerRadius = cc.radius * playerScript.transform.lossyScale.x;
        }

        // 2. Find the "Closest Point on the Player's Vertical Line"
        // Imagine the player is a vertical line. We find which part of that line 
        // is closest to the target's height.
        // We clamp the Target's Y so it stays between Player's Feet and Head.
        float clampedY = Mathf.Clamp(targetPos.y, playerPos.y, playerPos.y + playerHeight);
        
        Vector3 closestPointOnSpine = new Vector3(playerPos.x, clampedY, playerPos.z);

        // 3. Calculate Distance from Spine to Target Center
        float distToSpine = Vector3.Distance(closestPointOnSpine, targetPos);

        // 4. Subtract Radius (Go from Spine to Skin)
        // If dist is negative, we are inside.
        float distToSkin = Mathf.Max(0, distToSpine - playerRadius);

        return distToSkin;
    }
}