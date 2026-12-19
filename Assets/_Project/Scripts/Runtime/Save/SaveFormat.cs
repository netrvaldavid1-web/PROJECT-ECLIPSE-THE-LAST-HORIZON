using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace Eclipse.Save
{
    /// <summary>Obsah uložené hry (TDD kap. 8). Verzovaný; starší verze se migrují.</summary>
    [Serializable]
    public sealed class SaveGame
    {
        public const int CurrentVersion = 1;

        public int schemaVersion = CurrentVersion;
        public string savedAtUtc;
        public string sceneName;
        public double clockTotalHours;
        public Vector3 playerPosition;
        public float playerYaw;
        public List<SaveEntry> entries = new();

        public string Get(string id) => entries.Find(e => e.id == id)?.json;
    }

    [Serializable]
    public sealed class SaveEntry
    {
        public string id;
        public string json;
    }

    /// <summary>Obálka souboru: obsah + kontrolní součet (odhalí poškození souboru; nejde o ochranu proti cheatům –
    /// sólo offline není soutěžní, online postavy drží server, viz 08 Multiplayer kap. 9).</summary>
    [Serializable]
    sealed class SaveEnvelope
    {
        public int format = 1;
        public string payload;
        public string sha256;
    }

    public enum LoadError { None, Missing, Corrupted, ChecksumMismatch, TooNew }

    public static class SaveSerializer
    {
        public static string Serialize(SaveGame game)
        {
            if (game == null) throw new ArgumentNullException(nameof(game));
            string payload = JsonUtility.ToJson(game);
            return JsonUtility.ToJson(new SaveEnvelope { payload = payload, sha256 = Hash(payload) }, true);
        }

        public static LoadError TryDeserialize(string text, out SaveGame game)
        {
            game = null;
            if (string.IsNullOrWhiteSpace(text)) return LoadError.Missing;
            SaveEnvelope env;
            try { env = JsonUtility.FromJson<SaveEnvelope>(text); }
            catch (ArgumentException) { return LoadError.Corrupted; }
            if (env == null || string.IsNullOrEmpty(env.payload)) return LoadError.Corrupted;
            if (Hash(env.payload) != env.sha256) return LoadError.ChecksumMismatch;
            try { game = JsonUtility.FromJson<SaveGame>(env.payload); }
            catch (ArgumentException) { return LoadError.Corrupted; }
            if (game == null) return LoadError.Corrupted;
            if (game.schemaVersion > SaveGame.CurrentVersion) { game = null; return LoadError.TooNew; }
            SaveMigrations.Upgrade(game);
            return LoadError.None;
        }

        static string Hash(string s)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(s));
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (var b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }

    /// <summary>Migrace starších uložení na aktuální verzi. Každá nová verze přidá krok a test.</summary>
    public static class SaveMigrations
    {
        public static void Upgrade(SaveGame game)
        {
            // v0 (bez verze, prototyp) → v1: chyběl seznam entries.
            if (game.schemaVersion < 1)
            {
                game.entries ??= new List<SaveEntry>();
                game.schemaVersion = 1;
            }
        }
    }
}
