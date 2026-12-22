using System.Collections.Generic;
using System.IO;
using Eclipse.Narrative;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    public static partial class HarborLaneBuilder
    {
        /// <summary>
        /// Kde poznámky visí: výchozí bod na chodníku a směr ke zdi. Přesné místo najde paprsek,
        /// takže poznámka sedí na zdi i po změně zástavby; když místo nenajde, stavba skončí chybou.
        /// </summary>
        static readonly (string id, Vector3 from, Vector3 dir)[] NoteSpots =
        {
            ("harbor_01", new Vector3(-35.6f, 0, -30f), Vector3.left),     // Marta – dům v ulici k přístavu
            ("harbor_02", new Vector3(18f, 0, -64.4f), Vector3.forward),   // Nils – krám na Harbor Lane
            ("harbor_03", new Vector3(1.5f, 0, -80.5f), Vector3.right),    // Liv – sklad u mola (přívoz)
            ("harbor_04", new Vector3(-63f, 0, -86f), Vector3.left),       // Oskar – noha jeřábu
            ("harbor_05", new Vector3(0f, 0, 5.6f), Vector3.forward),      // Alva – pekárna
            ("harbor_06", new Vector3(45.6f, 0, 30f), Vector3.right),      // Jan – vchod činžáku
            ("harbor_07", new Vector3(-60f, 0, -5.6f), Vector3.back),      // Runa – výloha
            ("harbor_08", new Vector3(-24.4f, 0, 40f), Vector3.right),     // Anton – vrata domu
            ("harbor_09", new Vector3(3f, 0, 5.6f), Vector3.forward),      // Sára – vedle Alvina vzkazu
            ("harbor_10", new Vector3(-46f, 0, -80.5f), Vector3.left),     // Bo – sklad u kotviště
            ("harbor_11", new Vector3(34.4f, 0, -30f), Vector3.left),      // Maja – prádelna
            ("harbor_12", new Vector3(62f, 0, -64.4f), Vector3.forward),   // Erik – hospoda
        };

        static readonly Dictionary<string, Pose> NotePoses = new();

        /// <summary>Najde místa na zdech. Volat před sloučením meshů – potom už nejde poznat, co ze zdi vystupuje.</summary>
        static void FindNotePoses()
        {
            NotePoses.Clear();
            Physics.SyncTransforms();
            var renderers = _root.GetComponentsInChildren<MeshRenderer>();
            foreach (var (id, from, dir) in NoteSpots)
            {
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                bool found = false;
                for (int step = 0; step < 17 && !found; step++) // 0, +0,75, -0,75, +1,5 … ±6 m podél zdi
                {
                    float shift = (step + 1) / 2 * .75f * (step % 2 == 0 ? -1f : 1f);
                    Vector3 eye = from + side * shift + Vector3.up * 1.6f;
                    if (Physics.CheckSphere(eye, .3f) || !Physics.Raycast(eye, dir, out var hit, 8f)) continue;
                    if (Vector3.Dot(hit.normal, -dir) < .99f || !IsNoteWall(hit.collider.transform)) continue;

                    // čelo toho, co ze zdi vystupuje (výloha, lišta), aby papír nezůstal schovaný za ním
                    float front = 0f;
                    var probe = new Bounds(hit.point, new Vector3(.26f, .34f, .26f));
                    foreach (var r in renderers)
                    {
                        var b = r.bounds;
                        if (!b.Intersects(probe)) continue;
                        float reach = Vector3.Dot(b.center - hit.point, -dir) + Mathf.Abs(Vector3.Dot(b.extents, dir));
                        if (reach < .6f) front = Mathf.Max(front, reach);
                    }
                    Vector3 stand = hit.point - dir * (front + .75f);
                    if (Physics.CheckBox(stand, new Vector3(.3f, .7f, .3f))) continue; // před poznámkou musí jít stát
                    NotePoses[id] = new Pose(hit.point - dir * (front + .012f), Quaternion.LookRotation(dir));
                    found = true;
                }
                if (!found) throw new System.InvalidOperationException("Pro poznámku " + id + " není u " + from + " volná zeď.");
            }
        }

        static bool IsNoteWall(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.name == "Buildings" || t.name == "Warehouse" || t.name == "Crane") return true;
            return false;
        }

        static void BuildNotes(Transform root, NarrativeDirector director)
        {
            var paper = Mat("NotePaper", Color.white, .05f, NoteTexture());
            var g = new GameObject("HarborNotes").transform; g.SetParent(root);
            int i = 0;
            foreach (var note in NoteTable.Shared.All)
            {
                if (!NotePoses.TryGetValue(note.Id, out var pose)) throw new System.InvalidOperationException("Poznámka " + note.Id + " nemá místo ve světě.");
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "Doc_" + note.Id;
                go.transform.SetParent(g);
                go.transform.SetPositionAndRotation(pose.position, pose.rotation * Quaternion.Euler(0, 0, i * 37 % 9 - 4));
                go.transform.localScale = new Vector3(.24f, .32f, 1f);
                go.GetComponent<MeshRenderer>().sharedMaterial = paper;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, .02f);
                go.AddComponent<DocumentPickup>().Configure(director, note.Id, note.TitleCs, note.TitleEn);
                i++;
            }
        }

        /// <summary>Papír s náznakem rukopisu; čitelný text je v tabletu.</summary>
        static Texture2D NoteTexture()
        {
            string path = TexDir + "/NotePaper.png";
            const int w = 192, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var rng = new System.Random(12);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float edge = Mathf.Min(Mathf.Min(x, w - x), Mathf.Min(y, h - y)) < 4 ? .88f : 1f;
                px[y * w + x] = new Color(.87f, .84f, .75f) * edge * (.97f + (float)rng.NextDouble() * .05f);
            }
            var ink = new Color(.13f, .16f, .3f);
            for (int line = 0; line < 9; line++)
            {
                float y0 = h - 36 - line * 22;
                int end = line == 8 ? 80 : w - 22 - rng.Next(26);
                float phase = (float)rng.NextDouble() * 6f;
                for (float x = 18; x < end; x += .25f)
                {
                    if (Mathf.PerlinNoise(x * .06f, line * 7.3f) < .3f) continue; // mezery mezi slovy
                    int y = Mathf.RoundToInt(y0 + Mathf.Sin(x * .9f + phase) * 3.2f * Mathf.PerlinNoise(x * .17f, line + 40f) + Mathf.Sin(x * .31f) * 1.5f);
                    px[y * w + (int)x] = ink; px[(y + 1) * w + (int)x] = ink;
                }
            }
            tex.SetPixels(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
