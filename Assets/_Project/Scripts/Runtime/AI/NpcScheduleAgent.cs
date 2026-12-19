using System;
using System.Collections.Generic;
using Eclipse.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.AI
{
    /// <summary>
    /// NPC, které podle herního času chodí mezi místy svého denního režimu (NavMesh).
    /// Na místě se lehce pohybuje v okolí (bloumá), aby nepůsobilo staticky.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class NpcScheduleAgent : MonoBehaviour
    {
        [Serializable]
        public struct Place
        {
            public string id;
            public Transform point;
            public float wanderRadius;
        }

        [SerializeField] string displayName = "Obyvatel";
        [SerializeField] MonoBehaviour clockSource; // musí implementovat IGameClockProvider
        [SerializeField] List<ScheduleEntry> entries = new();
        [SerializeField] List<Place> places = new();
        [SerializeField] float repathSeconds = 6f;

        NavMeshAgent _agent;
        NpcSchedule _schedule;
        IGameClockProvider _clock;
        string _currentPlace;
        float _nextRepath;

        public string DisplayName => displayName;
        public string CurrentActivity { get; private set; }
        public string CurrentPlace => _currentPlace;

        public void Configure(string name, IGameClockProvider clock, IEnumerable<ScheduleEntry> schedule, IEnumerable<Place> placeList)
        {
            displayName = name;
            clockSource = clock as MonoBehaviour;
            _clock = clock;
            entries = new List<ScheduleEntry>(schedule);
            places = new List<Place>(placeList);
            _schedule = null;
        }

        void Awake() => _agent = GetComponent<NavMeshAgent>();

        void Update()
        {
            _clock ??= clockSource as IGameClockProvider;
            if (_clock?.Clock == null || entries.Count == 0 || !_agent.isOnNavMesh) return;
            _schedule ??= new NpcSchedule(entries);

            var e = _schedule.At(_clock.Clock.HourOfDay);
            CurrentActivity = e.activity;
            bool placeChanged = e.placeId != _currentPlace;
            if (!placeChanged && Time.time < _nextRepath) return;
            if (!placeChanged && _agent.pathPending) return;
            if (!placeChanged && _agent.remainingDistance > _agent.stoppingDistance + 0.2f) return;

            _currentPlace = e.placeId;
            _nextRepath = Time.time + repathSeconds * UnityEngine.Random.Range(0.7f, 1.4f);
            var place = places.Find(p => p.id == e.placeId);
            if (place.point == null) return;
            Vector3 dest = place.point.position;
            if (!placeChanged && place.wanderRadius > 0f)
            {
                Vector2 r = UnityEngine.Random.insideUnitCircle * place.wanderRadius;
                dest += new Vector3(r.x, 0f, r.y);
            }
            if (NavMesh.SamplePosition(dest, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                _agent.SetDestination(hit.position);
        }
    }
}
