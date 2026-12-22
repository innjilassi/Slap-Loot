using UnityEngine;
using UnityEngine.InputSystem;

public class SlapperInput : MonoBehaviour
{
    public Vector2 MoveInput { get; private set; }
    public bool HasMoveInput => MoveInput.sqrMagnitude > 0.01f;
    public Vector2 LookInput { get; private set; }

    // Only one of these can be true at a time
    public bool IsSlapping  { get; private set; }
    public bool IsVacuuming { get; private set; }

    [Header("Events")]
    public GameStateEvents gameStateEvents;

    private SlapLootInputSystem _input;
    private bool _isPaused;

    private void Awake()
    {
        _input = new SlapLootInputSystem();
    }

    private void OnEnable()
    {
        _input.Slapper.Enable();

        _input.Slapper.Move.performed += OnMove;
        _input.Slapper.Move.canceled  += OnMove;

        _input.Slapper.Look.performed += OnLook;
        _input.Slapper.Look.canceled  += OnLook;

        _input.Slapper.SlapHold.performed += OnSlapStarted;
        _input.Slapper.SlapHold.canceled  += OnSlapEnded;

        _input.Slapper.VaccumHold.performed += OnVacuumStarted;
        _input.Slapper.VaccumHold.canceled  += OnVacuumEnded;

        if (gameStateEvents != null)
        {
            gameStateEvents.OnPaused  += HandlePaused;
            gameStateEvents.OnResumed += HandleResumed;
        }
    }

    private void OnDisable()
    {
        _input.Slapper.Move.performed -= OnMove;
        _input.Slapper.Move.canceled  -= OnMove;

        _input.Slapper.Look.performed -= OnLook;
        _input.Slapper.Look.canceled  -= OnLook;

        _input.Slapper.SlapHold.performed -= OnSlapStarted;
        _input.Slapper.SlapHold.canceled  -= OnSlapEnded;

        _input.Slapper.VaccumHold.performed -= OnVacuumStarted;
        _input.Slapper.VaccumHold.canceled  -= OnVacuumEnded;

        if (gameStateEvents != null)
        {
            gameStateEvents.OnPaused  -= HandlePaused;
            gameStateEvents.OnResumed -= HandleResumed;
        }

        IsSlapping  = false;
        IsVacuuming = false;
        _isPaused   = false;

        _input.Slapper.Disable();
    }

    private void HandlePaused()
    {
        _isPaused = true;

        // Clear held state so the character doesn't keep moving/slapping
        MoveInput = Vector2.zero;
        LookInput = Vector2.zero;
        IsSlapping = false;
        IsVacuuming = false;

        _input.Slapper.Disable();
    }

    private void HandleResumed()
    {
        _isPaused = false;
        _input.Slapper.Enable();
    }

    // --- Move / Look ---
    private void OnMove(InputAction.CallbackContext ctx)
    {
        if (_isPaused) return;
        MoveInput = ctx.ReadValue<Vector2>();
    }

    private void OnLook(InputAction.CallbackContext ctx)
    {
        if (_isPaused) return;
        LookInput = ctx.ReadValue<Vector2>();
    }

    // --- Slap ---
    private void OnSlapStarted(InputAction.CallbackContext ctx)
    {
        if (_isPaused || IsVacuuming) return;
        IsSlapping = true;
    }

    private void OnSlapEnded(InputAction.CallbackContext ctx)
    {
        IsSlapping = false;
    }

    // --- Vacuum ---
    private void OnVacuumStarted(InputAction.CallbackContext ctx)
    {
        if (_isPaused || IsSlapping) return;
        IsVacuuming = true;
    }

    private void OnVacuumEnded(InputAction.CallbackContext ctx)
    {
        IsVacuuming = false;
    }
}