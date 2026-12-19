using System;
using Eclipse.Gameplay;
using Eclipse.Gameplay.Interaction;
using Eclipse.Gameplay.Survival;
using Eclipse.Narrative;
using Eclipse.Save;
using Eclipse.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Eclipse.Net
{
    /// <summary>
    /// Spouští relaci: hostitel (i sólo hra) nebo klient. Max. 10 hráčů (master prompt), sloty a spawn
    /// přiděluje server v connection approval. Po spawnu lokálního hráče napojí kameru, UI a ukládání.
    /// Fáze 4a: přímé připojení IP/port; připojení kódem (Relay) je fáze 4b.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public sealed class NetBootstrap : MonoBehaviour
    {
        public const int MaxPlayers = 10;

        [SerializeField] ushort port = 7777;
        [SerializeField] bool autoStart = true;
        [SerializeField] Transform spawnPoint;
        [SerializeField] NarrativeDirector director;
        [SerializeField] SaveService save;
        [SerializeField] GameUI ui;
        [SerializeField] PlayerCameraRig cameraRig;
        [SerializeField] MonoBehaviour clockSource;
        [SerializeField] NetworkObject worldPrefab; // NetWorld – spawnuje server

        NetworkManager _nm;

        public void Configure(Transform spawn, NarrativeDirector d, SaveService s, GameUI u, PlayerCameraRig rig, MonoBehaviour clock, NetworkObject world)
        {
            spawnPoint = spawn; director = d; save = s; ui = u; cameraRig = rig; clockSource = clock; worldPrefab = world;
        }

        void Awake()
        {
            _nm = GetComponent<NetworkManager>();
            _nm.NetworkConfig.ConnectionApproval = true;
            _nm.ConnectionApprovalCallback = Approve;
            if (worldPrefab != null) _nm.AddNetworkPrefab(worldPrefab.gameObject);
            NetPlayer.LocalSpawned += BindLocal;
            if (save != null) save.Applied += OnSaveApplied;
        }

        void OnDestroy()
        {
            NetPlayer.LocalSpawned -= BindLocal;
            if (save != null) save.Applied -= OnSaveApplied;
        }

        static void OnSaveApplied()
        {
            if (NetWorld.Instance != null) NetWorld.Instance.BroadcastAll();
        }

        void Start()
        {
            if (!autoStart || _nm.IsListening) return;
            string join = JoinAddressFromArgs();
            if (join != null) StartClient(join);
            else StartHost();
        }

        public bool StartHost()
        {
            Transport.SetConnectionData("127.0.0.1", port, "0.0.0.0");
            bool ok = _nm.StartHost();
            if (save != null) save.enabled = true;
            if (ok && worldPrefab != null)
                Instantiate(worldPrefab).Spawn(destroyWithScene: true);
            return ok;
        }

        public bool StartClient(string address)
        {
            Transport.SetConnectionData(address, port);
            if (save != null) save.enabled = false; // svět ukládá hostitel
            return _nm.StartClient();
        }

        UnityTransport Transport => (UnityTransport)_nm.NetworkConfig.NetworkTransport;

        // "-eclipse-join <ip>"; v editoru navíc virtuální hráč Multiplayer Play Mode ("-name Player N") → 127.0.0.1.
        static string JoinAddressFromArgs()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-eclipse-join") return args[i + 1];
#if UNITY_EDITOR
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-name" && args[i + 1].StartsWith("Player ", StringComparison.Ordinal)) return "127.0.0.1";
#endif
            return null;
        }

        void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            int count = _nm.ConnectedClientsIds.Count;
            if (count >= MaxPlayers)
            {
                response.Approved = false;
                response.Reason = "Server je plný (max. 10 hráčů).";
                return;
            }
            int slot = FreeSlot();
            response.Approved = true;
            response.CreatePlayerObject = true;
            Vector3 basePos = spawnPoint != null ? spawnPoint.position : Vector3.zero;
            Quaternion rot = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;
            // Sloty v řadě vedle sebe, ať se hráči nespawnují do sebe.
            response.Position = basePos + rot * new Vector3((slot % 5) * 0.9f, 0f, -(slot / 5) * 0.9f);
            response.Rotation = rot;
            _pendingSlots[request.ClientNetworkId] = slot;
        }

        readonly System.Collections.Generic.Dictionary<ulong, int> _pendingSlots = new();

        int FreeSlot()
        {
            for (int s = 0; s < MaxPlayers; s++)
            {
                bool used = _pendingSlots.ContainsValue(s);
                if (!used) return s;
            }
            return 0;
        }

        void OnEnable() { if (_nm != null) Subscribe(); }

        void Subscribe()
        {
            _nm.OnClientConnectedCallback -= OnConnected;
            _nm.OnClientConnectedCallback += OnConnected;
            _nm.OnClientDisconnectCallback -= OnDisconnected;
            _nm.OnClientDisconnectCallback += OnDisconnected;
        }

        void OnConnected(ulong clientId)
        {
            if (!_nm.IsServer) return;
            var p = NetPlayer.Of(clientId);
            if (p != null && _pendingSlots.TryGetValue(clientId, out int slot)) p.Slot.Value = slot;
        }

        void OnDisconnected(ulong clientId)
        {
            if (_nm.IsServer) _pendingSlots.Remove(clientId);
        }

        void BindLocal(NetPlayer p)
        {
            var reader = p.GetComponent<PlayerInputReader>();
            var controller = p.Controller;
            var needs = p.GetComponent<PlayerNeeds>();
            if (cameraRig != null)
            {
                cameraRig.Bind(p.transform, reader, cameraRig.Camera, p.GetComponentsInChildren<Renderer>());
                controller.SetCameraRig(cameraRig);
            }
            p.Interactor.Bind(reader, cameraRig, p.Inventory);
            if (director != null) director.Inventory = p.Inventory;
            if (save != null) save.Bind(controller, clockSource);
            if (ui != null) ui.Bind(director, controller, p.Interactor, p.Inventory, needs, save);
        }
    }
}
