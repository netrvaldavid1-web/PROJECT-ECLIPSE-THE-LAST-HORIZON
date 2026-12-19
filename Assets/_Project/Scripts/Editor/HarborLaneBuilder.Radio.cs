using Eclipse.Gameplay.Interaction;
using Eclipse.Narrative;
using Eclipse.Narrative.Coop;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    // Kap. 1, mise 4 „Rozhlas“ – první kooperativní úkol (Story Bible 3.3): rozvaděč drátového rozhlasu vedle lékárny.
    public static partial class HarborLaneBuilder
    {
        static readonly Vector3 RadioCabinet = new(-47.6f, 0f, -73.2f);
        const string RadioVoicePath = "Assets/_Project/Audio/VO/Prototype/cs/radio_announcement.mp3";

        static Condition QuestIs(string value) => new() { type = "flag", key = "quest.ch1_m4_radio", op = "==", value = value };

        static void BuildRadio(Transform root, NarrativeDirector director)
        {
            var r = new GameObject("Radio_PA").transform; r.SetParent(root);
            var steel = Mat("CabinetGreen", new Color(0.22f, 0.32f, 0.26f), 0.45f, null, 0.5f);
            var dark = Mat("CabinetDark", new Color(0.12f, 0.12f, 0.12f), 0.3f);
            Vector3 p = RadioCabinet;

            Box("PA_Cabinet", p + new Vector3(0, 0.9f, 0), new Vector3(1.4f, 1.8f, 0.5f), steel, r);
            Box("PA_Pole", p + new Vector3(0.95f, 2.2f, 0), new Vector3(0.14f, 4.4f, 0.14f), dark, r);
            Box("PA_Horn", p + new Vector3(0.95f, 4.3f, 0.25f), new Vector3(0.5f, 0.35f, 0.6f), dark, r, false);

            // Dvě pojistkové skříňky po stranách (2,6 m od sebe – jeden hráč je neudrží obě naráz).
            var fuseCond = new[] { QuestIs("active:power") };
            var fa = Box("PA_Fuse_A", p + new Vector3(-1.9f, 1.2f, 0.05f), new Vector3(0.45f, 0.6f, 0.3f), steel, r);
            fa.AddComponent<CoopFuse>().Configure(director, "ch1.m4.fuse_a", fuseCond);
            var fb = Box("PA_Fuse_B", p + new Vector3(2.9f, 1.2f, 0.05f), new Vector3(0.45f, 0.6f, 0.3f), steel, r);
            fb.AddComponent<CoopFuse>().Configure(director, "ch1.m4.fuse_b", fuseCond);

            var sw = Box("PA_MainSwitch", p + new Vector3(0, 1.1f, 0.3f), new Vector3(0.3f, 0.4f, 0.12f), dark, r);
            var lamp = new GameObject("PA_StatusLight").AddComponent<Light>();
            lamp.transform.SetParent(r); lamp.transform.position = p + new Vector3(0, 1.95f, 0.45f);
            lamp.type = LightType.Point; lamp.range = 3f; lamp.intensity = 1.2f;
            var audio = new GameObject("PA_Speaker").AddComponent<AudioSource>();
            audio.transform.SetParent(r); audio.transform.position = p + new Vector3(0.95f, 4.3f, 0.3f);
            audio.playOnAwake = false; audio.spatialBlend = 1f; audio.minDistance = 8f; audio.maxDistance = 120f;
            audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(RadioVoicePath);
            sw.AddComponent<CoopSwitch>().Configure(director, new[] { "ch1.m4.fuse_a", "ch1.m4.fuse_b" }, fuseCond,
                new[] { new Effect { op = "set", key = "ch1.radio_on", value = "1" } }, "ch1.radio_on", lamp, audio);

            var box = Box("PA_Toolbox", p + new Vector3(-0.9f, 0.2f, 1.3f), new Vector3(0.7f, 0.4f, 0.35f), Mat("ToolboxRed", new Color(0.55f, 0.12f, 0.1f), 0.4f), r);
            var sh = box.AddComponent<Searchable>();
            sh.Configure("Bedna s nářadím", new Searchable.Entry { itemId = CoopFuse.WedgeItem, displayName = "Dřevěný klín na pojistku", amount = 2, unitWeightKg = 0.1f });
            sh.SetSaveId("container.radio_toolbox");

            var trig = new GameObject("Trigger_RadioCabinet");
            trig.transform.SetParent(r); trig.transform.position = p + new Vector3(0.5f, 1f, 2f);
            var bc = trig.AddComponent<BoxCollider>(); bc.size = new Vector3(9f, 2.5f, 6f); bc.isTrigger = true;
            trig.AddComponent<FlagTrigger>().Configure(director,
                new[] { new Effect { op = "set", key = "ch1.m4_at_cabinet", value = "1" } }, new[] { QuestIs("active:cabinet") });
        }
    }
}
