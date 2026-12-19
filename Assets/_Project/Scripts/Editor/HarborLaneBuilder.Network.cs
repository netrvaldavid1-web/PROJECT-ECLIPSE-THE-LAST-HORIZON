using System.IO;
using System.Reflection;
using Eclipse.Gameplay;
using Eclipse.Narrative;
using Eclipse.Net;
using Eclipse.Save;
using Eclipse.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    // Fáze 4: hráč se stává síťovým prefabem, ve scéně zůstane kamera, spawn bod, NetworkManager a sdílený svět.
    public static partial class HarborLaneBuilder
    {
        const string NetPrefabDir = "Assets/_Project/Prefabs/Net/";

        static void BuildNetwork(GameObject player, NarrativeDirector director, GameObject world)
        {
            Directory.CreateDirectory(NetPrefabDir);

            var spawn = new GameObject("PlayerSpawn").transform;
            spawn.SetPositionAndRotation(player.transform.position, player.transform.rotation);

            player.AddComponent<NetworkObject>();
            var nt = player.AddComponent<NetworkTransform>();
            nt.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
            nt.SyncRotAngleX = nt.SyncRotAngleZ = false;
            player.AddComponent<NetPlayer>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(player, NetPrefabDir + "NetPlayer.prefab");
            Object.DestroyImmediate(player);

            var save = Object.FindAnyObjectByType<SaveService>();
            var ui = Object.FindAnyObjectByType<Eclipse.UI.GameUI>();
            var rig = Object.FindAnyObjectByType<PlayerCameraRig>();
            var time = world.GetComponent<WorldTimeDriver>();
            if (ui != null) ui.SetSceneRefs(director, null, null, save);

            var net = new GameObject("Network");
            var nm = net.AddComponent<NetworkManager>();
            var transport = net.AddComponent<UnityTransport>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = prefab,
                ConnectionApproval = true,
                EnableSceneManagement = false, // jedna scéna načtená u všech; objekty ve scéně se párují přes hash
            };
            transport.MaxPayloadSize = 64 * 1024;
            // Sdílený svět je prefab spawnovaný serverem (bez správy scén se objekty ve scéně párují jako prefaby).
            var shared = new GameObject("NetWorld");
            shared.AddComponent<NetworkObject>();
            shared.AddComponent<NetWorld>();
            var worldPrefab = PrefabUtility.SaveAsPrefabAsset(shared, NetPrefabDir + "NetWorld.prefab").GetComponent<NetworkObject>();
            Object.DestroyImmediate(shared);
            net.AddComponent<NetBootstrap>().Configure(spawn, director, save, ui, rig, time, worldPrefab);
        }

        /// <summary>Po uložení scény vygeneruje hash objektů umístěných ve scéně (neuložená scéna ho nemá).</summary>
        static void RefreshSceneNetworkObjects()
        {
            var validate = typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var no in Object.FindObjectsByType<NetworkObject>(FindObjectsInactive.Include))
            {
                validate?.Invoke(no, null);
                EditorUtility.SetDirty(no);
            }
        }
    }
}
