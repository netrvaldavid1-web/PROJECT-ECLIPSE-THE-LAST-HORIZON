using Eclipse.Gameplay;
using Eclipse.Gameplay.Interaction;
using Eclipse.Gameplay.Survival;
using Eclipse.Narrative;
using Eclipse.Save;
using Eclipse.World;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    /// <summary>
    /// Obsah kapitoly 1 (mise 1–3) pro vertical slice: úkryt pod nemocnicí, lékárna U Přístavu, Lena, Mara,
    /// dokumenty a systémy příběhu/ukládání. Data misí jsou v Assets/_Project/Data/Narrative/Chapter1.
    /// PROTOTYP: úkryt je samostatná místnost pod mapou spojená „servisním tunelem“ (přechod) – skutečná
    /// nemocnice na University Hill přijde s regionem Velmont (fáze 6).
    /// </summary>
    public static partial class HarborLaneBuilder
    {
        const string DataDir = "Assets/_Project/Data/Narrative/Chapter1/";
        static readonly Vector3 ShelterCenter = new(-12f, -40f, -67f);

        /// <summary>Kde hráč začíná (v úkrytu, u lůžka).</summary>
        static Vector3 PlayerStart => ShelterCenter + new Vector3(-5.5f, 0.2f, -3.4f);

        static NarrativeDirector BuildChapter1(GameObject player, GameObject world)
        {
            var root = new GameObject("Chapter1").transform;
            var time = world.GetComponent<WorldTimeDriver>();

            // ---- systémy ----
            var sys = new GameObject("NarrativeSystems");
            sys.transform.SetParent(root);
            var director = sys.AddComponent<NarrativeDirector>();
            director.SetQuestFiles(new[]
            {
                AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "Q1_After72Hours.json"),
                AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "Q2_Supplies.json"),
                AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "Q3_CourierTablet.json"),
                AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "Q4_Radio.json"),
            });
            SetRef(director, "inventory", player.GetComponent<PlayerInventory>());
            var save = sys.AddComponent<SaveService>();
            SetRef(save, "player", player.GetComponent<PlayerController>());
            SetRef(save, "clockSource", time);
            var needs = player.AddComponent<PlayerNeeds>();
            SetRef(needs, "clockSource", time);

            var uiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/UI/GameUI.prefab");
            var ui = (GameObject)PrefabUtility.InstantiatePrefab(uiPrefab);
            ui.GetComponent<Eclipse.UI.GameUI>().SetSceneRefs(director, player.GetComponent<PlayerController>(), needs, save);
            Object.DestroyImmediate(player.GetComponent<InteractionHud>()); // nahrazeno UI Toolkit HUD

            BuildShelter(root, director);
            BuildPharmacy(root, director);
            BuildMara(root, director);
            BuildDocuments(root, director);
            BuildNotes(root, director);
            BuildRadio(root, director);
            return director;
        }

        static void BuildShelter(Transform root, NarrativeDirector director)
        {
            var s = new GameObject("Shelter_StAurel").transform; s.SetParent(root);
            var c = ShelterCenter;
            var concrete = Mat("ShelterConcrete", new Color(0.42f, 0.42f, 0.4f), 0.1f);
            var floorM = Mat("ShelterFloor", new Color(0.3f, 0.3f, 0.29f), 0.15f);
            var cloth = Mat("Cot", new Color(0.36f, 0.42f, 0.36f), 0.05f);
            var crateMat = Mats["Crate"];
            const float w = 16f, d = 10f, h = 3.2f, t = 0.3f;
            Box("Floor", c + new Vector3(0, -0.15f, 0), new Vector3(w, 0.3f, d), floorM, s);
            Box("Ceiling", c + new Vector3(0, h + 0.15f, 0), new Vector3(w, 0.3f, d), concrete, s);
            Box("Wall_N", c + new Vector3(0, h / 2, d / 2 + t / 2), new Vector3(w, h, t), concrete, s);
            Box("Wall_S", c + new Vector3(0, h / 2, -d / 2 - t / 2), new Vector3(w, h, t), concrete, s);
            Box("Wall_W", c + new Vector3(-w / 2 - t / 2, h / 2, 0), new Vector3(t, h, d), concrete, s);
            Box("Wall_E", c + new Vector3(w / 2 + t / 2, h / 2, 0), new Vector3(t, h, d), concrete, s);
            // zóna „uvnitř“: v úkrytu neprší (fáze 5)
            var indoor = new GameObject("Indoor_Shelter").AddComponent<Eclipse.World.IndoorVolume>();
            indoor.transform.SetParent(s, false);
            indoor.transform.position = c + new Vector3(0, h / 2, 0);
            indoor.Size = new Vector3(w + 1f, h + 1f, d + 1f);
            // lůžka podél stěn, bedny se zásobami, stůl triáže
            for (int i = 0; i < 5; i++)
            {
                Box("Cot", c + new Vector3(-6.5f + i * 2.6f, 0.25f, 3.6f), new Vector3(0.9f, 0.5f, 2f), cloth, s);
                if (i < 3) Box("Cot", c + new Vector3(-6.5f + i * 2.6f, 0.25f, -3.6f), new Vector3(0.9f, 0.5f, 2f), cloth, s);
            }
            Box("TriageTable", c + new Vector3(1.5f, 0.45f, 0f), new Vector3(2.2f, 0.9f, 1f), Mats["Wood"], s);
            Box("SupplyCrates", c + new Vector3(6.6f, 0.5f, 3.8f), new Vector3(1.6f, 1f, 1.2f), crateMat, s);
            var generator = InboxAssets.Place("PetrolGenerator", s, c + new Vector3(6.4f, 0f, -3.8f), 180f, StaticFlags);
            AddLoop(generator, "Generator_Loop", 0.3f, 1.2f, 14f);
            InboxAssets.Place("FuelCan_20L", s, c + new Vector3(7.2f, 0f, -3.9f), 25f, StaticFlags);
            InboxAssets.Place("FuelCan_20L", s, c + new Vector3(7.25f, 0f, -3.55f), 80f, StaticFlags);
            foreach (var lp in new[] { new Vector3(-4f, 2.6f, 0f), new Vector3(3.5f, 2.6f, 0f) })
            {
                var l = new GameObject("Shelter_Lamp").AddComponent<Light>();
                l.transform.SetParent(s); l.transform.position = c + lp;
                l.type = LightType.Point; l.range = 9f; l.intensity = 2.2f; l.color = new Color(1f, 0.8f, 0.6f);
                l.shadows = LightShadows.Soft;
            }

            // Lena u triážního stolu
            var lena = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            lena.name = "NPC_Lena";
            lena.transform.SetParent(s);
            lena.transform.SetPositionAndRotation(c + new Vector3(1.5f, 1f, -1.1f), Quaternion.Euler(0, 270f, 0));
            lena.GetComponent<MeshRenderer>().sharedMaterial = Mat("NPC_Lena", new Color(0.62f, 0.72f, 0.74f), 0.3f);
            var lenaSpeaker = lena.AddComponent<DialogueSpeaker>();
            lenaSpeaker.Configure(AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "D_Lena.json"), director, "Mluvit s", "Talk to");
            lenaSpeaker.SetVoiceLines(new[]
            {
                new DialogueSpeaker.VoiceLine { nodeId = "wake", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/VO/Prototype/cs/lena_wake.mp3") },
            });

            // servisní tunel: dveře na východní stěně ↔ poklop na chodníku Harbor Lane
            var tunnelDoor = Box("ServiceTunnel_Door", c + new Vector3(w / 2 - 0.05f, 1.1f, 0f), new Vector3(0.1f, 2.2f, 1.3f), Mats["Door"], s);
            var hatch = Box("ServiceTunnel_Hatch", new Vector3(-14f, 0.18f, -76.6f), new Vector3(1.3f, 0.06f, 1.3f), Mat("Hatch", new Color(0.2f, 0.21f, 0.2f), 0.5f, null, 0.7f), s, false);
            hatch.AddComponent<BoxCollider>().size = new Vector3(1f, 8f, 1f); // klikací objem (tenký poklop by se špatně mířil)
            hatch.GetComponent<BoxCollider>().isTrigger = true;
            var toSurface = Marker(s, "Arrive_Surface", new Vector3(-14f, 0.3f, -74.2f)); toSurface.rotation = Quaternion.Euler(0, 270f, 0);
            var toShelter = Marker(s, "Arrive_Shelter", c + new Vector3(w / 2 - 1.4f, 0.2f, 0f)); toShelter.rotation = Quaternion.Euler(0, 270f, 0);
            tunnelDoor.AddComponent<TravelDoor>().Configure(toSurface, "Servisní tunel – na povrch", "Service tunnel – to the surface");
            hatch.AddComponent<TravelDoor>().Configure(toShelter, "Servisní tunel – do úkrytu", "Service tunnel – to the shelter");

            var arrival = new GameObject("Trigger_Surface");
            arrival.transform.SetParent(s); arrival.transform.position = new Vector3(-14f, 1f, -74f);
            arrival.AddComponent<BoxCollider>().size = new Vector3(5f, 2.5f, 5f);
            arrival.AddComponent<FlagTrigger>().Configure(director, new[] { new Effect { op = "set", key = "ch1.surface", value = "1" } });
        }

        static void BuildPharmacy(Transform root, NarrativeDirector director)
        {
            var p = new GameObject("Pharmacy_UPristavu").transform; p.SetParent(root);
            const float cx = -40f, cz = -80f, w = 10f, d = 8f, h = 3.6f, t = 0.3f, doorW = 1.3f;
            var go = Building(p, new Vector3(cx, 0, cz), new Vector3(w, h, d), Mats["Facade_Ochre"], Mats["Roof"]);
            go.name = "Pharmacy_Building";
            Object.DestroyImmediate(go.GetComponent<BoxCollider>());
            float hw = w / 2, hd = d / 2, side = (w - doorW) / 2;
            void Wall(Vector3 ctr, Vector3 size) { var bc = go.AddComponent<BoxCollider>(); bc.center = ctr; bc.size = size; }
            Wall(new Vector3(-hw + side / 2, h / 2, hd - t / 2), new Vector3(side, h, t));          // sever (ulice) – se dveřmi
            Wall(new Vector3(hw - side / 2, h / 2, hd - t / 2), new Vector3(side, h, t));
            Wall(new Vector3(0, (h + 2.2f) / 2, hd - t / 2), new Vector3(doorW, h - 2.2f, t));
            Wall(new Vector3(0, h / 2, -hd + t / 2), new Vector3(w, h, t));
            Wall(new Vector3(-hw + t / 2, h / 2, 0), new Vector3(t, h, d));
            Wall(new Vector3(hw - t / 2, h / 2, 0), new Vector3(t, h, d));
            Wall(new Vector3(0, h - t / 2, 0), new Vector3(w, t, d));
            Box("Pharmacy_Floor", new Vector3(cx, 0.02f, cz), new Vector3(w - 0.6f, 0.04f, d - 0.6f), Mat("PharmacyFloor", new Color(0.62f, 0.64f, 0.62f), 0.4f), p, false);
            Box("DoorOpening", new Vector3(cx, 1.1f, cz + hd - 0.01f), new Vector3(doorW, 2.2f, 0.02f), Mats["DarkOpening"], p, false);
            Box("Pharmacy_Sign", new Vector3(cx, 2.9f, cz + hd + 0.08f), new Vector3(1.2f, 0.7f, 0.1f), Mat("PharmacyGreen", new Color(0.1f, 0.55f, 0.3f), 0.4f), p, false);

            var hinge = new GameObject("Door_Pharmacy").transform;
            hinge.SetParent(p);
            hinge.position = new Vector3(cx - doorW / 2f, 0f, cz + hd + 0.02f);
            var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.name = "Leaf"; leaf.transform.SetParent(hinge, false);
            leaf.transform.localScale = new Vector3(doorW, 2.15f, 0.06f);
            leaf.transform.localPosition = new Vector3(doorW / 2f, 1.075f, 0f);
            leaf.GetComponent<MeshRenderer>().sharedMaterial = Mat("ShutterSteel", new Color(0.45f, 0.47f, 0.48f), 0.5f, null, 0.6f);
            hinge.gameObject.AddComponent<Door>().Configure(true, "key_pharmacy", "door.pharmacy");

            var shelf = Box("Shelf_Medicine", new Vector3(cx + 2.5f, 1f, cz - hd + 0.7f), new Vector3(3f, 2f, 0.6f), Mats["Crate"], p);
            var sh = shelf.AddComponent<Searchable>();
            sh.Configure("Regál s léky",
                new Searchable.Entry { itemId = "medicine_box", displayName = "Krabice léků", amount = 1, unitWeightKg = 1.2f },
                new Searchable.Entry { itemId = "insulin", displayName = "Inzulin (chlazený)", amount = 1, unitWeightKg = 0.2f },
                new Searchable.Entry { itemId = "bandage", displayName = "Obvaz", amount = 3, unitWeightKg = 0.05f },
                new Searchable.Entry { itemId = "water_bottle", displayName = "Láhev vody", amount = 1, unitWeightKg = 0.55f });
            sh.SetSaveId("container.pharmacy_shelf");
            Box("Counter", new Vector3(cx - 1.5f, 0.5f, cz + 0.5f), new Vector3(4f, 1f, 0.8f), Mats["Wood"], p);
            var lamp = new GameObject("Pharmacy_Light").AddComponent<Light>();
            lamp.transform.SetParent(p); lamp.transform.position = new Vector3(cx, 2.8f, cz);
            lamp.type = LightType.Point; lamp.range = 7f; lamp.intensity = 0.8f; lamp.color = new Color(0.85f, 0.95f, 1f);

            var trig = new GameObject("Trigger_PharmacyFront");
            trig.transform.SetParent(p); trig.transform.position = new Vector3(cx, 1f, cz + hd + 3f);
            trig.AddComponent<BoxCollider>().size = new Vector3(10f, 2.5f, 5f);
            trig.AddComponent<FlagTrigger>().Configure(director, new[] { new Effect { op = "set", key = "ch1.found_pharmacy", value = "1" } });
        }

        static void BuildMara(Transform root, NarrativeDirector director)
        {
            var r = new GameObject("Mara_Root").transform; r.SetParent(root);
            var mara = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            mara.name = "NPC_Mara";
            mara.transform.SetParent(r);
            mara.transform.SetPositionAndRotation(new Vector3(-20f, 1f, -86.6f), Quaternion.Euler(0, 180f, 0));
            mara.GetComponent<MeshRenderer>().sharedMaterial = Mat("NPC_Mara", new Color(0.45f, 0.16f, 0.14f), 0.35f);
            mara.AddComponent<DialogueSpeaker>().Configure(AssetDatabase.LoadAssetAtPath<TextAsset>(DataDir + "D_Mara.json"), director, "Mluvit s", "Talk to");
            r.gameObject.AddComponent<FlagVisibility>().Configure(director,
                new[] { new Condition { type = "flag", key = "ch1.tablet_checked", op = "set" } }, mara);
        }

        static void BuildDocuments(Transform root, NarrativeDirector director)
        {
            var paper = Mat("Paper", new Color(0.86f, 0.84f, 0.76f), 0.05f);
            var r = new GameObject("Documents").transform; r.SetParent(root);
            var leaflet = Box("Doc_LeafletCouncil", new Vector3(-10f, 1.6f, -75.48f), new Vector3(0.3f, 0.42f, 0.02f), paper, r);
            leaflet.AddComponent<DocumentPickup>().Configure(director, "leaflet_council", "Leták Rady obnovy", "Restoration Council leaflet");
            var note = Box("Doc_NoteOkafor", new Vector3(-8.7f, 1.45f, -62.08f), new Vector3(0.22f, 0.3f, 0.02f), paper, r);
            note.AddComponent<DocumentPickup>().Configure(director, "note_okafor", "Vzkaz od Okafora", "Note from Okafor");
        }
    }
}
