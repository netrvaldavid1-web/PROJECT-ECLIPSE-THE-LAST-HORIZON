using System;
using System.Collections.Generic;
using Eclipse.Gameplay;
using Eclipse.Gameplay.Interaction;
using Eclipse.Gameplay.Survival;
using Unity.Netcode;
using UnityEngine;

namespace Eclipse.Net
{
    /// <summary>
    /// Síťový hráč. Pohyb je owner-autoritativní (NetworkTransform Owner), inventář drží server
    /// a posílá ho vlastníkovi; slot (postava, spawn) přiděluje server při připojení.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class NetPlayer : NetworkBehaviour
    {
        static readonly Dictionary<ulong, NetPlayer> ByClient = new();
        public static NetPlayer Local { get; private set; }
        public static event Action<NetPlayer> LocalSpawned;
        public static NetPlayer Of(ulong clientId) => ByClient.TryGetValue(clientId, out var p) ? p : null;
        public static IEnumerable<NetPlayer> All => ByClient.Values;

        public readonly NetworkVariable<int> Slot = new(-1);

        /// <summary>Přikrčení vlastníka – vzdálené kopie nemají zapnutý PlayerController.</summary>
        readonly NetworkVariable<bool> _crouch = new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        PlayerBody _body;
        public PlayerInventory Inventory { get; private set; }
        public Interactor Interactor { get; private set; }
        public PlayerController Controller { get; private set; }
        string _lastInventory;
        float _nextInventoryCheck;

        void Awake()
        {
            Inventory = GetComponent<PlayerInventory>();
            Interactor = GetComponent<Interactor>();
            Controller = GetComponent<PlayerController>();
            _body = GetComponent<PlayerBody>();
        }

        public override void OnNetworkSpawn()
        {
            ByClient[OwnerClientId] = this;
            bool owner = IsOwner;
            name = "Player_" + OwnerClientId;
            // Simulace (pohyb, vstup, potřeby, výběr interakce) běží jen u vlastníka.
            SetEnabled<PlayerController>(owner);
            SetEnabled<PlayerInputReader>(owner);
            SetEnabled<Interactor>(owner);
            SetEnabled<PlayerNeeds>(owner);
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = owner;

            if (IsServer && !owner) Interactor.Message += ForwardMessage;
            Slot.OnValueChanged += OnSlotChanged;
            ApplyLook(Slot.Value);
            _lastInventory = Inventory.CaptureState();

            if (owner)
            {
                Local = this;
                if (_body != null) _body.MarkLocal();
                LocalSpawned?.Invoke(this);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (ByClient.TryGetValue(OwnerClientId, out var p) && p == this) ByClient.Remove(OwnerClientId);
            if (Local == this) Local = null;
            Interactor.Message -= ForwardMessage;
            Slot.OnValueChanged -= OnSlotChanged;
        }

        void SetEnabled<T>(bool on) where T : Behaviour
        {
            var c = GetComponent<T>();
            if (c != null) c.enabled = on;
        }

        void OnSlotChanged(int _, int slot) => ApplyLook(slot);

        // Vzhled (jedna z deseti postav) určuje slot přidělený serverem.
        void ApplyLook(int slot)
        {
            if (_body != null) _body.SetLook(slot);
        }

        // ---- zprávy (server → vlastník) ----
        void ForwardMessage(string text) => MessageRpc(text);

        [Rpc(SendTo.Owner)]
        void MessageRpc(string text) => Interactor.ShowMessage(text);

        // ---- inventář ----
        /// <summary>Server: pošle vlastníkovi aktuální inventář z kopie na serveru.</summary>
        public void PushInventory()
        {
            if (!IsServer || IsOwner) return;
            _lastInventory = Inventory.CaptureState();
            InventoryToOwnerRpc(_lastInventory);
        }

        [Rpc(SendTo.Owner)]
        void InventoryToOwnerRpc(string json)
        {
            _lastInventory = json;
            Inventory.RestoreState(json);
        }

        // Lokální spotřeba (jídlo, léky z tabletu) u klienta – pošle změnu serveru. Důvěryhodná kooperace.
        void Update()
        {
            if (IsSpawned && IsOwner && Controller != null && _crouch.Value != Controller.IsCrouching) _crouch.Value = Controller.IsCrouching;
            if (IsSpawned && !IsOwner && _body != null) _body.RemoteCrouch = _crouch.Value;
            if (!IsSpawned || !IsOwner || IsServer || Time.unscaledTime < _nextInventoryCheck) return;
            _nextInventoryCheck = Time.unscaledTime + 0.5f;
            string now = Inventory.CaptureState();
            if (now == _lastInventory) return;
            _lastInventory = now;
            InventoryFromOwnerRpc(now);
        }

        [Rpc(SendTo.Server)]
        void InventoryFromOwnerRpc(string json)
        {
            _lastInventory = json;
            Inventory.RestoreState(json);
        }
    }
}
