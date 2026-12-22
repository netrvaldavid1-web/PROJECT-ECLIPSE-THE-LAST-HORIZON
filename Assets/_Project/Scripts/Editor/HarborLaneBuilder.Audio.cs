// Prostorové zvuky scény (klipy z Eclipse_Inbox, syntetické prototypy).
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    public static partial class HarborLaneBuilder
    {
        const string InboxAudioDir = "Assets/_Project/Audio/Inbox";

        static AudioSource AddLoop(GameObject host, string clip, float volume, float minDistance, float maxDistance)
        {
            string path = $"{InboxAudioDir}/{clip}.wav";
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (host == null || importer == null) { Debug.LogError($"Smyčka {clip}: chybí zvuk nebo objekt"); return null; }
            var settings = importer.defaultSampleSettings;
            if (settings.loadType != AudioClipLoadType.CompressedInMemory)
            {
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis; settings.quality = 0.6f;
                importer.defaultSampleSettings = settings; importer.SaveAndReimport();
            }
            var a = host.AddComponent<AudioSource>();
            a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            a.loop = true; a.playOnAwake = true; a.volume = volume; a.dopplerLevel = 0f;
            a.spatialBlend = 1f; a.spread = 60f; a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = minDistance; a.maxDistance = maxDistance;
            return a;
        }

        /// <summary>Moře podél nábřeží. Dosah 48 m záměrně nedosáhne do krytu (y = -40).</summary>
        static void BuildAmbience()
        {
            var parent = new GameObject("Ambience").transform; parent.SetParent(_root);
            for (int i = -2; i <= 2; i++)
            {
                var go = new GameObject("Sea_" + (i + 2)); go.transform.SetParent(parent);
                go.transform.position = new Vector3(i * 60f, 1f, -98f);
                AddLoop(go, "Harbour_Dusk", 0.7f, 12f, 48f);
            }
        }
    }
}
