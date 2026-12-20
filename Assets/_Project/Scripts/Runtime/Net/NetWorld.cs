using System;
using System.Collections.Generic;
using Eclipse.Core;
using Eclipse.Gameplay.Interaction;
using Eclipse.Narrative;
using Eclipse.Narrative.Voting;
using Eclipse.World;
using Unity.Netcode;
using UnityEngine;

namespace Eclipse.Net
{
    /// <summary>
    /// Sdílený svět (objekt umístěný ve scéně). Server je jediný zapisovatel příznaků příběhu,
    /// stavu interaktivních objektů, času, počasí a hlasování; klienti posílají požadavky.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class NetWorld : NetworkBehaviour
    {
        [SerializeField] NarrativeDirector director;
        [SerializeField] WorldTimeDriver time;
        [SerializeField] WeatherController weather;
        [SerializeField] VoteMode voteMode = VoteMode.Majority;
        [SerializeField] float interactRange = 4f;
        [SerializeField, Range(60f, 180f)] float discussionSeconds = 120f; // GDD 8.4, nastavuje hostitel

        public static NetWorld Instance { get; private set; }

        readonly NetworkVariable<double> _clockHours = new();
        readonly NetworkVariable<int> _weather = new();

        Dictionary<string, ISaveable> _saveables;
        VoteSession _vote;
        GroupVoteRequest _request;
        float _nextClockPush, _nextVotePush;

        public VoteSnapshot CurrentVote { get; private set; }
        public event Action<VoteSnapshot> VoteChanged;
        public NarrativeDirector Director => director;

        public void Configure(NarrativeDirector d, WorldTimeDriver t, WeatherController w)
        {
            director = d; time = t; weather = w;
        }

        [Serializable] struct StateEntry { public string id; public string json; }
        [Serializable] sealed class StateList { public List<StateEntry> items = new(); }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (director == null) director = FindAnyObjectByType<NarrativeDirector>();
            if (time == null) time = FindAnyObjectByType<WorldTimeDriver>();
            if (weather == null) weather = FindAnyObjectByType<WeatherController>();
            Interactor.Router = RouteInteraction;
            GroupVoteHub.IsGroupSession = () => NetworkManager != null && NetworkManager.ConnectedClientsIds.Count > 1;
            GroupVoteHub.Propose = r => StartVoteRpc(JsonUtility.ToJson(r));
            GroupVoteHub.CastHandler = CastVote;
            Party.CountProvider = () => NetworkManager != null ? NetworkManager.ConnectedClientsIds.Count : 1;
            if (IsServer)
            {
                director.Flags.Changed += OnServerFlagChanged;
                director.PartyItemCount = PartyItemCount;
                NetworkManager.OnClientConnectedCallback += OnClientConnected;
                NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
                // streamování buněk: server drží načtené okolí všech hráčů (kolize, logika); klient jen své (kamera)
                Eclipse.World.Streaming.CellStreamer.TargetsProvider = CollectPlayerPositions;
            }
            else
            {
                director.SetRemote(ForwardEffect);
            }
        }

        void CollectPlayerPositions(List<Vector3> into)
        {
            if (Camera.main != null) into.Add(Camera.main.transform.position);
            if (NetworkManager == null) return;
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (client.PlayerObject != null) into.Add(client.PlayerObject.transform.position);
        }

