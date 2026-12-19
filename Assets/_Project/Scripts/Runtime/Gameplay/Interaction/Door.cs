using Eclipse.Core;
using UnityEngine;

namespace Eclipse.Gameplay.Interaction
{
    /// <summary>
    /// Otočné dveře. Pivot objektu je pant. Zamčené dveře potřebují předmět (klíč) v inventáři.
    /// </summary>
    public sealed class Door : MonoBehaviour, IInteractable, ISaveable
    {
        [SerializeField] float openAngle = 100f;
        [SerializeField] float speedDegrees = 160f;
        [SerializeField] bool locked;
        [SerializeField] string requiredItemId = "";
        [SerializeField] string lockedMessage = "Zamčeno.";
        [SerializeField] string saveId;

        float _closedYaw, _currentOffset, _targetOffset;

        public bool IsOpen => _targetOffset != 0f;
        public bool IsLocked => locked;
        public string Prompt => locked ? "Zamčeno" : IsOpen ? "Zavřít dveře" : "Otevřít dveře";
        public Vector3 InteractionPoint
        {
            get
            {
                var col = GetComponentInChildren<Collider>();
                return col != null ? col.bounds.center : transform.position;
            }
        }

        public void Configure(bool isLocked, string keyItemId, string id = null)
        {
            locked = isLocked; requiredItemId = keyItemId;
            if (id != null) saveId = id;
        }

        public string SaveId => saveId;
        [System.Serializable] struct State { public bool locked; public float offset; }
        public string CaptureState() => JsonUtility.ToJson(new State { locked = locked, offset = _targetOffset });
        public void RestoreState(string json)
        {
            var s = JsonUtility.FromJson<State>(json);
            locked = s.locked; _targetOffset = s.offset; _currentOffset = s.offset;
            var e = transform.localEulerAngles;
            transform.localEulerAngles = new Vector3(e.x, _closedYaw + _currentOffset, e.z);
        }

        void Awake() => _closedYaw = transform.localEulerAngles.y;

        public bool CanInteract(Interactor who) => true;

        public void Interact(Interactor who)
        {
            if (locked)
            {
                if (!string.IsNullOrEmpty(requiredItemId) && who.Inventory != null && who.Inventory.Data.Has(requiredItemId))
                {
                    locked = false;
                    who.ShowMessage("Odemčeno.");
                }
                else
                {
                    who.ShowMessage(lockedMessage);
                    return;
                }
            }
            // Otevírá se od hráče.
            float side = Vector3.Dot(transform.forward, who.transform.position - transform.position) > 0f ? -1f : 1f;
            _targetOffset = IsOpen ? 0f : openAngle * side;
        }

        void Update()
        {
            if (Mathf.Approximately(_currentOffset, _targetOffset)) return;
            _currentOffset = Mathf.MoveTowards(_currentOffset, _targetOffset, speedDegrees * Time.deltaTime);
            var e = transform.localEulerAngles;
            transform.localEulerAngles = new Vector3(e.x, _closedYaw + _currentOffset, e.z);
        }
    }
}
