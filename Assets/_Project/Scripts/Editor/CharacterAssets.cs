// Postavy z knihovny Microsoft Rocketbox (MIT, viz Art/Characters/LICENSE-Rocketbox.md), upravené v tools/characters.
// Menu Eclipse/Characters/Rebuild: import, materiály, animátory a prefaby. NPC jsou v Prefabs/Characters, hráči v Resources/Characters.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Eclipse.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace Eclipse.EditorTools
{
    public static class CharacterAssets
    {
        public const string Root = "Assets/_Project/Art/Characters";
        const string NpcDir = "Assets/_Project/Prefabs/Characters", PlayerDir = "Assets/_Project/Resources/Characters";

        static readonly HashSet<string> Female = new() { "Lena", "Mara", "Irena", "Player02", "Player04", "Player06", "Player08", "Player10" };

        public static GameObject Npc(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{NpcDir}/{name}.prefab");

        /// <summary>Vloží postavu NPC pod kořen, který stojí na zemi. Kořen řídí pohyb, postava se podle něj animuje.</summary>
        public static GameObject PlaceNpc(string name, Transform root)
        {
            var prefab = Npc(name);
            if (prefab == null) throw new FileNotFoundException($"Chybí postava {name} – spusť Eclipse/Characters/Rebuild");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            go.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            go.GetComponent<CharacterAnimator>().Configure(root, true);
            EditorUtility.SetDirty(go.GetComponent<CharacterAnimator>());
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.GetComponent<CharacterAnimator>());
            return go;
        }

        [MenuItem("Eclipse/Characters/Rebuild")]
        public static void RebuildMenu() => Debug.Log(Rebuild());

        public static string Rebuild()
        {
            Directory.CreateDirectory(NpcDir); Directory.CreateDirectory(PlayerDir); Directory.CreateDirectory(Root + "/Materials");
            AssetDatabase.Refresh();
            var log = new List<string>();
            var male = Controller('m', log); var female = Controller('f', log);
            foreach (string fbx in Directory.GetFiles(Root + "/Models", "*.fbx").Select(p => p.Replace('\\', '/')))
            {
                string name = Path.GetFileNameWithoutExtension(fbx);
                var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
                foreach (string part in new[] { "body", "head", "eye", "opacity", "glasses" })
                    if (File.Exists($"{Root}/Textures/{name}_{part}_BC.{(part is "body" or "head" or "eye" ? "jpg" : "png")}"))
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), $"{name}_{part}"), BuildMaterial(name, part));
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), $"{name}_strands"), BuildStrands(name));
                if (name.StartsWith("Player"))
                    foreach (string part in new[] { "Pack_fabric", "Pack_strap", "Pack_roll", "Pack_buckle" })
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), part), BuildPack(part));
                importer.SaveAndReimport();
                log.Add(BuildPrefab(name, fbx, Female.Contains(name) ? female : male));
            }
            AssetDatabase.SaveAssets();
            return string.Join("\n", log);
        }

        static Texture2D Tex(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/{file}");

        static Material Load(string file, string shader)
        {
            string path = $"{Root}/Materials/{file}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find(shader);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Chloupky (obočí, řasy, vousy, prameny) berou barvu z místa na hlavě, odkud rostou.</summary>
        static Material BuildStrands(string name)
        {
            var m = Load($"CH_{name}_strands", "Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap", Tex($"{name}_head_BC.jpg"));
            m.SetFloat("_Cull", 0f); m.SetFloat("_Smoothness", 0.38f);
            m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            return m;
        }

        static Material BuildPack(string part)
        {
            var m = Load($"CH_{part}", part == "Pack_buckle" ? "Universal Render Pipeline/Lit" : "Eclipse/Skin");
            if (part == "Pack_buckle") { m.SetColor("_BaseColor", new Color(0.05f, 0.05f, 0.05f)); m.SetFloat("_Smoothness", 0.55f); return m; }
            m.SetTexture("_BaseMap", Tex(part + "_BC.jpg")); m.SetTexture("_MaskMap", Tex(part + "_M.png"));
            m.SetTexture("_BumpMap", Tex(part + "_N.jpg")); m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_Smoothness", 1f); m.SetFloat("_ClearCoatMask", 0f);
            return m;
        }

        static Material BuildMaterial(string name, string part)
        {
            string path = $"{Root}/Materials/CH_{name}_{part}.mat";
            bool skin = part is "body" or "head" or "eye";
            var shader = Shader.Find(skin ? "Eclipse/Skin" : "Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            if (skin)
            {
                m.SetTexture("_BaseMap", Tex($"{name}_{part}_BC.jpg"));
                m.SetTexture("_BumpMap", Tex($"{name}_{part}_N.jpg")); m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_MaskMap", Tex($"{name}_{part}_M.png"));
                m.SetTexture("_SkinDetail", Tex("Skin_Detail_CS.png")); m.SetTexture("_SkinDetailN", Tex("Skin_Detail_N.png"));
                float tiling = part == "head" ? 12f : 20f; // detail má 4,5 cm; hlava má v UV asi 55 cm, tělo 90 cm
                m.SetTextureScale("_DetailAlbedoMap", new Vector2(tiling, tiling));
                bool eye = part == "eye"; // oko má masku jen kvůli rozptylu v bělmu, póry nemá
                m.SetFloat("_DetailAlbedoMapScale", eye ? 0f : 0.75f); m.SetFloat("_DetailNormalMapScale", eye ? 0f : 0.55f);
                m.SetFloat("_BumpScale", name == "Felix" && part == "body" ? 0.35f : 1f); // svetr má v mapě hluboké důlky
                m.SetFloat("_Smoothness", 1f);
                m.SetColor("_SpecColor", new Color(1f, 0.36f, 0.2f)); m.SetFloat("_ClearCoatMask", 0.75f);
            }
            else
            {
                m.SetTexture("_BaseMap", Tex($"{name}_{part}_BC.png"));
                m.SetFloat("_Cull", 0f);
                bool glass = part == "glasses";
                m.SetFloat("_Smoothness", glass ? 0.9f : 0.26f);
                // karty vlasů by na hraně zrcadlily oblohu a svítily bíle
                if (!glass) { m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); }
                if (glass)
                {
                    m.SetFloat("_Surface", 1f); m.SetFloat("_ZWrite", 0f); m.SetOverrideTag("RenderType", "Transparent");
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_BlendModePreserveSpecular", 0f); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    m.SetShaderPassEnabled("DepthOnly", false); m.renderQueue = (int)RenderQueue.Transparent;
                }
                else // vlasy a řasy
                {
                    m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.38f); m.EnableKeyword("_ALPHATEST_ON");
                    m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest;
                }
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------- animace ----------
        static AnimatorController Controller(char g, List<string> log)
        {
            string rig = $"{Root}/Animations/Rig_{char.ToUpper(g)}.fbx";
            var avatar = AssetDatabase.LoadAllAssetsAtPath(rig).OfType<Avatar>().First();
            if (!avatar.isValid || !avatar.isHuman) throw new System.InvalidOperationException($"{rig}: avatar není platný Humanoid");

            AnimationClip Clip(string id, bool inPlace)
            {
                string path = $"{Root}/Animations/{g}_{id}.fbx";
                var i = (ModelImporter)AssetImporter.GetAtPath(path);
                i.animationType = ModelImporterAnimationType.Human;
                i.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                i.sourceAvatar = avatar;
                i.materialImportMode = ModelImporterMaterialImportMode.None;
                i.animationCompression = ModelImporterAnimationCompression.Optimal;
                var clips = i.defaultClipAnimations;
                foreach (var c in clips)
                {
                    c.name = $"{g}_{id}"; c.loopTime = true; c.loopPose = true;
                    c.lockRootRotation = c.lockRootHeightY = true; c.lockRootPositionXZ = inPlace;
                    c.keepOriginalOrientation = c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = false;
                }
                i.clipAnimations = clips;
                i.SaveAndReimport();
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview"));
                log.Add($"{clip.name}: {clip.length:0.0} s, {clip.averageSpeed.magnitude:0.00} m/s, humanoid {clip.isHumanMotion}");
                return clip;
            }

            string file = $"{Root}/Animations/Locomotion_{char.ToUpper(g)}.controller";
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(file);
            if (ctrl != null) AssetDatabase.DeleteAsset(file);
            ctrl = AnimatorController.CreateAnimatorControllerAtPath(file);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IdleVariant", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("CycleOffset", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Talking", AnimatorControllerParameterType.Bool);

            BlendTree Tree(string name, string param)
            {
                var t = new BlendTree { name = name, blendType = BlendTreeType.Simple1D, blendParameter = param, useAutomaticThresholds = false, hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(t, ctrl);
                return t;
            }

            var idle = Tree("Idle", "IdleVariant");
            idle.AddChild(Clip("idle_breathe_01", true), 0f); idle.AddChild(Clip("idle_neutral_01", true), 1f); idle.AddChild(Clip("idle_look_around_01", true), 2f);
            var talk = Tree("Talk", "IdleVariant");
            talk.AddChild(Clip("gestic_talk_neutral_01", true), 0f); talk.AddChild(Clip("gestic_talk_neutral_02", true), 1f); talk.AddChild(Clip("gestic_talk_relaxed_01", true), 2f);

            var move = Tree("Move", "Speed");
            move.AddChild(idle, 0f);
            foreach (var (id, speed) in new[] { ("walk_neutral_01", 1.4f), ("run_slow_01", 3.2f), ("run_fast_01", 5.6f) })
                move.AddChild(Clip(id, false), speed);
            var kids = move.children; // rychlost přehrávání podle skutečné rychlosti záznamu, aby nohy neklouzaly
            for (int k = 1; k < kids.Length; k++)
            {
                float natural = ((AnimationClip)kids[k].motion).averageSpeed.magnitude;
                kids[k].timeScale = natural > 0.3f ? Mathf.Clamp(kids[k].threshold / natural, 0.6f, 1.6f) : 1f;
            }
            move.children = kids;

            var sm = ctrl.layers[0].stateMachine;
            var sMove = sm.AddState("Move"); sMove.motion = move; sMove.iKOnFeet = true;
            sMove.cycleOffsetParameterActive = true; sMove.cycleOffsetParameter = "CycleOffset";
            var sTalk = sm.AddState("Talk"); sTalk.motion = talk; sTalk.iKOnFeet = true;
            sm.defaultState = sMove;
            var a = sMove.AddTransition(sTalk); a.AddCondition(AnimatorConditionMode.If, 0, "Talking"); a.hasExitTime = false; a.duration = 0.4f; a.hasFixedDuration = true;
            var b = sTalk.AddTransition(sMove); b.AddCondition(AnimatorConditionMode.IfNot, 0, "Talking"); b.hasExitTime = false; b.duration = 0.45f; b.hasFixedDuration = true;
            var layers = ctrl.layers; layers[0].iKPass = true; ctrl.layers = layers;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        // ---------- prefaby ----------
        static string BuildPrefab(string name, string fbx, RuntimeAnimatorController controller)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            go.name = name;
            var animator = go.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var all = go.GetComponentsInChildren<SkinnedMeshRenderer>();
            var smr = all.Where(r => r.name.Contains("_LOD")).OrderBy(r => r.name).ToArray();
            var strands = all.First(r => r.name.EndsWith("_Strands"));
            strands.shadowCastingMode = ShadowCastingMode.Off;
            if (smr.Length != 3) throw new System.InvalidOperationException($"{name}: čekám 3 úrovně detailu, je {smr.Length}");
            foreach (var r in all)
            {
                r.quality = SkinQuality.Bone4; r.updateWhenOffscreen = false; r.skinnedMotionVectors = true;
                var bounds = r.localBounds; bounds.Expand(0.5f / Mathf.Max(0.001f, r.rootBone != null ? r.rootBone.lossyScale.x : 1f)); r.localBounds = bounds;
            }

            // kurýrní batoh hráče je ve všech úrovních detailu
            var extra = all.Where(r => r.name.EndsWith("_Pack")).Cast<Renderer>().ToList();

            var group = go.GetComponent<LODGroup>(); if (group == null) group = go.AddComponent<LODGroup>();
            Renderer[] With(Renderer r) => extra.Prepend(r).ToArray();
            group.fadeMode = LODFadeMode.None;
            group.SetLODs(new[] { new LOD(0.32f, With(smr[0]).Append(strands).ToArray()), new LOD(0.09f, With(smr[1])), new LOD(0.012f, With(smr[2])) });
            group.RecalculateBounds();

            var body = go.AddComponent<CharacterAnimator>();
            go.AddComponent<CharacterFace>().Configure(smr.Append(strands).Where(r => r.sharedMesh.blendShapeCount > 0).ToArray(), body);
            var hair = go.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Hair_")).OrderBy(t => t.name).ToArray();
            if (hair.Length > 0) go.AddComponent<HairPhysics>().Configure(hair, hair[0].parent, go.transform, smr[0]);
            string dir = name.StartsWith("Player") ? PlayerDir : NpcDir;
            PrefabUtility.SaveAsPrefabAsset(go, $"{dir}/{name}.prefab");
            float h = smr[0].bounds.size.y;
            bool human = animator.avatar != null && animator.avatar.isHuman && animator.avatar.isValid;
            int strandTris = strands.sharedMesh.triangles.Length / 3;
            string tris = string.Join("/", smr.Select(r => r.sharedMesh.triangles.Length / 3));
            Object.DestroyImmediate(go);
            return $"{name}: humanoid {human}, výška {h:0.00} m, " + tris + $" troj., chloupky {strandTris}, kosti vlasů {hair.Length}";
        }
    }

    /// <summary>Nastavení importu hned napoprvé (textury a modely postav).</summary>
    sealed class CharacterImport : AssetPostprocessor
    {
        bool Mine => assetPath.StartsWith(CharacterAssets.Root + "/");

        void OnPreprocessTexture()
        {
            if (!Mine) return;
            var t = (TextureImporter)assetImporter;
            string n = Path.GetFileNameWithoutExtension(assetPath);
            bool normal = n.EndsWith("_N"), mask = n.EndsWith("_M") || n.EndsWith("_CS");
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = !normal && !mask;
            t.maxTextureSize = 2048; t.anisoLevel = 8; t.mipmapEnabled = true; t.streamingMipmaps = true;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.wrapMode = TextureWrapMode.Repeat;
            if (n.EndsWith("opacity_BC")) { t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = 0.38f; }
        }

        void OnPreprocessModel()
        {
            if (!Mine) return;
            var m = (ModelImporter)assetImporter;
            m.importCameras = m.importLights = false; m.addCollider = false; m.isReadable = false;
            if (assetPath.Contains("/Props/")) { m.animationType = ModelImporterAnimationType.None; return; }
            bool model = assetPath.Contains("/Models/"), rig = assetPath.Contains("/Rig_");
            m.animationType = ModelImporterAnimationType.Human;
            if (!model && !rig) return; // záznamy pohybu nastaví CharacterAssets (potřebují avatar)
            m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            m.importAnimation = false; m.optimizeGameObjects = false;
            m.importBlendShapes = model; m.importBlendShapeNormals = ModelImporterNormals.Calculate;
            m.importTangents = ModelImporterTangents.CalculateMikk; m.maxBonesPerVertex = 4;
            if (rig) m.materialImportMode = ModelImporterMaterialImportMode.None;
        }
    }
}
