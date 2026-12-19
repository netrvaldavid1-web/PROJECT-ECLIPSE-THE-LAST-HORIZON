using System;
using System.Collections.Generic;
using System.Globalization;
using Eclipse.Gameplay.Survival;
using Eclipse.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Eclipse.UI
{
    public sealed partial class GameUI
    {
        sealed class ItemRow { public string Id; public int Count; public float UnitWeight; }

        VisualElement _tabletLayer, _tabs, _tabContent;
        Label _tabletBrand, _tabletClock;
        VisualElement _tabletHints;
        readonly List<VisualElement> _tabEls = new();
        TabletTab _tab = TabletTab.Quests;
        TabletTab _lastTab = TabletTab.Quests;
        string _selDoc;
        int _selItem;
        readonly List<string> _docIds = new();
        readonly List<ItemRow> _items = new();

        public TabletTab ActiveTab => _tab;
        public VisualElement TabContent => _tabContent;
        public string SelectedDocumentId => _selDoc;

        static string TabName(TabletTab t) => t switch
        {
            TabletTab.Quests => Loc.T("Úkoly", "Quests"),
            TabletTab.Journal => Loc.T("Deník", "Journal"),
            TabletTab.Documents => Loc.T("Dokumenty", "Documents"),
            _ => Loc.T("Batoh", "Backpack"),
        };

        void QueryTablet(VisualElement root)
        {
            _tabletLayer = root.Q("tablet-layer");
            _tabs = root.Q("tablet-tabs");
            _tabContent = root.Q("tablet-content");
            _tabletBrand = root.Q<Label>("tablet-brand");
            _tabletHints = root.Q("tablet-hints");
            _tabletClock = root.Q<Label>("tablet-clock");
        }

        void BuildTabletChrome()
        {
            _tabletBrand.text = Loc.T("KURÝRNÍ TABLET", "COURIER TABLET");
            _tabs.Clear();
            _tabEls.Clear();
            foreach (TabletTab t in Enum.GetValues(typeof(TabletTab)))
            {
                var tab = MakeEl("tab");
                tab.name = "tab-" + t.ToString().ToLowerInvariant();
                tab.focusable = true;
                tab.Add(MakeLabel(TabName(t), "tab__label"));
                var captured = t;
                tab.RegisterCallback<ClickEvent>(_ => SelectTab(captured));
                _tabs.Add(tab);
                _tabEls.Add(tab);
            }
            var screen = Root.Q("tablet-screen");
            if (screen.Q<CrackOverlay>() == null) screen.Add(new CrackOverlay());
            _tabletLayer.AddToClassList("hidden");
        }

        public void OpenTablet(TabletTab tab = TabletTab.Quests)
        {
            if (_tabletLayer == null || IsDialogueOpen) return;
            IsTabletOpen = true;
            _tabletLayer.RemoveFromClassList("hidden");
            ApplyModal();
            SelectTab(tab);
        }

        public void CloseTablet()
        {
            if (!IsTabletOpen) return;
            IsTabletOpen = false;
            _tabletLayer?.AddToClassList("hidden");
            ApplyModal();
        }

        public void ToggleTablet()
        {
            if (IsTabletOpen) CloseTablet(); else OpenTablet(_lastTab);
        }

        public void SelectTab(TabletTab tab)
        {
            _tab = tab;
            _lastTab = tab;
            RefreshTablet();
        }

        void RefreshTablet()
        {
            if (_tabContent == null || !IsTabletOpen) return;
            for (int i = 0; i < _tabEls.Count; i++) _tabEls[i].EnableInClassList("tab--active", i == (int)_tab);
            _tabContent.Clear();
            switch (_tab)
            {
                case TabletTab.Quests: BuildQuests(); break;
                case TabletTab.Journal: BuildJournal(); break;
                case TabletTab.Documents: BuildDocuments(); break;
                default: BuildBackpack(); break;
            }
            float t = Time.unscaledTime - _sessionStart;
            _tabletClock.text = Loc.T("Relace ", "Session ") + FormatTime(t);
            BuildHints();
        }

        void BuildHints()
        {
            _tabletHints.Clear();
            void Hint(string key, string text)
            {
                _tabletHints.Add(MakeLabel(key, "hint__key"));
                _tabletHints.Add(MakeLabel(text, "hint__text"));
            }
            if (_usingPad)
            {
                Hint("Select", Loc.T("Zavřít", "Close"));
                Hint("LB / RB", Loc.T("Záložky", "Tabs"));
                Hint("D-pad", Loc.T("Výběr", "Select"));
                Hint("A", Loc.T("Použít", "Use"));
            }
            else
            {
                Hint("Tab / Esc", Loc.T("Zavřít", "Close"));
                Hint("Q / E", Loc.T("Záložky", "Tabs"));
                Hint("↑ ↓", Loc.T("Výběr", "Select"));
                Hint("Enter", Loc.T("Použít", "Use"));
            }
        }

        static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, (int)seconds);
            return (s / 60).ToString("00", CultureInfo.InvariantCulture) + ":" + (s % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        static ScrollView MakeScroll(string cls)
        {
            var sv = new ScrollView(ScrollViewMode.Vertical);
            sv.AddToClassList(cls);
            sv.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            return sv;
        }

        // ---------------------------------------------------------------- Úkoly
        void BuildQuests()
        {
            var pane = MakeEl("pane");
            pane.name = "pane-quests";
            var main = MakeScroll("pane__main");
            pane.Add(main);
            var side = MakeEl("pane__side");
            pane.Add(side);
            _tabContent.Add(pane);

            int shown = 0;
            if (_director != null)
            {
                var runner = _director.Quests;
                for (int pass = 0; pass < 2; pass++)
                {
                    foreach (var q in runner.Quests)
                    {
                        var status = runner.StatusOf(q);
                        if (status == QuestStatus.NotStarted) continue;
                        if ((pass == 0) != (status == QuestStatus.Active)) continue;
                        main.Add(BuildQuestCard(runner, q, status));
                        shown++;
                    }
                }
            }
            if (shown == 0) main.Add(MakeLabel(Loc.T("Zatím žádné úkoly.", "No objectives yet."), "empty"));

            side.Add(MakeLabel(Loc.T("SLEDOVANÝ ÚKOL", "TRACKED OBJECTIVE"), "section-caption"));
            var (aq, astep) = _director != null ? _director.ActiveObjective() : (null, null);
            if (aq == null)
            {
                side.Add(MakeLabel(Loc.T("Nic nesledujete.", "Nothing tracked."), "side__text"));
            }
            else
            {
                side.Add(MakeLabel(aq.title?.Get() ?? aq.id, "side__title"));
                side.Add(MakeLabel(astep?.objective?.Get() ?? string.Empty, "side__text"));
                int idx = _director.Quests.StepIndexOf(aq);
                side.Add(MakeLabel(Loc.T("Krok ", "Step ") + (idx + 1) + " / " + aq.steps.Count, "side__meta"));
            }
        }

        VisualElement BuildQuestCard(QuestRunner runner, QuestDefinition q, QuestStatus status)
        {
            bool done = status == QuestStatus.Completed;
            var card = MakeEl("quest");
            card.EnableInClassList("quest--done", done);
            var head = MakeEl("quest__head");
            head.Add(new StatusMark(done ? MarkKind.Done : MarkKind.Active));
            head.Add(MakeLabel(q.title?.Get() ?? q.id, "quest__title"));
            head.Add(MakeLabel(KindName(q.kind), "quest__tag"));
            card.Add(head);
            int cur = done ? q.steps.Count : runner.StepIndexOf(q);
            for (int i = 0; i < q.steps.Count && i <= cur; i++)
            {
                bool stepDone = done || i < cur;
                var row = MakeEl("step");
                row.EnableInClassList("step--done", stepDone);
                row.EnableInClassList("step--current", !stepDone);
                row.Add(new StatusMark(stepDone ? MarkKind.Done : MarkKind.Active));
                row.Add(MakeLabel(q.steps[i].objective?.Get() ?? q.steps[i].id, "step__text"));
                card.Add(row);
            }
            return card;
        }

        static string KindName(string kind) => kind switch
        {
            "side" => Loc.T("VEDLEJŠÍ", "SIDE"),
            "coop" => Loc.T("KOOPERACE", "CO-OP"),
            _ => Loc.T("HLAVNÍ", "MAIN"),
        };

        // ---------------------------------------------------------------- Deník
        void BuildJournal()
        {
            var pane = MakeEl("pane");
            pane.name = "pane-journal";
            var main = MakeScroll("pane__main");
            pane.Add(main);
            _tabContent.Add(pane);
            if (_log.Count == 0)
            {
                main.Add(MakeLabel(Loc.T("Zatím žádné zápisy.", "No entries yet."), "empty"));
                return;
            }
            for (int i = _log.Count - 1; i >= 0; i--)
            {
                var row = MakeEl("log-row");
                row.Add(MakeLabel(FormatTime(_log[i].Time), "log-row__time"));
                row.Add(MakeLabel(_log[i].Text, "log-row__text"));
                main.Add(row);
            }
        }

        // ---------------------------------------------------------------- Dokumenty
        void CollectDocuments()
        {
            _docIds.Clear();
            if (_director != null)
                foreach (var kv in _director.Flags.All)
                    if (kv.Key.StartsWith("doc.", StringComparison.Ordinal) && kv.Key.Length > 4) _docIds.Add(kv.Key.Substring(4));
            if (_selDoc == null || !_docIds.Contains(_selDoc)) _selDoc = _docIds.Count > 0 ? _docIds[0] : null;
        }

        void BuildDocuments()
        {
            CollectDocuments();
            var pane = MakeEl("pane");
            pane.name = "pane-documents";
            var list = MakeScroll("list");
            pane.Add(list);
            var paper = MakeEl("paper");
            pane.Add(paper);
            _tabContent.Add(pane);

            if (_docIds.Count == 0)
            {
                list.Add(MakeLabel(Loc.T("Archiv je prázdný. Dokumenty nalezené ve světě se uloží sem.", "The archive is empty. Documents found in the world are saved here."), "empty"));
                paper.AddToClassList("paper--empty");
                return;
            }
            foreach (var id in _docIds)
            {
                DocumentTexts.TryGet(id, out var title, out _);
                var row = MakeEl("row");
                row.name = "doc-" + id;
                row.focusable = true;
                row.EnableInClassList("row--selected", id == _selDoc);
                row.Add(MakeEl("ring-badge"));
                row.Add(MakeLabel(title, "row__title"));
                var captured = id;
                row.RegisterCallback<ClickEvent>(_ => SelectDocument(captured));
                list.Add(row);
            }
            DocumentTexts.TryGet(_selDoc, out var t, out var body);
            paper.Add(MakeLabel(t, "paper__title"));
            var bodyScroll = MakeScroll("pane__main");
            bodyScroll.Add(MakeLabel(string.IsNullOrEmpty(body) ? Loc.T("(Obsah nelze přečíst.)", "(Contents unreadable.)") : body, "paper__body"));
            paper.Add(bodyScroll);
        }

        public void SelectDocument(string id)
        {
            _selDoc = id;
            if (IsTabletOpen && _tab == TabletTab.Documents) RefreshTablet();
        }

        // ---------------------------------------------------------------- Batoh
        static string CategoryName(string c) => c switch
        {
            "consumable" => Loc.T("SPOTŘEBNÍ", "CONSUMABLE"),
            "medical" => Loc.T("ZDRAVOTNÍ", "MEDICAL"),
            "quest" => Loc.T("ÚKOLOVÝ", "QUEST"),
            "resource" => Loc.T("MATERIÁL", "RESOURCE"),
            "key" => Loc.T("KLÍČ", "KEY"),
            "story" => Loc.T("PŘÍBĚH", "STORY"),
            _ => Loc.T("OSTATNÍ", "MISC"),
        };

        void CollectItems()
        {
            _items.Clear();
            if (_inventory == null) return;
            foreach (var e in _inventory.Data.Capture().items)
                _items.Add(new ItemRow { Id = e.id, Count = e.count, UnitWeight = e.unitWeight });
            _items.Sort((a, b) => string.CompareOrdinal(ItemCatalog.CategoryOf(a.Id) + ItemCatalog.NameOf(a.Id), ItemCatalog.CategoryOf(b.Id) + ItemCatalog.NameOf(b.Id)));
            _selItem = Mathf.Clamp(_selItem, 0, Mathf.Max(0, _items.Count - 1));
        }

        void BuildBackpack()
        {
            CollectItems();
            var pane = MakeEl("pane");
            pane.name = "pane-backpack";
            var main = MakeScroll("pane__main");
            pane.Add(main);
            var side = MakeEl("pane__side");
            pane.Add(side);
            _tabContent.Add(pane);

            if (_items.Count == 0) main.Add(MakeLabel(Loc.T("Batoh je prázdný.", "The backpack is empty."), "empty"));
            for (int i = 0; i < _items.Count; i++)
            {
                var it = _items[i];
                int index = i;
                var row = MakeEl("row");
                row.name = "item-" + it.Id;
                row.focusable = true;
                row.EnableInClassList("row--selected", i == _selItem);
                row.Add(MakeLabel(ItemCatalog.NameOf(it.Id), "row__title"));
                row.Add(MakeLabel(CategoryName(ItemCatalog.CategoryOf(it.Id)), "row__tag"));
                row.Add(MakeLabel("×" + it.Count, "row__count"));
                row.Add(MakeLabel((it.Count * it.UnitWeight).ToString("0.0#", CultureInfo.InvariantCulture) + " kg", "row__weight"));
                var action = MakeEl("row__action");
                row.Add(action);
                if (ItemEffects.IsConsumable(it.Id))
                {
                    var use = MakeEl("btn");
                    use.name = "use-" + it.Id;
                    use.focusable = true;
                    use.Add(MakeLabel(Loc.T("Použít", "Use"), "btn__label"));
                    string id = it.Id;
                    use.RegisterCallback<ClickEvent>(e => { UseItem(id); e.StopPropagation(); });
                    action.Add(use);
                }
                row.RegisterCallback<ClickEvent>(_ => { _selItem = index; RefreshTablet(); });
                main.Add(row);
            }

            float weight = _inventory != null ? _inventory.Data.CurrentWeightKg : 0f;
            float cap = _inventory != null ? _inventory.Data.CapacityKg : 0f;
            side.Add(MakeLabel(Loc.T("NOSNOST", "CAPACITY"), "section-caption"));
            side.Add(MakeLabel(weight.ToString("0.0", CultureInfo.InvariantCulture) + " / " + cap.ToString("0.#", CultureInfo.InvariantCulture) + " kg", "big-number"));
            var bar = MakeEl("cap-bar");
            var fill = MakeEl("cap-bar__fill");
            float pct = cap > 0f ? Mathf.Clamp01(weight / cap) : 0f;
            fill.style.width = Length.Percent(pct * 100f);
            fill.EnableInClassList("cap-bar__fill--full", pct > 0.85f);
            bar.Add(fill);
            side.Add(bar);
            side.Add(MakeLabel(Loc.T("Batoh je nutné nést. Těžší náklad zpomaluje.", "You have to carry it all. Heavier loads slow you down."), "side__meta"));
        }

        /// <summary>Použije předmět z batohu (jen spotřební), hlášku pošle do HUD a deníku.</summary>
        public bool UseItem(string itemId)
        {
            if (_needs == null) return false;
            bool ok = _needs.Consume(itemId);
            Post(_needs.LastMessage);
            RefreshNeeds();
            if (IsTabletOpen) RefreshTablet();
            return ok;
        }

        public bool UseSelectedItem()
        {
            CollectItems();
            if (_selItem < 0 || _selItem >= _items.Count) return false;
            string id = _items[_selItem].Id;
            return ItemEffects.IsConsumable(id) && UseItem(id);
        }

        // ---------------------------------------------------------------- vstup tabletu
        void HandleTabletInput(Keyboard kb, Gamepad pad)
        {
            bool close = kb != null && (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
                         || pad != null && (pad.selectButton.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame);
            if (close) { CloseTablet(); return; }

            int tabDelta = 0;
            if (kb != null) { if (kb.qKey.wasPressedThisFrame) tabDelta--; if (kb.eKey.wasPressedThisFrame) tabDelta++; }
            if (pad != null) { if (pad.leftShoulder.wasPressedThisFrame) tabDelta--; if (pad.rightShoulder.wasPressedThisFrame) tabDelta++; }
            if (tabDelta != 0)
            {
                int n = Enum.GetValues(typeof(TabletTab)).Length;
                SelectTab((TabletTab)(((int)_tab + tabDelta + n) % n));
                return;
            }

            int move = 0;
            if (kb != null) { if (kb.upArrowKey.wasPressedThisFrame) move--; if (kb.downArrowKey.wasPressedThisFrame) move++; }
            if (pad != null) { if (pad.dpad.up.wasPressedThisFrame) move--; if (pad.dpad.down.wasPressedThisFrame) move++; }
            if (move != 0) MoveSelection(move);

            bool use = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                       || pad != null && pad.buttonSouth.wasPressedThisFrame;
            if (use && _tab == TabletTab.Backpack) UseSelectedItem();
        }

        void MoveSelection(int delta)
        {
            if (_tab == TabletTab.Documents)
            {
                CollectDocuments();
                if (_docIds.Count == 0) return;
                int i = Mathf.Clamp(_docIds.IndexOf(_selDoc) + delta, 0, _docIds.Count - 1);
                SelectDocument(_docIds[i]);
            }
            else if (_tab == TabletTab.Backpack)
            {
                CollectItems();
                _selItem = Mathf.Clamp(_selItem + delta, 0, Mathf.Max(0, _items.Count - 1));
                RefreshTablet();
            }
        }
    }
}
