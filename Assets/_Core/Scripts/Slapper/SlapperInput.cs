using System;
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

    private SlapLootInputSystem _input;

    private void Awake()
    {
        _input = new SlapLootInputSystem();
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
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

        IsSlapping  = false;
        IsVacuuming = false;

        _input.Slapper.Disable();
    }

    // --- Move / Look ---
    private void OnMove(InputAction.CallbackContext ctx) => MoveInput = ctx.ReadValue<Vector2>();
    private void OnLook(InputAction.CallbackContext ctx) => LookInput = ctx.ReadValue<Vector2>();

    // --- Slap ---
    private void OnSlapStarted(InputAction.CallbackContext ctx)
    {
        // Cannot start slapping if vacuuming
        if (IsVacuuming) return;
        IsSlapping = true;
    }

    private void OnSlapEnded(InputAction.CallbackContext ctx)
    {
        IsSlapping = false;
    }

    // --- Vacuum ---
    private void OnVacuumStarted(InputAction.CallbackContext ctx)
    {
        // Cannot start vacuuming if slapping
        if (IsSlapping) return;
        IsVacuuming = true;
    }

    private void OnVacuumEnded(InputAction.CallbackContext ctx)
    {
        IsVacuuming = false;
    }
}