                public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
            Interactor.Router = null;
            GroupVoteHub.IsGroupSession = null;
            GroupVoteHub.Propose = null;
            GroupVoteHub.CastHandler = null;
            Party.CountProvider = null;
            Eclipse.World.Streaming.CellStreamer.TargetsProvider = null;
            if (director != null)
            {
                director.Flags.Changed -= OnServerFlagChanged;
                director.PartyItemCount = null;
                director.SetRemote(null);
            }
            if (NetworkManager != null)
            {
                NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            }
        }

        Dictionary<string, ISaveable> Saveables
        {
            get
            {
                if (_saveables != null) return _saveables;
                _saveables = new Dictionary<string, ISaveable>();
                foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
                {
                    if (mb is not ISaveable s || string.IsNullOrEmpty(s.SaveId)) continue;
                    if (s.SaveId.StartsWith("player.", StringComparison.Ordinal) || s.SaveId == director.SaveId) continue;
                    _saveables.TryAdd(s.SaveId, s);
                }
                return _saveables;
            }
        }

        // ---------------- příznaky příběhu ----------------
        void OnServerFlagChanged(string key)
        {
            if (!IsSpawned) return;
            if (key == null) { FlagsSnapshotRpc(JsonUtility.ToJson(director.Flags.Capture())); return; }
            string v = director.Flags.Get(key);
            FlagRpc(key, v ?? string.Empty, v == null);
        }

        [Rpc(SendTo.NotServer)]
        void FlagRpc(string key, string value, bool removed)
        {
            if (removed) director.Flags.Remove(key);
            else director.Flags.Set(key, value);
        }

        [Rpc(SendTo.NotServer)]
        void FlagsSnapshotRpc(string json) => director.Flags.Restore(JsonUtility.FromJson<WorldFlags.Snapshot>(json));

        bool ForwardEffect(Effect e)
        {
            EffectRpc(e.op ?? "set", e.key ?? string.Empty, e.value ?? string.Empty, e.value == null);
            return true;
        }

        [Rpc(SendTo.Server)]
        void EffectRpc(string op, string key, string value, bool valueNull, RpcParams rpc = default)
        {
            var player = NetPlayer.Of(rpc.Receive.SenderClientId);
            if (player == null || string.IsNullOrEmpty(key)) return;
            var ctx = new PlayerNarrativeContext(director, player);
            NarrativeLogic.Apply(new Effect { op = op, key = key, value = valueNull ? null : value }, ctx);
            director.Evaluate();
            player.PushInventory();
        }

        int PartyItemCount(string itemId)
        {
            int n = 0;
            foreach (var p in NetPlayer.All) n += p.Inventory.Data.Count(itemId);
            return n;
        }

        // ---------------- interaktivní objekty ----------------
        bool RouteInteraction(Interactor who, IInteractable it)
        {
            if (it is not ISaveable s || !Saveables.ContainsKey(s.SaveId)) return false; // lokální (dialog, cestování, dokument)
            if (IsServer)
            {
                it.Interact(who);
                StateRpc(s.SaveId, s.CaptureState());
                return true;
            }
            InteractRpc(s.SaveId);
            return true;
        }

        [Rpc(SendTo.Server)]
        void InteractRpc(string saveId, RpcParams rpc = default)
        {
            var player = NetPlayer.Of(rpc.Receive.SenderClientId);
            if (player == null || !Saveables.TryGetValue(saveId, out var s) || s is not IInteractable it) return;
            if (Vector3.Distance(it.InteractionPoint, player.transform.position) > interactRange) return;
            if (!it.CanInteract(player.Interactor)) return;
            it.Interact(player.Interactor);
            StateRpc(saveId, s.CaptureState());
            player.PushInventory();
            director.Evaluate();
        }

        [Rpc(SendTo.NotServer)]
        void StateRpc(string saveId, string json)
        {
            if (Saveables.TryGetValue(saveId, out var s)) s.RestoreState(json);
        }

        /// <summary>Server: pošle všem úplný stav (po načtení uložené hry).</summary>
        public void BroadcastAll()
        {
            if (!IsServer || !IsSpawned) return;
            FlagsSnapshotRpc(JsonUtility.ToJson(director.Flags.Capture()));
            foreach (var kv in Saveables) StateRpc(kv.Key, kv.Value.CaptureState());
            foreach (var p in NetPlayer.All) p.PushInventory();
        }

        // ---------------- pozdní připojení ----------------
        void OnClientConnected(ulong clientId)
        {
            if (clientId == NetworkManager.LocalClientId) return;
            var list = new StateList();
            foreach (var kv in Saveables) list.items.Add(new StateEntry { id = kv.Key, json = kv.Value.CaptureState() });
            JoinSyncRpc(JsonUtility.ToJson(director.Flags.Capture()), JsonUtility.ToJson(list),
                        RpcTarget.Single(clientId, RpcTargetUse.Temp));
            if (_vote != null && _vote.Outcome == VoteOutcome.Pending) PushVote();
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (_vote != null && _vote.Outcome == VoteOutcome.Pending) { _vote.RemoveVoter(clientId); PushVote(); }
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void JoinSyncRpc(string flagsJson, string statesJson, RpcParams rpc)
        {
            director.Flags.Restore(JsonUtility.FromJson<WorldFlags.Snapshot>(flagsJson));
            var list = JsonUtility.FromJson<StateList>(statesJson);
            foreach (var e in list.items)
                if (Saveables.TryGetValue(e.id, out var s)) s.RestoreState(e.json);
        }

        // ---------------- čas a počasí ----------------
        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer)
            {
                if (Time.unscaledTime >= _nextClockPush)
                {
                    _nextClockPush = Time.unscaledTime + 2f;
                    if (time != null) _clockHours.Value = time.Clock.TotalHours;
                    if (weather != null) _weather.Value = (int)weather.Target;
                }
                if (_vote != null && _vote.Outcome == VoteOutcome.Pending)
                {
                    _vote.Tick(Time.deltaTime);
                    if (_vote != null && _vote.Outcome == VoteOutcome.Pending && Time.unscaledTime >= _nextVotePush)
                    {
                        _nextVotePush = Time.unscaledTime + 1f;
                        PushVote();
                    }
                }
                return;
            }
            if (time != null && _clockHours.Value > 0 && Math.Abs(time.Clock.TotalHours - _clockHours.Value) > 0.1)
            {
                int day = (int)Math.Floor(_clockHours.Value / 24.0);
                time.SetTime(day, (float)(_clockHours.Value - day * 24.0));
            }
            if (weather != null && (int)weather.Target != _weather.Value) weather.SetWeather((WeatherType)_weather.Value);
        }

        // ---------------- hlasování (GDD 8.4) ----------------
        /// <summary>Hlasování bez dialogu (testy, ladění): možnosti bez efektů, výsledek jen v příznaku vote.&lt;id&gt;.</summary>
        public void RequestVote(string voteId, string[] options, float seconds)
        {
            var r = new GroupVoteRequest { voteId = voteId, prompt = new LocText { cs = voteId, en = voteId } };
            foreach (var o in options) r.options.Add(new GroupVoteOption { id = o, label = new LocText { cs = o, en = o } });
            StartVoteRpc(JsonUtility.ToJson(r), seconds);
        }

        public void CastVote(string option) => CastVoteRpc(option);

        [Rpc(SendTo.Server)]
        void StartVoteRpc(string requestJson, float seconds = -1f, RpcParams rpc = default)
        {
            if (_vote != null && _vote.Outcome == VoteOutcome.Pending) return;
            var r = JsonUtility.FromJson<GroupVoteRequest>(requestJson);
            if (r == null || string.IsNullOrEmpty(r.voteId) || r.options.Count < 2) return;
            if (director.Flags.Has("vote." + r.voteId)) return; // o této volbě už skupina rozhodla
            var ids = new List<string>();
            foreach (var o in r.options) ids.Add(o.id);
            _request = r;
            _vote = new VoteSession(r.voteId, ids, NetworkManager.ConnectedClientsIds, NetworkManager.LocalClientId,
                                    seconds > 0f ? seconds : discussionSeconds, voteMode);
            _vote.Completed += OnVoteCompleted;
            if (!string.IsNullOrEmpty(r.initiatorChoice)) _vote.Vote(rpc.Receive.SenderClientId, r.initiatorChoice);
            if (_vote.Outcome == VoteOutcome.Pending) PushVote();
        }

        [Rpc(SendTo.Server)]
        void CastVoteRpc(string option, RpcParams rpc = default)
        {
            if (_vote != null && _vote.Vote(rpc.Receive.SenderClientId, option) && _vote.Outcome == VoteOutcome.Pending) PushVote();
        }

        void OnVoteCompleted(VoteSession v)
        {
            if (v.Outcome == VoteOutcome.Decided)
            {
                foreach (var o in _request.options)
                    if (o.id == v.WinningOption) NarrativeLogic.ApplyAll(o.effects, director);
                director.Flags.Set("vote." + v.Id, v.WinningOption);
                // GDD 8.4 bod 5: kdo hlasoval jinak, má záznam v osobním deníku.
                foreach (ulong id in v.Dissenters) director.Flags.Set($"journal.vote.{v.Id}.{id}", v.VoteOf(id));
                director.Evaluate();
            }
            PushVote();
        }

        void PushVote() => VoteRpc(JsonUtility.ToJson(_vote.Capture()), JsonUtility.ToJson(_request));

        [Rpc(SendTo.Everyone)]
        void VoteRpc(string snapshotJson, string requestJson)
        {
            CurrentVote = JsonUtility.FromJson<VoteSnapshot>(snapshotJson);
            GroupVoteHub.Publish(CurrentVote, JsonUtility.FromJson<GroupVoteRequest>(requestJson));
            VoteChanged?.Invoke(CurrentVote);
        }
    }
}
