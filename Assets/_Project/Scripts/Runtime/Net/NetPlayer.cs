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
    /// a posílá ho vlastníkovi; slot (barva, spawn) přiděluje server při připojení.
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

        static readonly Color[] SlotColors =
        {
            new(0.24f, 0.30f, 0.36f), new(0.55f, 0.22f, 0.18f), new(0.20f, 0.42f, 0.26f), new(0.50f, 0.42f, 0.16f),
            new(0.34f, 0.24f, 0.48f), new(0.16f, 0.42f, 0.46f), new(0.52f, 0.30f, 0.40f), new(0.30f, 0.30f, 0.30f),
            new(0.60f, 0.48f, 0.36f), new(0.14f, 0.20f, 0.40f),
        };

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
            ApplyColor(Slot.Value);
            _lastInventory = Inventory.CaptureState();

            if (owner)
            {
                Local = this;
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

        void OnSlotChanged(int _, int slot) => ApplyColor(slot);

        void ApplyColor(int slot)
        {
            if (slot < 0) return;
            var body = transform.Find("Body_Placeholder");
            if (body == null) return;
            var r = body.GetComponent<Renderer>();
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", SlotColors[slot % SlotColors.Length]);
            r.SetPropertyBlock(block);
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
