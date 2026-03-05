using UnityEngine;

// Add PickUp to the enum
public enum ActionType { 
    Dialog, 
    Mission, 
    SpawnCharacter, 
    LinaAction, 
    Wait, 
    SceneStart, 
    SceneFinish, 
    Walk, 
    PickUp, 
    MovePlayer 
}
public enum Actor { Player, Lina }
public enum DialogType { Spoken, Thought }
public enum TriggerType { Click, Distance, LookAtTarget, Auto }

[System.Serializable]
public class GameAction
{
    [Header("Editor Helper")]
    public string actionName;

    [Header("General Settings")]
    public ActionType type;
    public TriggerType trigger;
    
    public string nextSceneName;
    public float customDistance;
    public string missionDescription; 

    // ... (Keep the rest of your variables: actor, dialogText, targetObject, etc.)
    [Header("Wait Settings")]
    public float waitDuration;
    [Header("Constraints")]
    public Actor actor;
    public bool canMove;
    public bool canLook;
    [Header("Action Data")]
    [TextArea(2, 5)] public string dialogText;
    public DialogType dialogType;
    public Transform targetObject; 
    [Header("Lina Specifics")]
    public string expressionName; 
    [Range(0, 100)] public float expressionIntensity = 100f;
    public string animationTrigger;
    public bool lookAtPlayer;
}