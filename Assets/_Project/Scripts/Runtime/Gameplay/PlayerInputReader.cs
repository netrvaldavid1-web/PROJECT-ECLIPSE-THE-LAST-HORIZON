using UnityEngine;
using UnityEngine.InputSystem;

namespace Eclipse.Gameplay
{
    /// <summary>
    /// Čte vstup z klávesnice/myši a gamepadu (Input System). Akce jsou definované v kódu, aby šly později
    /// přemapovat a ukládat. Testy mohou vstup přepsat přes <see cref="SetOverride"/>.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        public Vector2 Move { get; private set; }
        public Vector2 LookDelta { get; private set; }
        /// <summary>True, pokud LookDelta pochází z myši (pixely), false pro páčku (−1..1).</summary>
        public bool LookIsPointer { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool WalkHeld { get; private set; }
        public bool CrouchToggled { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool ToggleViewPressed { get; private set; }

        InputAction _move, _look, _lookStick, _sprint, _walk, _crouch, _interact, _toggleView;
        bool _hasOverride;
        Vector2 _overrideMove;
        bool _overrideSprint, _overrideInteract;

        void Awake()
        {
            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddBinding("<Gamepad>/leftStick");

            _look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
            _lookStick = new InputAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick");
            _sprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            _sprint.AddBinding("<Gamepad>/leftStickPress");
            _walk = new InputAction("Walk", InputActionType.Button, "<Keyboard>/leftAlt");
            _crouch = new InputAction("Crouch", InputActionType.Button, "<Keyboard>/c");
            _crouch.AddBinding("<Keyboard>/leftCtrl");
            _crouch.AddBinding("<Gamepad>/buttonEast");
            _interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            _interact.AddBinding("<Gamepad>/buttonSouth");
            _toggleView = new InputAction("ToggleView", InputActionType.Button, "<Keyboard>/v");
            _toggleView.AddBinding("<Gamepad>/dpad/up");
        }

        void OnEnable() { foreach (var a in All()) a.Enable(); }
        void OnDisable() { foreach (var a in All()) a.Disable(); }
        void OnDestroy() { foreach (var a in All()) a.Dispose(); }

        InputAction[] All() => new[] { _move, _look, _lookStick, _sprint, _walk, _crouch, _interact, _toggleView };

        /// <summary>Pro automatické testy: nahradí vstup z hardwaru.</summary>
        public void SetOverride(Vector2 move, bool sprint = false, bool interact = false)
        {
            _hasOverride = true;
            _overrideMove = move;
            _overrideSprint = sprint;
            _overrideInteract = interact;
        }

        public void ClearOverride() => _hasOverride = false;

        void Update()
        {
            if (_hasOverride)
            {
                Move = _overrideMove;
                SprintHeld = _overrideSprint;
                InteractPressed = _overrideInteract;
                _overrideInteract = false; // stisk platí jeden snímek
                LookDelta = Vector2.zero;
                ToggleViewPressed = false;
                return;
            }

            Move = _move.ReadValue<Vector2>();
            Vector2 stick = _lookStick.ReadValue<Vector2>();
            if (stick.sqrMagnitude > 0.01f)
            {
                LookDelta = stick;
                LookIsPointer = false;
            }
            else
            {
                LookDelta = _look.ReadValue<Vector2>();
                LookIsPointer = true;
            }
            SprintHeld = _sprint.IsPressed();
            WalkHeld = _walk.IsPressed();
            if (_crouch.WasPressedThisFrame()) CrouchToggled = !CrouchToggled;
            InteractPressed = _interact.WasPressedThisFrame();
            ToggleViewPressed = _toggleView.WasPressedThisFrame();
        }
    }
}
