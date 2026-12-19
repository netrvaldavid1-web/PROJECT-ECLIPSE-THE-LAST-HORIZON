using System;
using System.Collections.Generic;
using Eclipse.Gameplay;
using Eclipse.Gameplay.Interaction;
using Eclipse.Gameplay.Survival;
using Eclipse.Narrative;
using Eclipse.Save;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Eclipse.UI
{
    public enum TabletTab { Quests, Journal, Documents, Backpack }

    /// <summary>
    /// Herní UI (UI Toolkit): HUD, dialogový panel a kurýrní tablet. Vše se zapojuje v <see cref="Bind"/>,
    /// v Update se nic nehledá. Stavy lze řídit veřejnými metodami (testy, ladění).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    [RequireComponent(typeof(PanelRenderer))]
    public sealed partial class GameUI : MonoBehaviour
    {
        const float ToastSeconds = 3f;
        const int MaxToasts = 3;

        PanelRenderer _renderer;
        int _builtVersion = -1;

        NarrativeDirector _director;
        PlayerController _player;
        Interactor _interactor;
        PlayerInventory _inventory;
        PlayerNeeds _needs;
        SaveService _save;
        bool _bound;

        [Header("Scene wiring (auto-bind on Start)")]
        [SerializeField] NarrativeDirector sceneDirector;
        [SerializeField] PlayerController scenePlayer;
        [SerializeField] PlayerNeeds sceneNeeds;
        [SerializeField] SaveService sceneSave;

        public void SetSceneRefs(NarrativeDirector d, PlayerController p, PlayerNeeds n, SaveService s)
        { sceneDirector = d; scenePlayer = p; sceneNeeds = n; sceneSave = s; }

        void Start()
        {
            if (_bound || scenePlayer == null) return;
            Bind(sceneDirector, scenePlayer, scenePlayer.GetComponent<Interactor>(),
                 scenePlayer.GetComponent<PlayerInventory>(), sceneNeeds, sceneSave);
        }

        // Vstup
        bool _usingPad;
        bool _modalApplied;
        CursorLockMode _prevLock;
        bool _prevVisible;
        bool _interactorReenablePending;
        int _interactorReenableFrame;
        int _modalOpenedFrame = -10;

        public VisualElement Root { get; private set; }
        public bool IsTabletOpen { get; private set; }
        public bool IsDialogueOpen => _runner != null;
        public bool IsModalOpen => IsTabletOpen || IsDialogueOpen;

        void Awake()
        {
            _renderer = GetComponent<PanelRenderer>();
            _sessionStart = Time.unscaledTime;
        }

        void OnEnable()
        {
            if (_renderer == null) _renderer = GetComponent<PanelRenderer>();
            _renderer.RegisterUIReloadCallback(OnUIReload);
        }

        void OnDisable()
        {
            if (_renderer != null) _renderer.UnregisterUIReloadCallback(OnUIReload);
            TeardownVote();
            ReleaseModal();
        }

        void OnDestroy() => Unbind();

        void OnUIReload(PanelRenderer renderer, VisualElement root, int version)
        {
            if (version == _builtVersion && Root != null) return;
            _builtVersion = version;
            Root = root;
            QueryElements(root);
            BuildTabletChrome();
            RefreshAll();
        }

        /// <summary>Zapojí UI na herní systémy. Lze volat opakovaně (nejdřív odpojí staré napojení).</summary>
        public void Bind(NarrativeDirector director, PlayerController player, Interactor interactor,
                         PlayerInventory inventory, PlayerNeeds needs, SaveService save)
        {
            Unbind();
            _director = director; _player = player; _interactor = interactor;
            _inventory = inventory; _needs = needs; _save = save;
            _bound = true;
            InitVote();
            if (_director != null)
            {
                _director.Notify += Post;
                _director.QuestsChanged += OnQuestsChanged;
                _director.DialogueStarted += ShowDialogue;
                _director.DialogueStarted += WatchDialogueForVote;
                _director.Flags.Changed += OnFlagChanged;
            }
            if (_interactor != null) _interactor.Message += Post;
            if (_save != null) _save.Notify += Post;
            if (_needs != null) _needs.Changed += RefreshNeeds;
            if (Root != null) RefreshAll();
        }

        void Unbind()
        {
            TeardownVote();
            if (!_bound) return;
            _bound = false;
            if (_director != null)
            {
                _director.Notify -= Post;
                _director.QuestsChanged -= OnQuestsChanged;
                _director.DialogueStarted -= ShowDialogue;
                _director.DialogueStarted -= WatchDialogueForVote;
                _director.Flags.Changed -= OnFlagChanged;
            }
            if (_interactor != null) _interactor.Message -= Post;
            if (_save != null) _save.Notify -= Post;
            if (_needs != null) _needs.Changed -= RefreshNeeds;
            ReleaseModal();
        }

        void RefreshAll()
        {
            RefreshObjective();
            RefreshNeeds();
            RefreshPromptVisibility();
            if (IsTabletOpen) RefreshTablet();
        }

        void OnQuestsChanged()
        {
            RefreshObjective();
            if (IsTabletOpen) RefreshTablet();
        }

        void OnFlagChanged(string key)
        {
            if (IsTabletOpen) RefreshTablet();
        }

        /// <summary>Vrátí UI do výchozího stavu (testy): zavře vše, smaže zprávy, výzvu i deník.</summary>
        public void ResetState()
        {
            _runner = null;
            IsTabletOpen = false;
            ClearToasts();
            _log.Clear();
            _promptText = null; _lastPolledPrompt = null;
            _lastSeverity.Clear();
            if (Root != null)
            {
                _dialogue?.AddToClassList("hidden");
                _tabletLayer?.AddToClassList("hidden");
            }
            ReleaseModal();
            RefreshAll();
        }

        // ---------------------------------------------------------------- vstup

        void Update()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if (pad != null && pad.wasUpdatedThisFrame) SetPad(true);
            else if (kb != null && kb.anyKey.wasPressedThisFrame) SetPad(false);

            if (_interactorReenablePending && Time.frameCount >= _interactorReenableFrame)
            {
                _interactorReenablePending = false;
                if (_interactor != null && !IsModalOpen) _interactor.enabled = true;
            }

            UpdateVote(kb);
            PollPrompt();
            UpdateToasts();

            bool fresh = Time.frameCount > _modalOpenedFrame + 1;
            if (IsDialogueOpen) { if (fresh) HandleDialogueInput(kb, pad); }
            else if (IsTabletOpen) HandleTabletInput(kb, pad);
            else if (kb != null && kb.tabKey.wasPressedThisFrame || pad != null && pad.selectButton.wasPressedThisFrame)
                OpenTablet(_lastTab);
        }

        void SetPad(bool value)
        {
            if (_usingPad == value) return;
            _usingPad = value;
            string glyph = value ? "A" : "E";
            if (_promptKey != null) _promptKey.text = glyph;
            if (_continueKey != null) _continueKey.text = glyph;
        }

        // ---------------------------------------------------------------- modální stav (kurzor, zámek hráče)

        void ApplyModal()
        {
            bool modal = IsModalOpen;
            if (modal == _modalApplied) return;
            _modalApplied = modal;
            _modalOpenedFrame = Time.frameCount;
            if (modal)
            {
                _prevLock = UnityEngine.Cursor.lockState;
                _prevVisible = UnityEngine.Cursor.visible;
                UnityEngine.Cursor.lockState = CursorLockMode.None;
                UnityEngine.Cursor.visible = true;
                if (_interactor != null) _interactor.enabled = false;
                _interactorReenablePending = false;
            }
            else
            {
                UnityEngine.Cursor.lockState = _prevLock;
                UnityEngine.Cursor.visible = _prevVisible;
                // Interactor se vrací o snímek později, aby stejný stisk E nespustil nový rozhovor.
                _interactorReenablePending = true;
                _interactorReenableFrame = Time.frameCount + 1;
            }
            if (_player != null) _player.InputLocked = modal;
            RefreshPromptVisibility();
        }

        void ReleaseModal()
        {
            if (!_modalApplied) return;
            _runner = null; IsTabletOpen = false;
            ApplyModal();
            if (_interactor != null) _interactor.enabled = true;
            _interactorReenablePending = false;
        }

        // ---------------------------------------------------------------- pomocné tvůrce prvků

        static Label MakeLabel(string text, string cls)
        {
            var l = new Label(text);
            l.AddToClassList(cls);
            l.pickingMode = PickingMode.Ignore;
            return l;
        }

        static VisualElement MakeEl(string cls)
        {
            var e = new VisualElement();
            e.AddToClassList(cls);
            return e;
        }
    }
}
