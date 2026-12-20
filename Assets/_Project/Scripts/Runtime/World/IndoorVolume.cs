using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.World
{
    /// <summary>
    /// Objem „uvnitř“ (úkryt, interiér, tunel). Počasí se uvnitř neprojevuje: déšť a jeho zvuk zmizí,
    /// když je sledovaný cíl (kamera) v některém objemu. Objem je osově zarovnaný kvádr v prostoru objektu
    /// (center/size), takže ho lze testovat bez fyziky a funguje stejně na serveru i klientovi.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    [ExecuteAlways]
    public sealed partial class IndoorVolume : MonoBehaviour
    {
        static readonly List<IndoorVolume> Active = new();

        [SerializeField] Vector3 center;
        [SerializeField] Vector3 size = new(10f, 4f, 10f);

        public Vector3 Center { get => center; set => center = value; }
        public Vector3 Size { get => size; set => size = value; }

        void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        void OnDisable() => Active.Remove(this);

        /// <summary>Je bod (ve světových souřadnicích) uvnitř tohoto objemu?</summary>
        public bool ContainsPoint(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world) - center;
            var h = size * 0.5f;
            return Mathf.Abs(local.x) <= h.x && Mathf.Abs(local.y) <= h.y && Mathf.Abs(local.z) <= h.z;
        }

        /// <summary>Je bod uvnitř kteréhokoli aktivního objemu?</summary>
        public static bool IsIndoors(Vector3 world)
        {
            for (int i = 0; i < Active.Count; i++)
                if (Active[i] != null && Active[i].ContainsPoint(world)) return true;
            return false;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.35f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(center, size);
        }
    }
}
