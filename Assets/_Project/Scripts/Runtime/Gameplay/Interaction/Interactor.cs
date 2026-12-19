using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.Gameplay.Interaction
{
    /// <summary>
    /// Hledá interaktivní objekty před kamerou a na stisk interakce je použije.
    /// Fáze 4: místo přímého volání Interact() pošle záměr na server, který ho ověří.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class Interactor : MonoBehaviour
    {
        [SerializeField] PlayerInputReader input;
        [SerializeField] PlayerCameraRig cameraRig;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] float maxDistance = 2.2f;
        [SerializeField] float maxAngle = 30f;
        [SerializeField] LayerMask mask = ~0;

        readonly Collider[] _hits = new Collider[32];
        readonly List<IInteractable> _candidates = new();
        readonly List<Vector3> _points = new();

        public IInteractable Current { get; private set; }
        public PlayerInventory Inventory => inventory;
        public event System.Action<string> Message;

        /// <summary>Síťová vrstva: vrátí true, pokud interakci převzala (např. poslala na server).</summary>
        public static System.Func<Interactor, IInteractable, bool> Router;

        public void Bind(PlayerInputReader reader, PlayerCameraRig rig, PlayerInventory inv)
        {
            input = reader;
            cameraRig = rig;
            inventory = inv;
        }

        public void ShowMessage(string text) => Message?.Invoke(text);

        void Update()
        {
            Current = FindBest();
            if (Current != null && input != null && input.InteractPressed && Current.CanInteract(this))
            {
                if (Router == null || !Router(this, Current)) Current.Interact(this);
            }
        }

        IInteractable FindBest()
        {
            Transform view = cameraRig != null && cameraRig.Camera != null ? cameraRig.Camera.transform : transform;
            // V 3. osobě měříme vzdálenost od postavy, ne od kamery za zády.
            Vector3 origin = cameraRig != null && !cameraRig.IsFirstPerson
                ? transform.position + Vector3.up * 1.5f
                : view.position;
            Vector3 forward = view.forward;

            int n = Physics.OverlapSphereNonAlloc(origin, maxDistance, _hits, mask, QueryTriggerInteraction.Collide);
            _candidates.Clear();
            _points.Clear();
            for (int i = 0; i < n; i++)
            {
                var it = _hits[i].GetComponentInParent<IInteractable>();
                if (it == null || _candidates.Contains(it)) continue;
                if (!HasLineOfSight(origin, it, _hits[i])) continue;
                _candidates.Add(it);
                _points.Add(it.InteractionPoint);
            }
            int best = InteractionSelector.SelectBest(_points, origin, forward, maxDistance, maxAngle);
            return best >= 0 ? _candidates[best] : null;
        }

        bool HasLineOfSight(Vector3 origin, IInteractable it, Collider own)
        {
            Vector3 to = it.InteractionPoint - origin;
            if (!Physics.Raycast(origin, to.normalized, out RaycastHit hit, to.magnitude, mask, QueryTriggerInteraction.Ignore))
                return true;
            if (hit.collider == own) return true;
            if (hit.transform.IsChildOf(transform)) return true;
            var hitIt = hit.collider.GetComponentInParent<IInteractable>();
            return ReferenceEquals(hitIt, it);
        }
    }
}
