using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class GameplayInput : MonoBehaviour
{
    [SerializeField] InputActionAsset actions;

    public Vector2 Move { get; private set; }
    public event Action StartPerformed;
    public event Action RestartPerformed;
    public event Action PausePerformed;
    public event Action SkillPerformed;
    public event Action UltimatePerformed;
    public event Action InteractPerformed;

    public bool AttackHeld => attack != null && attack.IsPressed();
    public Vector2 Pointer => aim != null ? aim.ReadValue<Vector2>() : Vector2.zero;

    InputAction move;
    InputAction dodge;
    InputAction start;
    InputAction restart;
    InputAction pause;
    InputAction attack;
    InputAction skill;
    InputAction ultimate;
    InputAction interact;
    InputAction aim;
    bool dodgeQueued;
    bool interactQueued;

    void OnEnable()
    {
        var map = actions.FindActionMap("Gameplay", true);
        move = map.FindAction("Move", true);
        dodge = map.FindAction("Dodge", true);
        start = map.FindAction("Start", true);
        restart = map.FindAction("Restart", true);
        pause = map.FindAction("Pause", true);
        attack = map.FindAction("Attack", true);
        skill = map.FindAction("Skill", true);
        ultimate = map.FindAction("Ultimate", true);
        interact = map.FindAction("Interact", true);
        aim = map.FindAction("Aim", true);

        move.performed += OnMove;
        move.canceled += OnMoveCanceled;
        dodge.performed += OnDodge;
        start.performed += OnStart;
        restart.performed += OnRestart;
        pause.performed += OnPause;
        skill.performed += OnSkill;
        ultimate.performed += OnUltimate;
        interact.performed += OnInteract;
        map.Enable();
    }

    void OnDisable()
    {
        if (move == null)
            return;

        move.performed -= OnMove;
        move.canceled -= OnMoveCanceled;
        dodge.performed -= OnDodge;
        start.performed -= OnStart;
        restart.performed -= OnRestart;
        if (pause != null)
            pause.performed -= OnPause;
        if (skill != null)
            skill.performed -= OnSkill;
        if (ultimate != null)
            ultimate.performed -= OnUltimate;
        if (interact != null)
            interact.performed -= OnInteract;
        move.actionMap.Disable();
    }

    void Update()
    {
        if (!dodgeQueued)
            return;
        dodgeQueued = false;
        var player = GetComponent<PlayerController>();
        if (player != null)
            player.Dodge();
    }

    public bool ConsumeInteract()
    {
        if (!interactQueued)
            return false;
        interactQueued = false;
        return true;
    }

    public void ClearInteract()
    {
        interactQueued = false;
    }

    public void SetMove(Vector2 value)
    {
        Move = value;
    }

    void OnMove(InputAction.CallbackContext context)
    {
        Move = context.ReadValue<Vector2>();
    }

    void OnMoveCanceled(InputAction.CallbackContext context)
    {
        Move = Vector2.zero;
    }

    void OnDodge(InputAction.CallbackContext context)
    {
        dodgeQueued = true;
    }

    void OnStart(InputAction.CallbackContext context)
    {
        StartPerformed?.Invoke();
    }

    void OnRestart(InputAction.CallbackContext context)
    {
        RestartPerformed?.Invoke();
    }

    void OnPause(InputAction.CallbackContext context)
    {
        PausePerformed?.Invoke();
    }

    void OnSkill(InputAction.CallbackContext context)
    {
        SkillPerformed?.Invoke();
    }

    void OnUltimate(InputAction.CallbackContext context)
    {
        UltimatePerformed?.Invoke();
    }

    void OnInteract(InputAction.CallbackContext context)
    {
        interactQueued = true;
        InteractPerformed?.Invoke();
    }
}
