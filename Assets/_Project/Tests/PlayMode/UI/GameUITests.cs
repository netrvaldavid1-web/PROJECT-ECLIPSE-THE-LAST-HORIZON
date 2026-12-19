using System.Collections;
using System.Collections.Generic;
using System.IO;
using Eclipse.Gameplay;
using Eclipse.Gameplay.Interaction;
using Eclipse.Gameplay.Survival;
using Eclipse.Narrative;
using Eclipse.Narrative.Voting;
using Eclipse.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace Eclipse.Tests.UI
{
    /// <summary>
    /// Mock HUD testy: stavy UI se řídí veřejnými metodami GameUI s falešnými daty, kontroluje se viditelnost
    /// a ovládání a každý stav se ukládá jako snímek do Screenshots/UI (kořen projektu, gitignore).
    /// </summary>
    public class GameUITests
    {
        Camera _camera;
        GameObject _uiGo, _worldGo, _playerGo;
        GameUI _ui;
        NarrativeDirector _director;
        PlayerController _player;
        PlayerInventory _inventory;
        PlayerNeeds _needs;
        Interactor _interactor;
        CursorLockMode _lockBefore;
        bool _cursorBefore;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _lockBefore = Cursor.lockState;
            _cursorBefore = Cursor.visible;
            Loc.Language = "cs";

            _camera = new GameObject("TestCamera").AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.06f, 0.07f, 0.08f);

            _playerGo = new GameObject("TestPlayer");
            _playerGo.transform.position = new Vector3(5000f, 5000f, 5000f);
            var reader = _playerGo.AddComponent<PlayerInputReader>();
            _player = _playerGo.AddComponent<PlayerController>();
            _inventory = _playerGo.AddComponent<PlayerInventory>();
            _needs = _playerGo.AddComponent<PlayerNeeds>();
            _interactor = _playerGo.AddComponent<Interactor>();
            _interactor.Bind(reader, null, _inventory);

            _worldGo = new GameObject("TestDirector");
            _director = _worldGo.AddComponent<NarrativeDirector>();
            _director.Inventory = _inventory;

            _uiGo = new GameObject("TestGameUI");
            _uiGo.SetActive(false);
            var panel = _uiGo.AddComponent<PanelRenderer>();
#if UNITY_EDITOR
            panel.panelSettings = UnityEditor.AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/PanelSettings.asset");
            panel.visualTreeAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/_Project/UI/GameUI.uxml");
#endif
            _ui = _uiGo.AddComponent<GameUI>();
            _uiGo.SetActive(true);
            yield return null;
            yield return null;
            _ui.Bind(_director, _player, _interactor, _inventory, _needs, null);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GroupVoteHub.Publish(null, null);
            GroupVoteHub.CastHandler = null;
            GameUI.VoteResultSeconds = 5f;
            Object.Destroy(_uiGo);
            Object.Destroy(_worldGo);
            Object.Destroy(_playerGo);
            Object.Destroy(_camera.gameObject);
            yield return null;
            Cursor.lockState = _lockBefore;
            Cursor.visible = _cursorBefore;
        }

        // ------------------------------------------------------------ pomocné

        static string ShotDir => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Screenshots", "UI");

        IEnumerator Capture(string state, bool both = false)
        {
            var variants = both
                ? new[] { ("dark", new Color(0.06f, 0.07f, 0.08f)), ("light", new Color(0.78f, 0.80f, 0.78f)) }
                : new[] { ("dark", new Color(0.06f, 0.07f, 0.08f)) };
            foreach (var (name, color) in variants)
            {
                _camera.backgroundColor = color;
                yield return new WaitForSeconds(0.4f); // USS prechody bezi v realnem case
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                Directory.CreateDirectory(ShotDir);
                File.WriteAllBytes(Path.Combine(ShotDir, state + "-" + name + ".png"), tex.EncodeToPNG());
                Object.Destroy(tex);
            }
        }

        static void Click(VisualElement el)
        {
            Assert.That(el, Is.Not.Null, "element to click is missing");
            using var e = ClickEvent.GetPooled();
            e.target = el;
            el.SendEvent(e);
        }

        static bool Shown(VisualElement el) => el != null && !el.ClassListContains("hidden") && el.resolvedStyle.display != DisplayStyle.None;

        VisualElement Q(string name) => _ui.Root.Q(name);
        T Q<T>(string name) where T : VisualElement => _ui.Root.Q<T>(name);

        static LocText L(string cs, string en) => new LocText { cs = cs, en = en };

        void AddQuests()
        {
            var main = new QuestDefinition
            {
                id = "ch1_pharmacy", kind = "main", title = L("Zásoby: cesta do lékárny", "Supplies: the pharmacy run"),
                startWhen = { new Condition { type = "always" } },
                steps =
                {
                    new QuestStep { id = "find", objective = L("Najdi lékárnu v Harbor Lane.", "Find the pharmacy on Harbor Lane."),
                        completeWhen = { new Condition { type = "flag", key = "t.found", op = "set" } } },
                    new QuestStep { id = "insulin", objective = L("Sežeň inzulín pro Lenu.", "Get the insulin for Lena."),
                        completeWhen = { new Condition { type = "flag", key = "t.insulin", op = "set" } } },
                    new QuestStep { id = "return", objective = L("Vrať se k Leně.", "Return to Lena."),
                        completeWhen = { new Condition { type = "flag", key = "t.return", op = "set" } } },
                }
            };
            var side = new QuestDefinition
            {
                id = "okafor", kind = "side", title = L("Rodina Okaforových", "The Okafor family"),
                startWhen = { new Condition { type = "always" } },
                steps = { new QuestStep { id = "key", objective = L("Najdi klíč u mola.", "Find the key by the quay."),
                    completeWhen = { new Condition { type = "flag", key = "t.key", op = "set" } } } }
            };
            var done = new QuestDefinition
            {
                id = "tablet", kind = "main", title = L("Kurýrův tablet", "The courier's tablet"),
                startWhen = { new Condition { type = "always" } },
                steps = { new QuestStep { id = "grab", objective = L("Vezmi tablet.", "Take the tablet."),
                    completeWhen = { new Condition { type = "always" } } } }
            };
            _director.Quests.Add(main);
            _director.Quests.Add(side);
            _director.Quests.Add(done);
            _director.Evaluate();
            _director.Flags.Set("t.found", "1"); // hlavni ukol je ted na kroku 2
            _director.Evaluate();
        }

        void FillBackpack()
        {
            foreach (var (id, n) in new[] { ("water_bottle", 2), ("canned_food", 1), ("bandage", 3), ("insulin", 1), ("batteries_aa", 4), ("key_pharmacy", 1) })
                _inventory.Data.TryAdd(id, n, ItemCatalog.WeightOf(id));
        }

        DialogueGraph MakeGraph()
        {
            return new DialogueGraph
            {
                id = "test", speaker = L("Lena", "Lena"),
                entries = { new DialogueEntry { node = "n1" } },
                nodes =
                {
                    new DialogueNode { id = "n1", text = L("Ten inzulín nevydrží ani do rána.", "That insulin won't last until morning."),
                        choices =
                        {
                            new DialogueChoice { text = L("Půjdu hned.", "I'll go right now."), next = "n2",
                                set = { new Effect { op = "set", key = "t.picked", value = "1" } } },
                            new DialogueChoice { text = L("Kde přesně je ta lékárna?", "Where exactly is the pharmacy?"), next = "n2" },
                            new DialogueChoice { text = L("Co když tam už nic nebude?", "What if there's nothing left?"), next = "n2" },
                        } },
                    new DialogueNode { id = "n2", text = L("Tak jdi. A buď opatrný, ulice u přístavu bývá zaplavená.", "Then go. And be careful, the street by the port tends to flood."), next = "n3" },
                    new DialogueNode { id = "n3", text = L("Čekám tady.", "I'll be waiting here.") },
                }
            };
        }

        // ------------------------------------------------------------ testy

        [UnityTest]
        public IEnumerator Hud_ObjectivePromptToastAndNeeds()
        {
            Assert.That(Shown(Q("objective")), Is.False, "objective hidden before any quest");
            Assert.That(Shown(Q("prompt")), Is.False, "prompt hidden at start");
            Assert.That(Shown(Q("need-hydration")), Is.False, "needs hidden when not relevant");

            AddQuests(); // Notify -> toasty "Novy ukol" + "Splneno"
            _ui.ShowPrompt("Otevřít dveře");
            _needs.Model.hydration = 0.5f; // mirna zizen
            _needs.Model.warmth = 0.2f;    // silny chlad
            _needs.Mode = SurvivalMode.Light; // spusti Changed
            yield return null;
            yield return null;

            Assert.That(Shown(Q("objective")), Is.True, "objective visible");
            Assert.That(Q<Label>("objective-title").text, Does.Contain("lékárny"), "objective title text");
            Assert.That(Q<Label>("objective-step").text, Does.Contain("inzulín"), "objective step text (step 2)");
            Assert.That(Shown(Q("prompt")), Is.True, "prompt visible");
            Assert.That(_ui.PromptText, Is.EqualTo("[E] Otevřít dveře"));
            Assert.That(_ui.VisibleToastCount, Is.GreaterThanOrEqualTo(1), "toast shown");
            Assert.That(Shown(Q("need-hydration")), Is.True, "hydration relevant");
            Assert.That(Q("need-hydration").ClassListContains("need--mild"), Is.True, "hydration mild");
            Assert.That(Q("need-warmth").ClassListContains("need--severe"), Is.True, "warmth severe");
            Assert.That(Shown(Q("need-satiety")), Is.False, "satiety not relevant");

            yield return Capture("hud", both: true);

            // fronta zprav: max. 3 naraz, dalsi cekaji a po ~3 s se vymeni
            _ui.ResetState();
            for (int i = 0; i < 5; i++) _ui.PushToast("Zpráva " + (i + 1));
            yield return null;
            Assert.That(_ui.VisibleToastCount, Is.EqualTo(3), "3 toasts at once");
            Assert.That(_ui.QueuedToastCount, Is.EqualTo(2), "2 toasts queued");
            yield return new WaitForSeconds(3.3f);
            Assert.That(_ui.QueuedToastCount, Is.EqualTo(0), "queue drained after expiry");
            yield return new WaitForSeconds(3.6f);
            Assert.That(_ui.VisibleToastCount, Is.EqualTo(0), "all toasts expired");
        }

        [UnityTest]
        public IEnumerator Hud_NeedsAppearOnlyWhenRelevant()
        {
            yield return null;
            Assert.That(Shown(Q("need-hydration")), Is.False, "full hydration hidden");
            _needs.Model.hydration = 0.5f;
            _needs.Mode = SurvivalMode.Light;
            yield return null;
            Assert.That(Shown(Q("need-hydration")), Is.True, "mild thirst shown");
            Assert.That(Q("need-hydration").ClassListContains("need--mild"), Is.True);
            _needs.Model.hydration = 0.2f;
            _needs.Mode = SurvivalMode.Light;
            yield return null;
            Assert.That(Q("need-hydration").ClassListContains("need--severe"), Is.True, "severe thirst");
            _needs.Model.hydration = 1f;
            _needs.Mode = SurvivalMode.Light;
            yield return null;
            Assert.That(Shown(Q("need-hydration")), Is.False, "hidden again after drinking");
        }

        [UnityTest]
        public IEnumerator Dialogue_ThreeChoices_SelectableAndLocksPlayer()
        {
            Assert.That(Shown(Q("dialogue")), Is.False, "dialogue hidden at start");
            _ui.ShowPrompt("Mluvit s: Lena");
            var runner = _director.BeginDialogue(MakeGraph()); // event DialogueStarted -> GameUI
            Assert.That(runner, Is.Not.Null);
            yield return null;
            yield return null;

            Assert.That(_ui.IsDialogueOpen, Is.True, "dialogue open");
            Assert.That(_player.InputLocked, Is.True, "player locked during dialogue");
            Assert.That(Cursor.visible, Is.True, "cursor visible during dialogue");
            Assert.That(Shown(Q("dialogue")), Is.True);
            Assert.That(Shown(Q("prompt")), Is.False, "prompt hidden during dialogue");
            Assert.That(_ui.ChoiceCount, Is.EqualTo(3), "three choices");
            Assert.That(Shown(Q("choice-3")), Is.True, "choice 3 visible");
            Assert.That(Shown(Q("dialogue-continue")), Is.False, "continue hidden when there are choices");
            Assert.That(Q<Label>("dialogue-speaker").text, Is.EqualTo("LENA"));
            Assert.That(Q("choice-1").layout.height, Is.GreaterThan(10f), "choice has size");

            yield return Capture("dialogue-choices", both: true);

            Click(Q("choice-1")); // klik na volbu
            yield return null;
            yield return null;
            Assert.That(_director.Flags.Get("t.picked"), Is.EqualTo("1"), "choice effect applied");
            Assert.That(_ui.ChoiceCount, Is.EqualTo(0), "no choices at node n2");
            Assert.That(Shown(Q("dialogue-continue")), Is.True, "continue shown at node n2");
            Assert.That(_ui.IsDialogueOpen, Is.True);

            yield return Capture("dialogue-continue");

            Click(Q("dialogue-continue"));
            yield return null;
            Assert.That(_ui.IsDialogueOpen, Is.True, "last node still open");
            Assert.That(Q<Label>("dialogue-text").text, Does.Contain("Čekám"));
            _ui.ContinueDialogue(); // posledni uzel bez next -> konec
            yield return null;
            yield return new WaitForSeconds(0.1f);
            Assert.That(_ui.IsDialogueOpen, Is.False, "dialogue closed when finished");
            Assert.That(Shown(Q("dialogue")), Is.False);
            Assert.That(_player.InputLocked, Is.False, "player unlocked after dialogue");
            Assert.That(_interactor.enabled, Is.True, "interactor re-enabled");
            Assert.That(Shown(Q("prompt")), Is.True, "prompt back after dialogue");
        }

        [UnityTest]
        public IEnumerator Tablet_EachTab_ContentAndInputLock()
        {
            AddQuests();
            FillBackpack();
            _director.Flags.Set("doc.leaflet_council", "1");
            _director.Flags.Set("doc.note_okafor", "1");
            _director.Flags.Set("doc.pharmacy_list", "1");
            _director.Flags.Set("doc.mystery_scrap", "1");
            _ui.Post("Uloženo do tabletu: Leták Rady obnovy");
            _ui.Post("Získáno: Láhev vody");
            _ui.Post("Hra uložena.");
            _needs.Model.hydration = 0.5f;
            _needs.Mode = SurvivalMode.Light;
            yield return null;

            Assert.That(Shown(Q("tablet-layer")), Is.False, "tablet closed at start");
            _ui.OpenTablet(TabletTab.Quests);
            yield return null;
            yield return null;
            Assert.That(_ui.IsTabletOpen, Is.True);
            Assert.That(_player.InputLocked, Is.True, "player locked while tablet open");
            Assert.That(Cursor.visible, Is.True, "cursor visible while tablet open");
            Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
            Assert.That(Shown(Q("tablet-layer")), Is.True);
            Assert.That(Shown(Q("prompt")), Is.False);
            // Ukoly: aktivni (main + side) a splneny
            Assert.That(_ui.TabContent.Query(className: "quest").ToList().Count, Is.EqualTo(3), "three quest cards");
            Assert.That(_ui.TabContent.Query(className: "quest--done").ToList().Count, Is.EqualTo(1), "one completed quest");
            Assert.That(Q("tab-quests").ClassListContains("tab--active"), Is.True);
            yield return Capture("tablet-quests");

            Click(Q("tab-journal"));
            yield return null;
            Assert.That(_ui.ActiveTab, Is.EqualTo(TabletTab.Journal));
            var rows = _ui.TabContent.Query(className: "log-row").ToList();
            Assert.That(rows.Count, Is.EqualTo(_ui.Log.Count), "one row per log entry");
            Assert.That(rows[0].Q<Label>(className: "log-row__text").text, Is.EqualTo("Hra uložena."), "newest first");
            yield return Capture("tablet-journal");

            Click(Q("tab-documents"));
            yield return null;
            Assert.That(_ui.TabContent.Query(className: "row").ToList().Count, Is.EqualTo(4), "four documents listed");
            Assert.That(_ui.TabContent.Q<Label>(className: "paper__title").text, Does.Contain("Leták"), "first document in reader");
            Click(Q("doc-note_okafor"));
            yield return null;
            Assert.That(_ui.SelectedDocumentId, Is.EqualTo("note_okafor"));
            Assert.That(_ui.TabContent.Q<Label>(className: "paper__body").text, Does.Contain("přístavu"), "note body");
            yield return Capture("tablet-documents");
            Click(Q("doc-mystery_scrap"));
            yield return null;
            Assert.That(_ui.TabContent.Q<Label>(className: "paper__title").text, Is.EqualTo("mystery_scrap"), "unknown id shows id");

            Click(Q("tab-backpack"));
            yield return null;
            Assert.That(_ui.TabContent.Query(className: "row").ToList().Count, Is.EqualTo(6), "six item rows");
            Assert.That(Q("use-water_bottle"), Is.Not.Null, "use button on consumable");
            Assert.That(Q("use-bandage"), Is.Null, "no use button on non-consumable");
            yield return Capture("tablet-backpack");

            int before = _inventory.Data.Count("water_bottle");
            float hydrationBefore = _needs.Model.hydration;
            int toastsBefore = _ui.Log.Count;
            Click(Q("use-water_bottle"));
            yield return null;
            Assert.That(_inventory.Data.Count("water_bottle"), Is.EqualTo(before - 1), "item consumed");
            Assert.That(_needs.Model.hydration, Is.GreaterThan(hydrationBefore), "hydration restored");
            Assert.That(_ui.Log.Count, Is.EqualTo(toastsBefore + 1), "consume message logged");

            _ui.ToggleTablet();
            yield return null;
            yield return null;
            Assert.That(_ui.IsTabletOpen, Is.False);
            Assert.That(Shown(Q("tablet-layer")), Is.False, "tablet hidden after close");
            Assert.That(_player.InputLocked, Is.False, "player unlocked after tablet");
            _ui.ToggleTablet();
            Assert.That(_ui.ActiveTab, Is.EqualTo(TabletTab.Backpack), "tablet remembers last tab");
            _ui.CloseTablet();
        }

        [UnityTest]
        public IEnumerator Tablet_EmptyStates_AreFriendly()
        {
            _ui.OpenTablet(TabletTab.Quests);
            yield return null;
            Assert.That(_ui.TabContent.Q<Label>(className: "empty"), Is.Not.Null, "empty quests text");
            _ui.SelectTab(TabletTab.Journal);
            yield return null;
            Assert.That(_ui.TabContent.Q<Label>(className: "empty"), Is.Not.Null, "empty journal text");
            _ui.SelectTab(TabletTab.Documents);
            yield return null;
            Assert.That(_ui.TabContent.Q<Label>(className: "empty"), Is.Not.Null, "empty archive text");
            _ui.SelectTab(TabletTab.Backpack);
            yield return null;
            Assert.That(_ui.TabContent.Q<Label>(className: "empty"), Is.Not.Null, "empty backpack text");
            yield return Capture("tablet-empty");
            _ui.CloseTablet();
        }

        [UnityTest]
        public IEnumerator Dialogue_ClosesTablet_And_TabletBlockedDuringDialogue()
        {
            _ui.OpenTablet(TabletTab.Journal);
            yield return null;
            _director.BeginDialogue(MakeGraph());
            yield return null;
            Assert.That(_ui.IsTabletOpen, Is.False, "tablet closed by dialogue");
            Assert.That(_ui.IsDialogueOpen, Is.True);
            _ui.OpenTablet(TabletTab.Quests);
            Assert.That(_ui.IsTabletOpen, Is.False, "tablet cannot open during dialogue");
            _ui.CloseDialogue();
            yield return null;
            Assert.That(_player.InputLocked, Is.False);
        }

        static GroupVoteRequest VoteRequest() => new GroupVoteRequest
        {
            voteId = "v1", prompt = L("Kam půjdeme?", "Where do we go?"),
            options =
            {
                new GroupVoteOption { id = "a", label = L("K přístavu", "To the port") },
                new GroupVoteOption { id = "b", label = L("Zůstaneme", "We stay") },
            }
        };

        static VoteSnapshot VoteSnap(VoteOutcome outcome, int ca, int cb, string win = null, VoteMode mode = VoteMode.Majority)
            => new VoteSnapshot { id = "v1", options = new[] { "a", "b" }, counts = new[] { ca, cb }, remainingSeconds = 90f, outcome = outcome, winningOption = win, mode = mode };

        [UnityTest]
        public IEnumerator Vote_HiddenByDefault_ShowsRows_CastsAndShowsResult()
        {
            Assert.That(Shown(Q("vote")), Is.False, "vote panel hidden by default");
            var casts = new List<string>();
            GroupVoteHub.CastHandler = id => casts.Add(id);
            GroupVoteHub.Publish(VoteSnap(VoteOutcome.Pending, 1, 0), VoteRequest());
            yield return null;
            Assert.That(Shown(Q("vote")), Is.True, "vote panel visible");
            Assert.That(_ui.VoteRowCount, Is.EqualTo(2), "two rows");
            Assert.That(Q<Label>("vote-prompt").text, Is.EqualTo("Kam půjdeme?"), "prompt text");
            Assert.That(Shown(Q("vote-note")), Is.False, "no host note in majority mode");
            Assert.That(_player.InputLocked, Is.False, "vote is not modal");

            Click(Q("vote-btn-2"));
            Assert.That(casts, Is.EqualTo(new[] { "b" }), "cast recorded");
            Assert.That(_ui.LocalVotePick, Is.EqualTo("b"));
            Assert.That(Q("vote-row-2").ClassListContains("vote-row--mine"), Is.True, "own pick highlighted");

            GroupVoteHub.Publish(VoteSnap(VoteOutcome.Pending, 1, 1, null, VoteMode.HostDecides), VoteRequest());
            yield return null;
            Assert.That(Shown(Q("vote-note")), Is.True, "host decides note");

            GameUI.VoteResultSeconds = 0.3f;
            GroupVoteHub.Publish(VoteSnap(VoteOutcome.Decided, 2, 1, "a"), VoteRequest());
            yield return null;
            Assert.That(Q<Label>("vote-result").text, Is.EqualTo("Skupina rozhodla: K přístavu"), "result text");
            Assert.That(Shown(Q("vote-mine")), Is.True, "own differing pick shown");
            Assert.That(Q<Label>("vote-mine").text, Does.Contain("Zůstaneme"), "own pick label");
            yield return new WaitForSeconds(0.6f);
            Assert.That(Shown(Q("vote")), Is.False, "panel hidden after result delay");
        }

        [UnityTest]
        public IEnumerator Vote_NoVotes_ShowsTextThenHides_AndNullHides()
        {
            GameUI.VoteResultSeconds = 0.3f;
            GroupVoteHub.Publish(VoteSnap(VoteOutcome.NoVotes, 0, 0), VoteRequest());
            yield return null;
            Assert.That(Q<Label>("vote-result").text, Is.EqualTo("Nikdo nehlasoval"), "no votes text");
            yield return new WaitForSeconds(0.6f);
            Assert.That(Shown(Q("vote")), Is.False, "hidden after no votes");
            GroupVoteHub.Publish(VoteSnap(VoteOutcome.Pending, 0, 0), VoteRequest());
            yield return null;
            Assert.That(Shown(Q("vote")), Is.True, "visible while pending");
            GroupVoteHub.Publish(null, null);
            yield return null;
            Assert.That(Shown(Q("vote")), Is.False, "hidden when snapshot is null");
        }
    }
}


