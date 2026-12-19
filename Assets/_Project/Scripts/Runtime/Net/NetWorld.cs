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

        public static NetWorld Instance { get; private set; }

        readonly NetworkVariable<double> _clockHours = new();
        readonly NetworkVariable<int> _weather = new();

        Dictionary<string, ISaveable> _saveables;
        VoteSession _vote;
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
            if (IsServer)
            {
                director.Flags.Changed += OnServerFlagChanged;
                director.PartyItemCount = PartyItemCount;
                NetworkManager.OnClientConnectedCallback += OnClientConnected;
                NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
            }
            else
            {
                director.SetRemote(ForwardEffect);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
            Interactor.Router = null;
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
        /// <summary>Kdokoli požádá o skupinové hlasování; server ho spustí, pokud žádné neběží.</summary>
        public void RequestVote(string voteId, string[] options, float discussionSeconds)
            => StartVoteRpc(voteId, string.Join("|", options), discussionSeconds);

        public void CastVote(string option) => CastVoteRpc(option);

        [Rpc(SendTo.Server)]
        void StartVoteRpc(string voteId, string optionsJoined, float seconds)
        {
            if (_vote != null && _vote.Outcome == VoteOutcome.Pending) return;
            if (director.Flags.Has("vote." + voteId)) return; // o této volbě už skupina rozhodla
            _vote = new VoteSession(voteId, optionsJoined.Split('|'), NetworkManager.ConnectedClientsIds,
                                    NetworkManager.LocalClientId, seconds, voteMode);
            _vote.Completed += OnVoteCompleted;
            PushVote();
        }

        [Rpc(SendTo.Server)]
        void CastVoteRpc(string option, RpcParams rpc = default)
        {
            if (_vote != null && _vote.Vote(rpc.Receive.SenderClientId, option)) PushVote();
        }

        void OnVoteCompleted(VoteSession v)
        {
            if (v.Outcome == VoteOutcome.Decided)
            {
                director.Flags.Set("vote." + v.Id, v.WinningOption);
                // GDD 8.4 bod 5: kdo hlasoval jinak, má záznam v osobním deníku.
                foreach (ulong id in v.Dissenters) director.Flags.Set($"journal.vote.{v.Id}.{id}", v.VoteOf(id));
                director.Evaluate();
            }
            PushVote();
        }

        void PushVote() => VoteRpc(JsonUtility.ToJson(_vote.Capture()));

        [Rpc(SendTo.Everyone)]
        void VoteRpc(string json)
        {
            CurrentVote = JsonUtility.FromJson<VoteSnapshot>(json);
            VoteChanged?.Invoke(CurrentVote);
        }
    }
}
