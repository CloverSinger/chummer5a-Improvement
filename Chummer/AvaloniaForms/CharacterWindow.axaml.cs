using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;

namespace Chummer.AvaloniaForms;

public partial class CharacterWindow : Window
{
    public CharacterWindow(CharacterFile character)
    {
        AvaloniaXamlLoader.Load(this);

        TextBlock description = this.FindControl<TextBlock>("Description");
        void RefreshIdentity()
        {
            string title = character.Alias.Length > 0 ? character.Alias : character.Name;
            Title = character.Created ? title + " — Career" : title + " — Create";
            string identity = character.Name;
            if (character.Alias.Length > 0)
                identity += " (" + character.Alias + ")";
            description.Text =
                identity + "\n" +
                character.Metatype +
                (character.Metavariant.Length == 0 ? string.Empty : " (" + character.Metavariant + ")") +
                "    " + character.Gender + "    " + character.Age + "\n" +
                "Eyes " + character.Eyes + "    Hair " + character.Hair + "    Skin " + character.Skin + "\n" +
                "Height " + character.Height + "    Weight " + character.Weight + "\n" +
                "Player " + character.PlayerName;
        }
        RefreshIdentity();

        TextBlock footer = this.FindControl<TextBlock>("Footer");
        string FooterTail()
        {
            return
                "Street Cred " + character.StreetCred + "    Notoriety " + character.Notoriety + "    Public Awareness " + character.PublicAwareness + "\n" +
                "Essence " + character.TotalEssence + "    Initiate " + character.InitiateGrade + "    Submersion " + character.SubmersionGrade +
                "    Primary Arm " + character.PrimaryArm +
                (character.GroupName.Length == 0 ? string.Empty : "    Group " + character.GroupName) +
                (character.Tradition == null ? string.Empty : "    Tradition " + character.Tradition.Field("name") + " " + character.Tradition.Field("drain")) + "\n" +
                "Walk " + character.Walk + "    Run " + character.Run + "    Sprint " + character.Sprint + "    Initiative " + InitiativeText(character) + "\n" +
                "Physical " + character.PhysicalCMFilled + "/" + character.PhysicalCM + "    Stun " + character.StunCMFilled + "/" + character.StunCM + "\n" +
                Roles(character) + "\n" +
                Priorities(character);
        }
        int karmaRemaining = Count(character.Karma);
        int attributePool = Count(character.TotalAttributes);
        int specialPool = Count(character.TotalSpecial);
        int attributeRemaining = attributePool - SumBase(character, false);
        int specialRemaining = specialPool - SumBase(character, true);
        int skillPool = Count(character.SkillPointsMaximum);
        int skillGroupPool = Count(character.SkillGroupPointsMaximum);
        int knowledgeRanks = KnowledgeRanks(character);
        int knowledgePool = KnowledgePool(character);
        int knowledgeOverflow = Math.Max(0, knowledgeRanks - knowledgePool);
        int skillRemaining = skillPool - SkillPointsSpent(character) - knowledgeOverflow;
        int skillGroupRemaining = skillGroupPool - SumNodeBase(character.SkillGroups);
        int knowledgeRemaining = Math.Max(0, knowledgePool - knowledgeRanks);
        void RefreshFooter()
        {
            footer.Text =
                "Karma " + karmaRemaining + "    Nuyen " + (character.Created ? character.Nuyen : PointText(CreationNuyen(character))) + "\n" +
                "Attributes " + attributeRemaining + " of " + attributePool +
                "    Special " + specialRemaining + " of " + specialPool + "\n" +
                (character.Created ? string.Empty :
                    "Skills " + skillRemaining + " of " + skillPool +
                    "    Skill Groups " + skillGroupRemaining + " of " + skillGroupPool +
                    "    Knowledge " + knowledgeRemaining + " of " + knowledgePool + "\n") +
                FooterTail();
        }
        void ApplyKnowledge(int rankDelta, bool poolChanged)
        {
            if (rankDelta != 0)
                knowledgeRanks += rankDelta;
            if (poolChanged)
                knowledgePool = KnowledgePool(character);
            int overflow = Math.Max(0, knowledgeRanks - knowledgePool);
            skillRemaining -= overflow - knowledgeOverflow;
            knowledgeOverflow = overflow;
            knowledgeRemaining = Math.Max(0, knowledgePool - knowledgeRanks);
            RefreshFooter();
        }
        RefreshFooter();
        void SpendKarma(int delta)
        {
            karmaRemaining -= delta;
            character.SetField("karma", karmaRemaining.ToString());
            RefreshFooter();
        }
        void SpendAttributePoints(bool special, int delta)
        {
            if (special)
                specialRemaining -= delta;
            else
                attributeRemaining -= delta;
            RefreshFooter();
        }
        void SpendSkillPoints(int delta)
        {
            skillRemaining -= delta;
            RefreshFooter();
        }
        void SpendSkillGroupPoints(int delta)
        {
            skillGroupRemaining -= delta;
            RefreshFooter();
        }

        if (!character.Created)
            ShowCreationNuyen(character, SpendKarma);
        if (character.Created)
        {
            FillMonitor(
                this.FindControl<WrapPanel>("PhysicalCM"),
                this.FindControl<TextBlock>("PhysicalCMLabel"),
                Count(character.PhysicalCM),
                Count(character.PhysicalCMOverflow),
                Count(character.PhysicalCMFilled),
                filled =>
                {
                    character.SetField("physicalcmfilled", filled.ToString());
                    RefreshFooter();
                });
            FillMonitor(
                this.FindControl<WrapPanel>("StunCM"),
                this.FindControl<TextBlock>("StunCMLabel"),
                Count(character.StunCM),
                0,
                Count(character.StunCMFilled),
                filled =>
                {
                    character.SetField("stuncmfilled", filled.ToString());
                    RefreshFooter();
                });
        }
        else
            this.FindControl<StackPanel>("ConditionTracks").IsVisible = false;

        if (character.Created)
            List(this, "AttributeList").ItemsSource = AttributeLines(character);
        else
            ShowAttributeEditor(character, SpendKarma, SpendAttributePoints, () => ApplyKnowledge(0, true));

        if (character.Created)
            List(this, "QualityList").ItemsSource = QualityLines(character);
        else
            ShowQualityEditor(character, SpendKarma);

        string[] skillCategories =
        {
            "Combat Active", "Physical Active", "Social Active", "Magical Active",
            "Pseudo-Magical Active", "Resonance Active", "Technical Active", "Vehicle Active"
        };
        string[] knowledgeCategories = { "Academic", "Interest", "Language", "Professional", "Street" };
        string[] groupOrder =
        {
            "Acting", "Athletics", "Biotech", "Close Combat", "Conjuring", "Cracking",
            "Electronics", "Enchanting", "Firearms", "Influence", "Engineering",
            "Outdoors", "Sorcery", "Stealth", "Tasking"
        };
        LoadSkillData();
        if (character.Created)
        {
            UseSkillList("SkillList", SkillItems(character.Skills, "skillcategory", skillCategories, false, skill => new SkillVisual
            {
                Skill = skill,
                Career = true,
                Created = true,
                Character = character,
                SpendKarma = SpendKarma
            }));
            AvaloniaList<SkillVisual> CareerKnowledge()
            {
                HashSet<XElement> real = new HashSet<XElement>();
                foreach (CharacterNode skill in character.KnowledgeSkills)
                    real.Add(skill.Element);
                List<CharacterNode> knowledge = new List<CharacterNode>(character.KnowledgeSkills);
                knowledge.AddRange(character.KnowsoftSkills);
                return SkillItems(knowledge, "skillcategory", knowledgeCategories, false, skill => new SkillVisual
                {
                    Skill = skill,
                    Career = true,
                    Created = true,
                    CanRemove = real.Contains(skill.Element),
                    Character = character,
                    SpendKarma = SpendKarma,
                    SpendBase = real.Contains(skill.Element) ? delta => ApplyKnowledge(delta, false) : null
                });
            }
            UseSkillList("KnowledgeList", CareerKnowledge());
            Button addCareerKnowledge = this.FindControl<Button>("AddKnowledge");
            addCareerKnowledge.IsVisible = true;
            addCareerKnowledge.Click += async (_, __) =>
            {
                string[] chosen = await AskKnowledgeSkill(knowledgeCategories);
                if (chosen == null)
                    return;
                CharacterNode added = character.AddKnowledgeSkill(chosen[0], chosen[1]);
                AvaloniaList<SkillVisual> rows = CareerKnowledge();
                UseSkillList("KnowledgeList", rows);
                if (added == null)
                    return;
                foreach (SkillVisual row in rows)
                {
                    if (row.Skill != null && row.Skill.Element == added.Element)
                    {
                        this.FindControl<ListBox>("KnowledgeList").ScrollIntoView(row);
                        break;
                    }
                }
            };

            List<string> groups = new List<string>();
            foreach (CharacterNode group in Ordered(character.SkillGroups, "name", groupOrder))
                groups.Add(group.Field("name") + "  " + group.Field("base") + " / " + group.Field("karma"));
            List(this, "SkillGroupList").ItemsSource = groups;
        }
        else
        {
            Dictionary<string, GroupRanks> groupRanks = new Dictionary<string, GroupRanks>();
            foreach (CharacterNode group in character.SkillGroups)
            {
                groupRanks[group.Field("name")] = new GroupRanks
                {
                    Base = Count(group.Field("base")),
                    Karma = Count(group.Field("karma"))
                };
            }
            foreach (KeyValuePair<string, GroupRanks> pair in groupRanks)
                LockGroupMembers(character, pair.Key, pair.Value, SpendKarma, SpendSkillPoints);
            HashSet<XElement> knowledgeElements = new HashSet<XElement>();
            foreach (CharacterNode skill in character.KnowledgeSkills)
                knowledgeElements.Add(skill.Element);
            UseSkillList("SkillList", SkillItems(character.Skills, "skillcategory", skillCategories, true, skill =>
            {
                GroupRanks group = null;
                if (groupRanks.TryGetValue(SkillGroupName(skill), out GroupRanks found))
                    group = found;
                return new SkillVisual
                {
                    Skill = skill,
                    Improve = 2,
                    Newly = 2,
                    SpendKarma = SpendKarma,
                    SpendBase = SpendSkillPoints,
                    Group = group
                };
            }));
            List<CharacterNode> knowledgeSkills = new List<CharacterNode>(character.KnowledgeSkills);
            knowledgeSkills.AddRange(character.KnowsoftSkills);
            AvaloniaList<SkillVisual> knowledgeItems = SkillItems(knowledgeSkills, "skillcategory", knowledgeCategories, true, skill => new SkillVisual
            {
                Skill = skill,
                Improve = 1,
                Newly = 1,
                CanRemove = knowledgeElements.Contains(skill.Element),
                Character = character,
                SpendKarma = SpendKarma,
                SpendBase = knowledgeElements.Contains(skill.Element) ? delta => ApplyKnowledge(delta, false) : null
            });
            foreach (SkillVisual row in knowledgeItems)
                row.Items = knowledgeItems;
            UseSkillList("KnowledgeList", knowledgeItems);
            Button addKnowledge = this.FindControl<Button>("AddKnowledge");
            addKnowledge.IsVisible = true;
            addKnowledge.Click += async (_, __) =>
            {
                string[] chosen = await AskKnowledgeSkill(knowledgeCategories);
                if (chosen == null)
                    return;
                bool native = false;
                if (chosen[1] == "Language" && NativeLanguageRoom(character, null))
                {
                    bool? answer = await AskNative(chosen[0]);
                    if (answer == null)
                        return;
                    native = answer.Value;
                }
                CharacterNode skill = character.AddKnowledgeSkill(chosen[0], chosen[1]);
                if (skill == null)
                    return;
                if (native)
                    skill.SetField("isnativelanguage", "True");
                knowledgeElements.Add(skill.Element);
                SkillVisual row = new SkillVisual
                {
                    Skill = skill,
                    Editable = true,
                    Categories = knowledgeCategories,
                    Improve = 1,
                    Newly = 1,
                    CanRemove = true,
                    Character = character,
                    SpendKarma = SpendKarma,
                    SpendBase = delta => ApplyKnowledge(delta, false),
                    Items = knowledgeItems
                };
                PlaceSkillRow(knowledgeItems, row, chosen[1]);
                this.FindControl<ListBox>("KnowledgeList").ScrollIntoView(row);
            };
            AvaloniaList<SkillVisual> groupItems = new AvaloniaList<SkillVisual>();
            groupItems.Add(new SkillVisual { Kind = SkillVisualKind.Columns });
            foreach (CharacterNode group in Ordered(character.SkillGroups, "name", groupOrder))
            {
                string name = group.Field("name");
                if (!groupRanks.TryGetValue(name, out GroupRanks ranks))
                {
                    ranks = new GroupRanks();
                    groupRanks[name] = ranks;
                }
                groupItems.Add(new SkillVisual
                {
                    Kind = SkillVisualKind.Group,
                    Skill = group,
                    Group = ranks,
                    Character = character,
                    SpendKarma = SpendKarma,
                    SpendBase = SpendSkillGroupPoints,
                    SpendMemberBase = SpendSkillPoints
                });
            }
            UseSkillList("SkillGroupList", groupItems);
        }

        ShowMartialArts(character, SpendKarma);

        ShowSpells(character, SpendKarma);
        StringBuilder mentors = new StringBuilder();
        foreach (CharacterNode mentor in character.MentorSpirits)
        {
            if (mentors.Length > 0)
                mentors.Append(", ");
            mentors.Append(mentor.Field("name"));
        }
        this.FindControl<TextBlock>("MentorLine").Text = mentors.Length == 0 ? string.Empty : "Mentor Spirit  " + mentors;
        ShowSpirits(character, SpendKarma);
        ShowFoci(character, SpendKarma, RefreshFooter);
        ShowPowers(character, RefreshFooter);
        ShowComplexForms(character, SpendKarma);
        ShowAIPrograms(character, SpendKarma);
        ShowCritterPowers(character, SpendKarma, RefreshFooter);
        RefreshLimits(character);
        ShowInitiation(character, SpendKarma, () =>
        {
            if (character.Created)
                List(this, "AttributeList").ItemsSource = AttributeLines(character);
            else
                ShowAttributeEditor(character, SpendKarma, SpendAttributePoints, () => ApplyKnowledge(0, true));
        });
        ShowCyberwares(character, () =>
        {
            RefreshFooter();
            RefreshLimits(character);
            UpdateEssenceLabel(character);
        });

        ShowGears(character, RefreshFooter);
        ShowPurchases(character, RefreshFooter, PurchaseKind.Armor);
        ShowPurchases(character, RefreshFooter, PurchaseKind.Weapon);
        ShowPurchases(character, RefreshFooter, PurchaseKind.Drug);
        ShowPurchases(character, RefreshFooter, PurchaseKind.Lifestyle);
        ShowPurchases(character, RefreshFooter, PurchaseKind.Vehicle);
        ShowContacts(character, SpendKarma);

        ShowCharacterInfo(character, RefreshIdentity, RefreshFooter);
        ShowExpenses(character, SpendKarma, RefreshFooter);

        ShowCalendar(character);

        ShowSustained(character);
        ShowMagicPages(character);
    }

    private void ShowCalendar(CharacterFile character)
    {
        ListBox list = this.FindControl<ListBox>("CalendarList");
        Button changeStart = this.FindControl<Button>("ChangeStartWeek");
        list.ItemTemplate = new FuncDataTemplate<CharacterNode>((item, _) =>
        {
            if (item == null)
                return new Panel();
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,72") };
            StackPanel text = new StackPanel { Spacing = 4 };
            text.Children.Add(new TextBlock { Text = CalendarLabel(item), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center });
            TextBox notes = new TextBox
            {
                Text = item.Field("notes"),
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                MinHeight = 64
            };
            notes.TextChanged += (_, __) =>
            {
                string next = XmlText(notes.Text);
                if (next == item.Field("notes"))
                    return;
                item.SetField("notes", next);
            };
            text.Children.Add(notes);
            AddCell(grid, text, 0);
            CharacterNode captured = item;
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Top };
            remove.Click += (_, __) =>
            {
                if (captured.Element != null)
                    captured.Element.Remove();
                BindCalendar(list, changeStart, character);
            };
            AddCell(grid, remove, 1);
            return grid;
        });
        BindCalendar(list, changeStart, character);
        this.FindControl<Button>("AddWeek").Click += (_, __) => AddCalendarWeek(list, changeStart, character);
        changeStart.Click += async (_, __) =>
        {
            CharacterNode start = OldestWeek(character);
            if (start == null)
                return;
            int year = Count(start.Field("year"));
            int week = Count(start.Field("week"));
            if (week < 1)
                week = 1;
            (int Year, int Week)? chosen = await AskCalendarStart(year, week);
            if (!chosen.HasValue)
                return;
            int diff = WeekDistance(year, week, chosen.Value.Year, chosen.Value.Week);
            if (diff == 0)
                return;
            foreach (CharacterNode entry in character.Calendar)
            {
                int entryYear = Count(entry.Field("year"));
                int entryWeek = Count(entry.Field("week")) + diff;
                NormalizeWeek(ref entryYear, ref entryWeek);
                entry.SetField("year", entryYear.ToString(System.Globalization.CultureInfo.InvariantCulture));
                entry.SetField("week", entryWeek.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            BindCalendar(list, changeStart, character);
        };
    }

    private async void AddCalendarWeek(ListBox list, Button changeStart, CharacterFile character)
    {
        int year;
        int week;
        CharacterNode latest = NewestWeek(character);
        if (latest == null)
        {
            int startYear = DateTime.UtcNow.Year + 62;
            (int Year, int Week)? chosen = await AskCalendarStart(startYear, 1);
            if (!chosen.HasValue)
                return;
            year = chosen.Value.Year;
            week = chosen.Value.Week;
        }
        else
        {
            year = Count(latest.Field("year"));
            week = Count(latest.Field("week")) + 1;
            NormalizeWeek(ref year, ref week);
        }
        character.AddCalendarWeek(year, week);
        BindCalendar(list, changeStart, character);
    }

    private static void BindCalendar(ListBox list, Button changeStart, CharacterFile character)
    {
        List<CharacterNode> weeks = new List<CharacterNode>();
        foreach (CharacterNode week in character.Calendar)
            weeks.Add(week);
        weeks.Sort(CompareWeeks);
        list.ItemsSource = weeks;
        changeStart.IsEnabled = weeks.Count > 0;
    }

    private static int CompareWeeks(CharacterNode left, CharacterNode right)
    {
        int year = Count(right.Field("year")).CompareTo(Count(left.Field("year")));
        if (year != 0)
            return year;
        return Count(right.Field("week")).CompareTo(Count(left.Field("week")));
    }

    private static CharacterNode NewestWeek(CharacterFile character)
    {
        CharacterNode newest = null;
        foreach (CharacterNode week in character.Calendar)
        {
            if (newest == null || CompareWeeks(week, newest) < 0)
                newest = week;
        }
        return newest;
    }

    private static CharacterNode OldestWeek(CharacterFile character)
    {
        CharacterNode oldest = null;
        foreach (CharacterNode week in character.Calendar)
        {
            if (oldest == null || CompareWeeks(week, oldest) > 0)
                oldest = week;
        }
        return oldest;
    }

    private static string CalendarLabel(CharacterNode week)
    {
        int year = Count(week.Field("year"));
        int number = Count(week.Field("week"));
        return year.ToString(System.Globalization.CultureInfo.InvariantCulture) + "-W" + number.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private static int WeeksInYear(int year)
    {
        if (year < 1 || year > 9999)
            return 52;
        return System.Globalization.ISOWeek.GetWeeksInYear(year);
    }

    private static void NormalizeWeek(ref int year, ref int week)
    {
        if (year == 0)
            year = 1;
        while (week < 1)
        {
            year--;
            if (year == 0)
                year = -1;
            week += WeeksInYear(year);
        }
        int weeks = WeeksInYear(year);
        while (week > weeks)
        {
            week -= weeks;
            year++;
            if (year == 0)
                year = 1;
            weeks = WeeksInYear(year);
        }
    }

    private static int WeekDistance(int fromYear, int fromWeek, int toYear, int toWeek)
    {
        int diff = toWeek - fromWeek;
        int year = fromYear;
        while (year != toYear)
        {
            if (toYear > fromYear)
            {
                diff += WeeksInYear(year);
                year++;
                if (year == 0)
                    year = 1;
            }
            else
            {
                year--;
                if (year == 0)
                    year = -1;
                diff -= WeeksInYear(year);
            }
        }
        return diff;
    }

    private async Task<(int Year, int Week)?> AskCalendarStart(int year, int week)
    {
        if (year < 2000)
            year = 2000;
        if (year > 9000)
            year = 9000;
        int weeks = WeeksInYear(year);
        if (week < 1)
            week = 1;
        if (week > weeks)
            week = weeks;
        Window dialog = new Window
        {
            Title = "Calendar",
            Width = 420,
            Height = 220,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        NumericUpDown yearBox = new NumericUpDown
        {
            Minimum = 2000,
            Maximum = 9000,
            Value = year,
            Increment = 1,
            FormatString = "0",
            MinWidth = 88
        };
        NumericUpDown weekBox = new NumericUpDown
        {
            Minimum = 1,
            Maximum = weeks,
            Value = week,
            Increment = 1,
            FormatString = "0",
            MinWidth = 88
        };
        TextBlock span = new TextBlock { TextWrapping = TextWrapping.Wrap };
        bool updating = false;
        void RefreshSpan()
        {
            if (updating)
                return;
            updating = true;
            try
            {
                int shownYear = yearBox.Value.HasValue ? (int)yearBox.Value.Value : year;
                if (shownYear < 1)
                    shownYear = 1;
                int shownWeeks = WeeksInYear(shownYear);
                int shownWeek = weekBox.Value.HasValue ? (int)weekBox.Value.Value : 1;
                if (shownWeek > shownWeeks)
                {
                    shownWeek = shownWeeks;
                    weekBox.Value = shownWeek;
                }
                if (weekBox.Maximum != shownWeeks)
                    weekBox.Maximum = shownWeeks;
                DateTime start = System.Globalization.ISOWeek.ToDateTime(shownYear, shownWeek, DayOfWeek.Monday);
                DateTime end = start.AddDays(6);
                span.Text = start.ToString("D") + " - " + end.ToString("D");
            }
            finally
            {
                updating = false;
            }
        }
        yearBox.ValueChanged += (_, __) => RefreshSpan();
        weekBox.ValueChanged += (_, __) => RefreshSpan();
        RefreshSpan();
        Button add = new Button { Content = "OK", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        StackPanel panel = new StackPanel { Margin = new Thickness(12), Spacing = 8 };
        StackPanel yearLine = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        yearLine.Children.Add(new TextBlock { Text = "Year", VerticalAlignment = VerticalAlignment.Center, MinWidth = 48 });
        yearLine.Children.Add(yearBox);
        StackPanel weekLine = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        weekLine.Children.Add(new TextBlock { Text = "Week", VerticalAlignment = VerticalAlignment.Center, MinWidth = 48 });
        weekLine.Children.Add(weekBox);
        panel.Children.Add(yearLine);
        panel.Children.Add(weekLine);
        panel.Children.Add(span);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted || !yearBox.Value.HasValue || !weekBox.Value.HasValue)
            return null;
        int chosenYear = (int)yearBox.Value.Value;
        int chosenWeek = (int)weekBox.Value.Value;
        NormalizeWeek(ref chosenYear, ref chosenWeek);
        return (chosenYear, chosenWeek);
    }

    private sealed class SustainChoice
    {
        public string Label = string.Empty;
        public string Id = string.Empty;
        public override string ToString()
        {
            return Label;
        }
    }

    private void ShowSustained(CharacterFile character)
    {
        ListBox list = this.FindControl<ListBox>("SustainedList");
        list.ItemTemplate = new FuncDataTemplate<CharacterNode>((item, _) =>
        {
            if (item == null)
                return new Panel();
            bool critter = item.Field("linkedobjecttype") == "CritterPower";
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,Auto,Auto,Auto,104") };
            AddCell(grid, new TextBlock { Text = SustainedName(character, item), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 0);
            AddCell(grid, SustainedRating(item, "force", "Force"), 1);
            AddCell(grid, SustainedRating(item, "nethits", "Net Hits"), 2);
            if (!critter)
            {
                CheckBox self = new CheckBox
                {
                    Content = "Self Sustained",
                    IsChecked = item.Field("self") != "False",
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(12, 0, 0, 0)
                };
                self.IsCheckedChanged += (_, __) =>
                {
                    bool on = self.IsChecked == true;
                    if (on == (item.Field("self") != "False"))
                        return;
                    item.SetField("self", on ? "True" : "False");
                };
                AddCell(grid, self, 3);
            }
            Button remove = new Button { Content = "Unsustain", HorizontalAlignment = HorizontalAlignment.Right };
            remove.Click += (_, __) =>
            {
                item.Element?.Remove();
                BindSustained(list, character);
            };
            AddCell(grid, remove, 4);
            return grid;
        });
        this.FindControl<Button>("SustainSpell").Click += async (_, __) => await Sustain(character.Spells, "Spell", "Sustain Spell", "This character has no spells.");
        this.FindControl<Button>("SustainComplexForm").Click += async (_, __) => await Sustain(character.ComplexForms, "ComplexForm", "Sustain Complex Form", "This character has no complex forms.");
        this.FindControl<Button>("SustainCritterPower").Click += async (_, __) => await Sustain(character.CritterPowers, "CritterPower", "Sustain Critter Power", "This character has no critter powers.");
        BindSustained(list, character);

        async Task Sustain(IEnumerable<CharacterNode> owned, string type, string title, string empty)
        {
            SustainChoice chosen = await AskSustain(owned, title, empty);
            if (chosen == null)
                return;
            character.AddSustained(chosen.Id, type);
            BindSustained(list, character);
        }
    }

    private static void BindSustained(ListBox list, CharacterFile character)
    {
        AvaloniaList<CharacterNode> items = new AvaloniaList<CharacterNode>();
        foreach (CharacterNode item in character.Sustained)
            items.Add(item);
        list.ItemsSource = items;
    }

    private static string SustainedName(CharacterFile character, CharacterNode item)
    {
        CharacterNode linked = character.FindGuid(item.Field("linkedobject"));
        if (linked == null)
        {
            string type = item.Field("linkedobjecttype");
            return type.Length == 0 ? "Sustained" : type;
        }
        string name = linked.Field("name");
        string extra = linked.Field("extra");
        if (extra.Length > 0)
            name = name.Length == 0 ? extra : name + " (" + extra + ")";
        if (name.Length == 0)
            name = item.Field("linkedobjecttype");
        return name;
    }

    private static Control SustainedRating(CharacterNode item, string field, string label)
    {
        int stored = Count(item.Field(field));
        TextBlock count = new TextBlock { Text = stored.ToString(), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
        NumericUpDown spinner = new NumericUpDown
        {
            Minimum = 0,
            Maximum = Math.Max(100, stored),
            Value = stored,
            Increment = 1,
            FormatString = "0",
            MinWidth = 88,
            VerticalAlignment = VerticalAlignment.Center
        };
        spinner.ValueChanged += (_, __) =>
        {
            if (!spinner.Value.HasValue)
                return;
            int next = (int)spinner.Value.Value;
            count.Text = next.ToString();
            if (next == Count(item.Field(field)))
                return;
            item.SetField(field, next.ToString());
        };
        return SpiritRating(label, count, spinner);
    }

    private async Task<SustainChoice> AskSustain(IEnumerable<CharacterNode> owned, string title, string empty)
    {
        List<SustainChoice> choices = new List<SustainChoice>();
        foreach (CharacterNode item in owned)
        {
            string name = item.Field("name");
            string extra = item.Field("extra");
            if (extra.Length > 0)
                name = name.Length == 0 ? extra : name + " (" + extra + ")";
            if (name.Length == 0)
                continue;
            choices.Add(new SustainChoice { Label = name, Id = item.Field("guid") });
        }
        choices.Sort((left, right) => string.Compare(left.Label, right.Label, StringComparison.OrdinalIgnoreCase));
        Window dialog = new Window
        {
            Title = title,
            Width = 420,
            Height = choices.Count == 0 ? 160 : 220,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        ComboBox list = new ComboBox { ItemsSource = choices, HorizontalAlignment = HorizontalAlignment.Stretch };
        if (choices.Count > 0)
            list.SelectedIndex = 0;
        Button add = new Button { Content = "Sustain", MinWidth = 72, IsEnabled = choices.Count > 0 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        StackPanel panel = new StackPanel { Margin = new Thickness(12), Spacing = 12 };
        if (choices.Count == 0)
            panel.Children.Add(new TextBlock { Text = empty, TextWrapping = TextWrapping.Wrap });
        else
            panel.Children.Add(list);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted)
            return null;
        return list.SelectedItem as SustainChoice;
    }

    private void ShowCharacterInfo(CharacterFile character, Action refreshIdentity, Action refreshFooter)
    {
        void Bind(string control, string field, string current, bool identity)
        {
            TextBox box = this.FindControl<TextBox>(control);
            string stored = current ?? string.Empty;
            box.Text = stored;
            box.TextChanged += (_, __) =>
            {
                string next = XmlText(box.Text);
                if (next != (box.Text ?? string.Empty))
                {
                    box.Text = next;
                    return;
                }
                if (next == stored)
                    return;
                stored = next;
                character.SetField(field, next);
                if (identity)
                    refreshIdentity();
            };
        }
        Bind("InfoName", "name", character.Name, true);
        Bind("InfoAlias", "alias", character.Alias, true);
        Bind("InfoGender", "gender", character.Gender, true);
        Bind("InfoAge", "age", character.Age, true);
        Bind("InfoEyes", "eyes", character.Eyes, true);
        Bind("InfoHair", "hair", character.Hair, true);
        Bind("InfoSkin", "skin", character.Skin, true);
        Bind("InfoHeight", "height", character.Height, true);
        Bind("InfoWeight", "weight", character.Weight, true);
        Bind("InfoPlayer", "playername", character.PlayerName, true);
        Bind("InfoConcept", "concept", character.Concept, false);
        Bind("InfoDescription", "description", character.DescriptionText, false);
        Bind("InfoBackground", "background", character.Background, false);
        Bind("InfoNotes", "notes", character.Notes, false);
        Bind("InfoGameNotes", "gamenotes", character.GameNotes, false);

        ComboBox arm = this.FindControl<ComboBox>("InfoPrimaryArm");
        List<string> arms = new List<string> { "Left", "Right" };
        string currentArm = character.PrimaryArm;
        if (currentArm.Length > 0 && currentArm != "Left" && currentArm != "Right")
            arms.Add(currentArm);
        arm.ItemsSource = arms;
        arm.SelectedItem = currentArm.Length == 0 ? null : currentArm;
        arm.SelectionChanged += (_, __) =>
        {
            string next = arm.SelectedItem as string ?? string.Empty;
            if (next == character.PrimaryArm)
                return;
            character.SetField("primaryarm", next);
            refreshFooter();
        };
    }

    private static string XmlText(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;
        StringBuilder clean = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            if (c == '\t' || c == '\n' || c == '\r' || c >= ' ')
                clean.Append(c);
        }
        return clean.ToString();
    }

    private const decimal ExpenseRate = 2000m;

    private sealed class ExpenseRow
    {
        public CharacterNode Entry;
    }

    private sealed class ExpenseDraft
    {
        public decimal Amount;
        public string Reason = string.Empty;
        public string DateText = string.Empty;
        public DateTime Date;
        public bool Refund;
        public bool ForceCareerVisible;
        public bool Exchange;
    }

    private void ShowExpenses(CharacterFile character, Action<int> spendKarma, Action refreshFooter)
    {
        ListBox karmaList = this.FindControl<ListBox>("KarmaExpenseList");
        ListBox nuyenList = this.FindControl<ListBox>("NuyenExpenseList");
        CheckBox freeKarma = this.FindControl<CheckBox>("ShowFreeKarma");
        CheckBox freeNuyen = this.FindControl<CheckBox>("ShowFreeNuyen");
        karmaList.ItemTemplate = ExpenseTemplate();
        nuyenList.ItemTemplate = ExpenseTemplate();
        void BindKarma()
        {
            BindExpenses(karmaList, character, false, freeKarma.IsChecked == true);
        }
        void BindNuyen()
        {
            BindExpenses(nuyenList, character, true, freeNuyen.IsChecked == true);
        }
        freeKarma.IsCheckedChanged += (_, __) => BindKarma();
        freeNuyen.IsCheckedChanged += (_, __) => BindNuyen();
        this.FindControl<Button>("KarmaGained").Click += async (_, __) => await AddExpense(false, false);
        this.FindControl<Button>("KarmaSpent").Click += async (_, __) => await AddExpense(false, true);
        this.FindControl<Button>("NuyenGained").Click += async (_, __) => await AddExpense(true, false);
        this.FindControl<Button>("NuyenSpent").Click += async (_, __) => await AddExpense(true, true);
        this.FindControl<Button>("KarmaEdit").Click += async (_, __) => await EditExpense(karmaList, false);
        this.FindControl<Button>("NuyenEdit").Click += async (_, __) => await EditExpense(nuyenList, true);
        karmaList.DoubleTapped += async (_, __) => await EditExpense(karmaList, false);
        nuyenList.DoubleTapped += async (_, __) => await EditExpense(nuyenList, true);
        BindKarma();
        BindNuyen();

        async Task AddExpense(bool nuyen, bool spent)
        {
            string exchange = nuyen
                ? (spent ? "Working for the People" : "Working for the Man")
                : (spent ? "Working for the Man" : "Working for the People");
            ExpenseDraft draft = await AskExpense(nuyen ? "Nuyen Change" : "Karma Change", nuyen ? "Nuyen Amount" : "Karma Amount", nuyen, false, 1, "Mission Reward", DateTime.Now.ToString("s", System.Globalization.CultureInfo.InvariantCulture), false, true, exchange);
            if (draft == null)
                return;
            decimal signed = spent ? -draft.Amount : draft.Amount;
            character.AddExpense(draft.Date, signed, draft.Reason, nuyen, draft.Refund, draft.ForceCareerVisible, nuyen ? "ImproveAttribute" : (spent ? "ManualSubtract" : "ManualAdd"), nuyen ? (spent ? "ManualSubtract" : "ManualAdd") : "AddCyberware");
            ApplyExpense(nuyen, signed);
            if (draft.Exchange)
            {
                if (nuyen)
                {
                    decimal karma = decimal.Truncate(draft.Amount / ExpenseRate);
                    decimal karmaSigned = spent ? karma : -karma;
                    character.AddExpense(draft.Date, karmaSigned, draft.Reason, false, draft.Refund, draft.ForceCareerVisible, "ManualSubtract", "AddCyberware");
                    ApplyExpense(false, karmaSigned);
                }
                else
                {
                    decimal nuyenSigned = spent ? draft.Amount * ExpenseRate : -draft.Amount * ExpenseRate;
                    character.AddExpense(draft.Date, nuyenSigned, draft.Reason, true, draft.Refund, draft.ForceCareerVisible, "ImproveAttribute", "ManualSubtract");
                    ApplyExpense(true, nuyenSigned);
                }
            }
            BindKarma();
            BindNuyen();
        }

        async Task EditExpense(ListBox list, bool nuyen)
        {
            ExpenseRow row = list.SelectedItem as ExpenseRow;
            if (row == null || row.Entry == null)
                return;
            CharacterNode entry = row.Entry;
            bool manual = ExpenseManual(entry);
            decimal current = DecimalOf(entry.Field("amount"));
            ExpenseDraft draft = await AskExpense(nuyen ? "Nuyen Change" : "Karma Change", nuyen ? "Nuyen Amount" : "Karma Amount", nuyen, true, current, entry.Field("reason"), entry.Field("date"), entry.Field("refund") == "True", manual, string.Empty);
            if (draft == null)
                return;
            if (manual && draft.Amount != current)
            {
                entry.SetField("amount", PointText(draft.Amount));
                ApplyExpense(nuyen, draft.Amount - current);
            }
            string reason = draft.Reason ?? string.Empty;
            if (reason != entry.Field("reason"))
                entry.SetField("reason", reason);
            string storedDate = entry.Field("date");
            DateTime parsedDate;
            if ((draft.DateText ?? string.Empty) != storedDate && TryExpenseDate(draft.DateText, out parsedDate))
                entry.SetField("date", parsedDate.ToString("s", System.Globalization.CultureInfo.InvariantCulture));
            if (nuyen)
                BindNuyen();
            else
                BindKarma();
        }

        void ApplyExpense(bool nuyen, decimal signed)
        {
            if (signed == 0)
                return;
            if (nuyen)
                SpendNuyen(character, signed, refreshFooter);
            else
                spendKarma(-(int)decimal.Truncate(signed));
        }
    }

    private static FuncDataTemplate<ExpenseRow> ExpenseTemplate()
    {
        return new FuncDataTemplate<ExpenseRow>((item, _) =>
        {
            if (item == null || item.Entry == null)
                return new Panel();
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("168,96,*") };
            AddCell(grid, new TextBlock { Text = ExpenseDateText(item.Entry), VerticalAlignment = VerticalAlignment.Center }, 0);
            AddCell(grid, new TextBlock { Text = ExpenseAmountText(item.Entry), VerticalAlignment = VerticalAlignment.Center }, 1);
            AddCell(grid, new TextBlock { Text = item.Entry.Field("reason"), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 2);
            return grid;
        });
    }

    private static void BindExpenses(ListBox list, CharacterFile character, bool nuyen, bool showFree)
    {
        List<CharacterNode> entries = new List<CharacterNode>();
        foreach (CharacterNode expense in character.Expenses)
        {
            bool entryNuyen = string.Equals(expense.Field("type"), "Nuyen", StringComparison.OrdinalIgnoreCase);
            if (entryNuyen != nuyen)
                continue;
            if (!showFree && DecimalOf(expense.Field("amount")) == 0)
                continue;
            entries.Add(expense);
        }
        List<int> order = new List<int>();
        for (int i = 0; i < entries.Count; i++)
            order.Add(i);
        order.Sort((left, right) =>
        {
            int compared = ExpenseWhen(entries[left]).CompareTo(ExpenseWhen(entries[right]));
            return compared != 0 ? compared : left.CompareTo(right);
        });
        AvaloniaList<ExpenseRow> items = new AvaloniaList<ExpenseRow>();
        foreach (int index in order)
            items.Add(new ExpenseRow { Entry = entries[index] });
        list.ItemsSource = items;
    }

    private static bool ExpenseManual(CharacterNode expense)
    {
        XElement undo = expense.Element == null ? null : expense.Element.Element("undo");
        if (undo == null)
            return false;
        string karma = undo.Element("karmatype") == null ? string.Empty : undo.Element("karmatype").Value;
        string nuyen = undo.Element("nuyentype") == null ? string.Empty : undo.Element("nuyentype").Value;
        if (expense.Field("type") == "Nuyen")
            return nuyen == "ManualAdd" || nuyen == "ManualSubtract";
        return karma == "ManualAdd" || karma == "ManualSubtract";
    }

    private static DateTime ExpenseWhen(CharacterNode expense)
    {
        DateTime date;
        if (DateTime.TryParseExact(expense.Field("date"), "s", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out date))
            return date;
        if (DateTime.TryParse(expense.Field("date"), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out date))
            return date;
        return DateTime.MinValue;
    }

    private static string ExpenseDateText(CharacterNode expense)
    {
        DateTime date = ExpenseWhen(expense);
        if (date == DateTime.MinValue)
            return expense.Field("date");
        return date.ToString("g");
    }

    private static string ExpenseAmountText(CharacterNode expense)
    {
        return DecimalOf(expense.Field("amount")).ToString("#,0.##", System.Globalization.CultureInfo.CurrentCulture);
    }

    private async Task<ExpenseDraft> AskExpense(string title, string amountLabel, bool nuyen, bool edit, decimal start, string reason, string dateText, bool refund, bool amountEnabled, string exchangeLabel)
    {
        Window dialog = new Window
        {
            Title = title,
            Width = 480,
            Height = edit ? 380 : 520,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        TextBlock amountText = new TextBlock { Text = PointText(start), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 36 };
        NumericUpDown amount = new NumericUpDown
        {
            Minimum = edit ? Math.Min(-9999999, start) : 1,
            Maximum = edit ? Math.Max(9999999, start) : 9999999,
            Value = start,
            Increment = 1,
            FormatString = nuyen ? "0.##" : "0",
            MinWidth = 88,
            IsEnabled = amountEnabled
        };
        amount.ValueChanged += (_, __) =>
        {
            if (amount.Value.HasValue)
                amountText.Text = PointText(amount.Value.Value);
        };
        TextBlock percentText = new TextBlock { Text = "100", FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 36 };
        NumericUpDown percent = new NumericUpDown { Minimum = 0, Maximum = 1000, Value = 100, Increment = 1, FormatString = "0.##", MinWidth = 88 };
        percent.ValueChanged += (_, __) =>
        {
            if (percent.Value.HasValue)
                percentText.Text = PointText(percent.Value.Value);
        };
        TextBox when = new TextBox { Text = dateText };
        TextBlock dateMissing = new TextBlock { Text = "Enter a date.", IsVisible = false };
        TextBox description = new TextBox { Text = reason };
        CheckBox refundBox = new CheckBox { Content = nuyen ? "Refund (does not count towards Total Career Nuyen)" : "Refund (does not count towards Total Career Karma)", IsChecked = refund, IsEnabled = !edit };
        CheckBox exchange = new CheckBox { Content = exchangeLabel, IsVisible = !edit && exchangeLabel.Length > 0 };
        CheckBox force = new CheckBox { Content = "Show in Career Karma/Nuyen", IsEnabled = false, IsVisible = !edit };
        exchange.IsCheckedChanged += (_, __) =>
        {
            bool on = exchange.IsChecked == true;
            if (on)
                description.Text = exchangeLabel;
            if (nuyen && on)
            {
                amount.Increment = ExpenseRate;
                amount.Value = ExpenseRate;
            }
            else
                amount.Increment = 1;
            force.IsEnabled = on;
            if (!on)
                force.IsChecked = false;
        };
        Button ok = new Button { Content = edit ? "OK" : "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        ok.Click += (_, __) =>
        {
            DateTime parsed;
            if (!((edit && (when.Text ?? string.Empty) == (dateText ?? string.Empty)) || TryExpenseDate(when.Text, out parsed)))
            {
                dateMissing.IsVisible = true;
                return;
            }
            dialog.Close(true);
        };
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        StackPanel panel = new StackPanel { Margin = new Thickness(12), Spacing = 8 };
        panel.Children.Add(ContactPrompt(amountLabel, amountText, amount));
        if (nuyen && !edit)
            panel.Children.Add(ContactPrompt("%", percentText, percent));
        panel.Children.Add(new TextBlock { Text = "Date" });
        panel.Children.Add(when);
        panel.Children.Add(dateMissing);
        panel.Children.Add(new TextBlock { Text = "Description" });
        panel.Children.Add(description);
        panel.Children.Add(refundBox);
        panel.Children.Add(exchange);
        panel.Children.Add(force);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted)
            return null;
        decimal value = amount.Value ?? start;
        if (!edit && nuyen)
            value = value * (percent.Value ?? 100) / 100m;
        if (!nuyen && !edit)
            value = decimal.Truncate(value);
        DateTime chosen;
        TryExpenseDate(when.Text, out chosen);
        return new ExpenseDraft
        {
            Amount = value,
            Reason = XmlText(description.Text),
            DateText = when.Text ?? string.Empty,
            Date = chosen,
            Refund = refundBox.IsChecked == true,
            ForceCareerVisible = force.IsChecked == true,
            Exchange = exchange.IsChecked == true
        };
    }

    private static bool TryExpenseDate(string text, out DateTime date)
    {
        if (DateTime.TryParseExact(text, "s", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out date))
            return true;
        if (DateTime.TryParse(text, System.Globalization.CultureInfo.CurrentCulture, System.Globalization.DateTimeStyles.None, out date))
            return true;
        return DateTime.TryParse(text, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out date);
    }

    private static bool HasAny(IEnumerable<CharacterNode> nodes)
    {
        foreach (CharacterNode node in nodes)
            return true;
        return false;
    }

    private void ShowMagicPages(CharacterFile character)
    {
        int magic = character.MagicEnabled == "True" ? FocusMagic(character) : 0;
        int resonance = character.ResonanceEnabled == "True" ? AttributeTotal(character, "RES") : 0;
        bool sprite = character.ResonanceEnabled == "True" && character.MagicEnabled != "True";
        bool spells = magic > 0 || HasAny(character.Spells);
        bool foci = magic > 0 || HasAny(character.Foci) || HasAny(character.StackedFoci);
        bool spirits = (sprite ? resonance > 0 : magic > 0) || HasAny(character.Spirits);
        bool forms = resonance > 0 || HasAny(character.ComplexForms);
        this.FindControl<TabItem>("SpellTab").IsVisible = spells;
        this.FindControl<Button>("AddSpell").IsVisible = magic > 0;
        this.FindControl<TabItem>("SpiritTab").IsVisible = spirits;
        this.FindControl<Button>("AddSpirit").IsVisible = sprite ? resonance > 0 : magic > 0;
        this.FindControl<TabItem>("FocusTab").IsVisible = foci;
        this.FindControl<Button>("AddFocus").IsVisible = magic > 0;
        bool mentor = this.FindControl<TextBlock>("MentorLine").Text.Length > 0;
        this.FindControl<TabItem>("MagicTab").IsVisible = spells || spirits || foci || mentor;
        this.FindControl<TabItem>("ComplexFormTab").IsVisible = forms;
        this.FindControl<Button>("AddComplexForm").IsVisible = resonance > 0;
        ListBox complexForms = this.FindControl<ListBox>("ComplexFormList");
        if (complexForms.ItemTemplate != null)
            BindComplexForms(complexForms, character);
    }

    private static void FillMonitor(WrapPanel panel, TextBlock label, int max, int overflow, int filled, Action<int> write)
    {
        if (overflow < 0)
            overflow = 0;
        int count = filled;
        int total = max + overflow;
        Button[] boxes = new Button[total];
        void Paint()
        {
            for (int i = 0; i < boxes.Length; i++)
                boxes[i].Background = i < count ? Brushes.Black : Brushes.White;
            label.Text = count + " / " + max;
        }
        for (int i = 0; i < total; i++)
        {
            int box = i + 1;
            Button button = new Button { Width = 28, Height = 28, Margin = new Thickness(2) };
            button.Click += (_, __) =>
            {
                count = box > count ? box : box - 1;
                write(count);
                Paint();
            };
            boxes[i] = button;
            panel.Children.Add(button);
        }
        Paint();
    }

    private static int Count(string text)
    {
        int.TryParse(text, out int value);
        return value;
    }

    private static List<string> AttributeLines(CharacterFile character)
    {
        List<string> lines = new List<string>();
        foreach (CharacterNode attribute in OrderedAttributes(character))
            lines.Add(attribute.Field("name") == "ESS" ? EssenceLine(character, attribute) : AttributeLine(attribute));
        return lines;
    }

    private static List<CharacterNode> OrderedAttributes(CharacterFile character)
    {
        List<CharacterNode> ordered = Ordered(character.Attributes, "name", new[] { "BOD", "AGI", "REA", "STR", "WIL", "LOG", "INT", "CHA" });
        for (int i = ordered.Count - 1; i >= 0; i--)
        {
            if (!AttributeShown(character, ordered[i]))
                ordered.RemoveAt(i);
        }
        return ordered;
    }

    private static bool AttributeShown(CharacterFile character, CharacterNode attribute)
    {
        string name = attribute.Field("name");
        if (name == "MAG")
            return character.MagicEnabled == "True";
        if (name == "MAGAdept")
            return character.MagicEnabled == "True" && (Count(attribute.Field("base")) > 0 || Count(attribute.Field("karma")) > 0 || Count(attribute.Field("totalvalue")) > 0);
        if (name == "RES")
            return character.ResonanceEnabled == "True";
        return true;
    }

    private static bool IsPhysicalOrMental(string name)
    {
        switch (name.ToUpperInvariant())
        {
            case "AGI":
            case "BOD":
            case "CHA":
            case "INT":
            case "LOG":
            case "REA":
            case "STR":
            case "WIL":
                return true;
            default:
                return false;
        }
    }

    private static bool AtMetatypeMaximum(CharacterNode attribute)
    {
        int maximum = Count(attribute.Field("metatypemax"));
        if (maximum <= 0)
            return false;
        int value = Count(attribute.Field("metatypemin")) + Count(attribute.Field("base")) + Count(attribute.Field("karma"));
        return value >= maximum;
    }

    private static int AttributePointCap(CharacterFile character, CharacterNode attribute, int fullCap)
    {
        if (character.Created || !IsPhysicalOrMental(attribute.Field("name")))
            return fullCap;
        if (AtMetatypeMaximum(attribute))
            return fullCap;
        string name = attribute.Field("name");
        foreach (CharacterNode other in character.Attributes)
        {
            if (other.Field("name") == name || !IsPhysicalOrMental(other.Field("name")))
                continue;
            if (AtMetatypeMaximum(other))
                return Math.Max(fullCap - 1, 0);
        }
        return fullCap;
    }

    private void ShowAttributeEditor(CharacterFile character, Action<int> spendKarma, Action<bool, int> spendAttributePoints, Action refreshKnowledge)
    {
        this.FindControl<ListBox>("AttributeList").IsVisible = false;
        this.FindControl<ScrollViewer>("AttributeEditor").IsVisible = true;
        StackPanel rows = this.FindControl<StackPanel>("AttributeRows");
        rows.Children.Clear();
        rows.Children.Add(PointHeader());
        List<Action> refreshRows = new List<Action>();
        foreach (CharacterNode attribute in OrderedAttributes(character))
        {
            int min = Count(attribute.Field("metatypemin"));
            int max = Count(attribute.Field("metatypemax"));
            string abbrev = attribute.Field("name");
            if (abbrev == "ESS")
            {
                rows.Children.Add(PointGrid("Essence", EssenceValue(character, attribute), null, null, null));
                continue;
            }
            if (abbrev == "MAG" || abbrev == "MAGAdept")
                max += Count(character.InitiateGrade);
            else if (abbrev == "RES")
                max += Count(character.SubmersionGrade);
            bool special = IsSpecial(abbrev);
            int fullCap = Math.Max(max - min, 0);
            CharacterNode captured = attribute;
            rows.Children.Add(PointRow(
                AttributeName(attribute.Field("name")),
                min + " / " + max,
                attribute,
                fullCap,
                true,
                (spentBase, spentKarma) => AttributeKarmaCost(min + spentBase, spentKarma),
                spendKarma,
                delta => spendAttributePoints(special, delta),
                null,
                () =>
                {
                    Action[] copy = new Action[refreshRows.Count];
                    refreshRows.CopyTo(copy);
                    foreach (Action refresh in copy)
                        refresh();
                    RefreshLimits(character);
                    if (abbrev == "INT" || abbrev == "LOG")
                        refreshKnowledge();
                    if (abbrev == "MAG" || abbrev == "MAGAdept" || abbrev == "RES")
                        ShowMagicPages(character);
                    if (abbrev == "CHA")
                        AdjustContactKarma(character, spendKarma);
                },
                null,
                () => AttributePointCap(character, captured, fullCap),
                refreshRows));
        }
    }

    private enum SkillVisualKind { Skill, Header, Columns, Group }

    private sealed class SkillVisual
    {
        public SkillVisualKind Kind;
        public string Text = string.Empty;
        public CharacterNode Skill;
        public bool Career;
        public bool Editable;
        public bool CanRemove;
        public bool Created;
        public int Improve = 2;
        public int Newly = 2;
        public string[] Categories;
        public Action<int> SpendKarma;
        public Action<int> SpendBase;
        public Action<int> SpendMemberBase;
        public GroupRanks Group;
        public CharacterFile Character;
        public AvaloniaList<SkillVisual> Items;
    }

    private void UseSkillList(string name, AvaloniaList<SkillVisual> items)
    {
        ListBox list = this.FindControl<ListBox>(name);
        if (list.ItemTemplate == null)
        {
            list.ItemsPanel = new FuncTemplate<Panel>(() => new VirtualizingStackPanel());
            list.ItemTemplate = new FuncDataTemplate<SkillVisual>((item, _) => SkillVisualControl(item));
            Style style = new Style(x => x.OfType<ListBoxItem>());
            style.Setters.Add(new Setter(ListBoxItem.PaddingProperty, new Thickness(4, 1)));
            style.Setters.Add(new Setter(ListBoxItem.MinHeightProperty, 0d));
            style.Setters.Add(new Setter(ListBoxItem.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
            list.Styles.Add(style);
        }
        list.ItemsSource = items;
    }

    private AvaloniaList<SkillVisual> SkillItems(IEnumerable<CharacterNode> skills, string categoryField, string[] order, bool columns, Func<CharacterNode, SkillVisual> make)
    {
        AvaloniaList<SkillVisual> items = new AvaloniaList<SkillVisual>();
        if (columns)
            items.Add(new SkillVisual { Kind = SkillVisualKind.Columns });
        List<CharacterNode> remaining = new List<CharacterNode>(skills);
        foreach (string category in order)
            AddSkillCategory(items, remaining, categoryField, category, category, make);
        while (remaining.Count > 0)
        {
            string category = remaining[0].Field(categoryField);
            AddSkillCategory(items, remaining, categoryField, category, category.Length == 0 ? "Other" : category, make);
        }
        foreach (SkillVisual item in items)
            item.Items = items;
        return items;
    }

    private static void AddSkillCategory(AvaloniaList<SkillVisual> items, List<CharacterNode> remaining, string categoryField, string category, string header, Func<CharacterNode, SkillVisual> make)
    {
        List<CharacterNode> match = new List<CharacterNode>();
        for (int i = 0; i < remaining.Count; i++)
        {
            if (remaining[i].Field(categoryField) != category)
                continue;
            match.Add(remaining[i]);
            remaining.RemoveAt(i);
            i--;
        }
        if (match.Count == 0)
            return;
        items.Add(new SkillVisual { Kind = SkillVisualKind.Header, Text = header });
        foreach (CharacterNode skill in match)
            items.Add(make(skill));
    }

    private void LockGroupMembers(CharacterFile character, string groupName, GroupRanks ranks, Action<int> spendKarma, Action<int> spendBase)
    {
        if (ranks.Base <= 0)
            return;
        foreach (CharacterNode skill in character.Skills)
        {
            if (SkillGroupName(skill) != groupName)
                continue;
            int basePoints = Count(skill.Field("base"));
            if (basePoints <= 0)
                continue;
            int karma = Count(skill.Field("karma"));
            int spent = SkillKarmaCost(basePoints, basePoints + karma, 2, 2);
            skill.SetField("base", "0");
            spendKarma(SkillKarmaCost(0, karma, 2, 2) - spent);
            if (spendBase != null)
                spendBase(-basePoints);
        }
    }

    private Control SkillVisualControl(SkillVisual item)
    {
        if (item == null)
            return new Panel();
        if (item.Kind == SkillVisualKind.Header)
            return new TextBlock { Text = item.Text, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 8, 0, 2) };
        if (item.Kind == SkillVisualKind.Columns)
            return PointHeader(true);
        if (item.Kind == SkillVisualKind.Group)
        {
            GroupRanks captured = item.Group;
            string name = item.Skill.Field("name");
            return PointRow(name, string.Empty, item.Skill, 6, false, (spentBase, spentKarma) => SkillKarmaCost(spentBase, spentBase + spentKarma, 5, 5), item.SpendKarma, item.SpendBase, null, () =>
            {
                captured.Base = Count(item.Skill.Field("base"));
                captured.Karma = Count(item.Skill.Field("karma"));
                LockGroupMembers(item.Character, name, captured, item.SpendKarma, item.SpendMemberBase);
                captured.Changed();
            });
        }
        if (item.Editable)
            return EditableKnowledgeRow(item);
        if (item.Career)
            return CareerSkillRow(item);
        StackPanel block = new StackPanel();
        bool native = IsNativeLanguage(item.Skill);
        Action<Control> remove = item.CanRemove && !native ? _ => DropKnowledge(item) : (Action<Control>)null;
        block.Children.Add(PointRow(SkillName(item.Skill), string.Empty, item.Skill, 6, false, (spentBase, spentKarma) => SkillKarmaCost(spentBase, spentBase + spentKarma, item.Improve, item.Newly), item.SpendKarma, item.SpendBase, item.Group, null, remove, null, null, native));
        if (!item.Career && item.CanRemove && IsLanguage(item.Skill))
            AddNativeBox(block, item);
        if (!native)
            AddSpecStrip(block, item.Skill, item.Created, item.SpendKarma, item.SpendBase);
        return block;
    }

    private Control CareerSkillRow(SkillVisual item)
    {
        StackPanel block = new StackPanel();
        bool native = IsNativeLanguage(item.Skill);
        Grid line = new Grid { ColumnDefinitions = ColumnDefinitions.Parse(item.CanRemove && !native ? "*,72" : "*") };
        AddCell(line, new TextBlock { Text = SkillLine(item.Character, item.Skill), VerticalAlignment = VerticalAlignment.Center }, 0);
        if (item.CanRemove && !native)
        {
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            remove.Click += (_, __) => DropKnowledge(item);
            AddCell(line, remove, 1);
        }
        block.Children.Add(line);
        if (!native)
            AddSpecStrip(block, item.Skill, item.Created, item.SpendKarma, item.SpendBase);
        return block;
    }

    private Control EditableKnowledgeRow(SkillVisual item)
    {
        CharacterNode skill = item.Skill;
        bool native = IsNativeLanguage(skill);
        StackPanel block = new StackPanel();
        Grid grid = (Grid)PointRow(skill.Field("name"), string.Empty, skill, 6, false, (spentBase, spentKarma) => SkillKarmaCost(spentBase, spentBase + spentKarma, 1, 1), item.SpendKarma, item.SpendBase, null, null, null, null, null, native);
        grid.ColumnDefinitions = ColumnDefinitions.Parse("2*,140,120,120,40");
        TextBox name = new TextBox { Text = skill.Field("name"), VerticalAlignment = VerticalAlignment.Center };
        name.TextChanged += (_, __) => skill.SetField("name", name.Text ?? string.Empty);
        ComboBox category = new ComboBox { ItemsSource = item.Categories, SelectedItem = skill.Field("skillcategory"), VerticalAlignment = VerticalAlignment.Center };
        category.SelectionChanged += (_, __) =>
        {
            string chosen = category.SelectedItem as string;
            if (string.IsNullOrEmpty(chosen) || chosen == skill.Field("skillcategory"))
                return;
            skill.SetField("skillcategory", chosen);
            skill.SetField("type", chosen);
            if (IsNativeLanguage(skill) && chosen != "Language")
                skill.SetField("isnativelanguage", "False");
            SkillVisual replacement = CopySkillVisual(item);
            if (item.Items != null)
            {
                int index = item.Items.IndexOf(item);
                if (index >= 0)
                    item.Items[index] = replacement;
            }
            PlaceSkillRow(item.Items, replacement, chosen);
        };
        ReplaceColumn(grid, 0, name);
        ReplaceColumn(grid, 1, category);
        if (!native)
        {
            grid.ColumnDefinitions = ColumnDefinitions.Parse("2*,140,120,120,40,72");
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
            remove.Click += (_, __) => DropKnowledge(item);
            AddCell(grid, remove, 5);
        }
        block.Children.Add(grid);
        if (!item.Career && IsLanguage(skill))
            AddNativeBox(block, item);
        if (!native)
            AddSpecStrip(block, skill, false, item.SpendKarma, item.SpendBase);
        return block;
    }

    private void DropKnowledge(SkillVisual item)
    {
        RefundRemovedKnowledge(item.Skill, item.SpendKarma, item.SpendBase, item.Created);
        if (item.Items == null)
            return;
        item.Items.Remove(item);
        RemoveEmptySkillHeaders(item.Items);
    }

    private static bool IsLanguage(CharacterNode skill)
    {
        return skill.Field("skillcategory") == "Language" || skill.Field("type") == "Language";
    }

    private static bool IsNativeLanguage(CharacterNode skill)
    {
        return skill.Field("isnativelanguage") == "True";
    }

    private static int NativeLanguageLimit(CharacterFile character)
    {
        foreach (CharacterNode quality in character.Qualities)
        {
            if (quality.Field("name") == "Bilingual")
                return 2;
        }
        return 1;
    }

    private static bool NativeLanguageRoom(CharacterFile character, CharacterNode skill)
    {
        int count = 0;
        foreach (CharacterNode other in character.KnowledgeSkills)
        {
            if (skill != null && other.Element == skill.Element)
                continue;
            if (IsNativeLanguage(other))
                count++;
        }
        return count < NativeLanguageLimit(character);
    }

    private static void MakeNative(CharacterNode skill, Action<int> spendKarma, Action<int> spendBase)
    {
        int basePoints = Count(skill.Field("base"));
        int karma = Count(skill.Field("karma"));
        int specs = PaidSpecs(skill);
        if (spendKarma != null)
            spendKarma(-SkillKarmaCost(basePoints, basePoints + karma, 1, 1));
        if (spendBase != null)
            spendBase(-basePoints);
        if (skill.Field("buywithkarma") == "True")
        {
            if (spendKarma != null)
                spendKarma(-7 * specs);
        }
        else if (spendBase != null)
            spendBase(-specs);
        List<CharacterNode> existing = new List<CharacterNode>();
        foreach (CharacterNode spec in skill.Children("specs", "spec"))
            existing.Add(spec);
        foreach (CharacterNode spec in existing)
        {
            if (spec.Element.Parent != null)
                spec.Element.Remove();
        }
        skill.SetField("base", "0");
        skill.SetField("karma", "0");
        skill.SetField("buywithkarma", "False");
        skill.SetField("isnativelanguage", "True");
    }

    private static SkillVisual CopySkillVisual(SkillVisual item)
    {
        return new SkillVisual
        {
            Kind = item.Kind,
            Text = item.Text,
            Skill = item.Skill,
            Career = item.Career,
            Editable = item.Editable,
            CanRemove = item.CanRemove,
            Created = item.Created,
            Improve = item.Improve,
            Newly = item.Newly,
            Categories = item.Categories,
            SpendKarma = item.SpendKarma,
            SpendBase = item.SpendBase,
            SpendMemberBase = item.SpendMemberBase,
            Group = item.Group,
            Character = item.Character,
            Items = item.Items
        };
    }

    private void RefreshKnowledgeLanguages()
    {
        ListBox list = this.FindControl<ListBox>("KnowledgeList");
        if (list == null)
            return;
        RefreshKnowledge(list.ItemsSource as AvaloniaList<SkillVisual>);
    }

    private static void RefreshKnowledge(AvaloniaList<SkillVisual> items)
    {
        if (items == null)
            return;
        for (int i = 0; i < items.Count; i++)
        {
            SkillVisual item = items[i];
            if (item.Kind == SkillVisualKind.Header || item.Kind == SkillVisualKind.Columns || item.Kind == SkillVisualKind.Group)
                continue;
            if (item.Skill == null)
                continue;
            items[i] = CopySkillVisual(item);
        }
    }

    private void AddNativeBox(StackPanel block, SkillVisual item)
    {
        CharacterNode skill = item.Skill;
        bool native = IsNativeLanguage(skill);
        CheckBox box = new CheckBox
        {
            Content = "Native",
            IsChecked = native,
            IsEnabled = item.Character == null || native || NativeLanguageRoom(item.Character, skill),
            Margin = new Thickness(0, 0, 0, 4)
        };
        bool updating = false;
        box.IsCheckedChanged += (_, __) =>
        {
            if (updating)
                return;
            bool on = box.IsChecked == true;
            if (on == IsNativeLanguage(skill))
                return;
            if (on && item.Character != null && !NativeLanguageRoom(item.Character, skill))
            {
                updating = true;
                box.IsChecked = false;
                updating = false;
                return;
            }
            if (on)
                MakeNative(skill, item.SpendKarma, item.SpendBase);
            else
                skill.SetField("isnativelanguage", "False");
            RefreshKnowledge(item.Items);
        };
        block.Children.Add(box);
    }

    private async Task<bool?> AskNative(string name)
    {
        Window dialog = new Window
        {
            Title = "Native Language",
            Width = 420,
            Height = 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        Button yes = new Button { Content = "Yes", MinWidth = 72 };
        Button no = new Button { Content = "No", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        yes.Click += (_, __) => dialog.Close(true);
        no.Click += (_, __) => dialog.Close(false);
        cancel.Click += (_, __) => dialog.Close(null);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(no);
        buttons.Children.Add(yes);
        StackPanel panel = new StackPanel { Margin = new Thickness(12), Spacing = 12 };
        panel.Children.Add(new TextBlock { Text = "Set " + name + " as a native language?", TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(buttons);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (result is bool answer)
            return answer;
        return null;
    }

    private static void PlaceSkillRow(AvaloniaList<SkillVisual> items, SkillVisual row, string category)
    {
        items.Remove(row);
        int header = -1;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].Kind == SkillVisualKind.Header && items[i].Text == category)
                header = i;
        }
        if (header < 0)
        {
            items.Add(new SkillVisual { Kind = SkillVisualKind.Header, Text = category, Items = items });
            items.Add(row);
            RemoveEmptySkillHeaders(items);
            return;
        }
        int insert = header + 1;
        while (insert < items.Count && items[insert].Kind != SkillVisualKind.Header && items[insert].Kind != SkillVisualKind.Columns)
            insert++;
        items.Insert(insert, row);
        RemoveEmptySkillHeaders(items);
    }

    private static void RemoveEmptySkillHeaders(AvaloniaList<SkillVisual> items)
    {
        for (int i = items.Count - 1; i >= 0; i--)
        {
            if (items[i].Kind != SkillVisualKind.Header)
                continue;
            bool hasSkill = i + 1 < items.Count && items[i + 1].Kind != SkillVisualKind.Header && items[i + 1].Kind != SkillVisualKind.Columns;
            if (!hasSkill)
                items.RemoveAt(i);
        }
    }

    private async System.Threading.Tasks.Task<string[]> AskKnowledgeSkill(string[] categories)
    {
        Window dialog = new Window
        {
            Title = "Knowledge Skill",
            Width = 420,
            Height = 220,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        TextBox name = new TextBox { Watermark = "Name" };
        ComboBox category = new ComboBox { ItemsSource = categories, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
        Button add = new Button { Content = "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        StackPanel panel = new StackPanel { Margin = new Thickness(12), Spacing = 8 };
        panel.Children.Add(new TextBlock { Text = "Name" });
        panel.Children.Add(name);
        panel.Children.Add(new TextBlock { Text = "Category" });
        panel.Children.Add(category);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted)
            return null;
        string skillName = name.Text == null ? string.Empty : name.Text.Trim();
        if (skillName.Length == 0)
            return null;
        string skillCategory = category.SelectedItem as string;
        if (string.IsNullOrEmpty(skillCategory))
            skillCategory = categories[0];
        return new[] { skillName, skillCategory };
    }

    private static void RefundRemovedKnowledge(CharacterNode skill, Action<int> spendKarma, Action<int> spendBase, bool created)
    {
        int basePoints = Count(skill.Field("base"));
        int karma = Count(skill.Field("karma"));
        int specs = PaidSpecs(skill);
        spendKarma(-SkillKarmaCost(basePoints, basePoints + karma, 1, 1));
        if (spendBase != null)
            spendBase(-basePoints);
        if (created || skill.Field("buywithkarma") == "True")
            spendKarma(-7 * specs);
        else if (spendBase != null)
            spendBase(-specs);
        if (skill.Element.Parent != null)
            skill.Element.Remove();
    }

    private void AddSpecStrip(StackPanel block, CharacterNode skill, bool created, Action<int> spendKarma, Action<int> spendBase)
    {
        WrapPanel strip = new WrapPanel { Margin = new Thickness(16, 0, 0, 4) };
        void Rebuild()
        {
            strip.Children.Clear();
            foreach (CharacterNode spec in skill.Children("specs", "spec"))
            {
                StackPanel chip = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 8, 2) };
                chip.Children.Add(new TextBlock { Text = spec.Field("name"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
                if (spec.Field("free") != "True")
                {
                    CharacterNode captured = spec;
                    Button remove = new Button { Content = "Remove", Padding = new Thickness(6, 2) };
                    remove.Click += (_, __) =>
                    {
                        ChargeSpec(skill, false, created, spendKarma, spendBase);
                        if (captured.Element.Parent != null)
                            captured.Element.Remove();
                        Rebuild();
                    };
                    chip.Children.Add(remove);
                }
                strip.Children.Add(chip);
            }
            Button add = new Button { Content = "Add Specialization", Margin = new Thickness(0, 0, 0, 2) };
            add.Click += async (_, __) =>
            {
                string chosen = await AskSpecialization(skill);
                if (chosen == null)
                    return;
                AddSpecElement(skill, chosen);
                ChargeSpec(skill, true, created, spendKarma, spendBase);
                Rebuild();
            };
            strip.Children.Add(add);
        }
        Rebuild();
        block.Children.Add(strip);
    }

    private async System.Threading.Tasks.Task<string> AskSpecialization(CharacterNode skill)
    {
        IReadOnlyList<string> choices = SpecChoices(skill);
        Window dialog = new Window
        {
            Title = "Specialization",
            Width = 420,
            Height = choices.Count > 0 ? 250 : 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        ComboBox known = new ComboBox { ItemsSource = choices, HorizontalAlignment = HorizontalAlignment.Stretch };
        if (choices.Count > 0)
            known.SelectedIndex = 0;
        TextBox custom = new TextBox { Watermark = "Or type a name" };
        Button add = new Button { Content = "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        StackPanel panel = new StackPanel { Margin = new Thickness(12), Spacing = 8 };
        if (choices.Count > 0)
        {
            panel.Children.Add(new TextBlock { Text = "Specialization" });
            panel.Children.Add(known);
        }
        panel.Children.Add(new TextBlock { Text = "Name" });
        panel.Children.Add(custom);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted)
            return null;
        string typed = custom.Text == null ? string.Empty : custom.Text.Trim();
        string chosen = typed.Length > 0 ? typed : known.SelectedItem as string;
        if (string.IsNullOrEmpty(chosen))
            return null;
        foreach (CharacterNode spec in skill.Children("specs", "spec"))
        {
            if (spec.Field("name") == chosen)
                return null;
        }
        return chosen;
    }

    private static void AddSpecElement(CharacterNode skill, string name)
    {
        XElement specs = skill.Element.Element("specs");
        if (specs == null)
            skill.Element.Add(specs = new XElement("specs"));
        specs.Add(new XElement("spec",
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name),
            new XElement("free", "False"),
            new XElement("expertise", "False")));
    }

    private static void ChargeSpec(CharacterNode skill, bool adding, bool created, Action<int> spendKarma, Action<int> spendBase)
    {
        int sign = adding ? 1 : -1;
        if (created || skill.Field("buywithkarma") == "True")
            spendKarma(sign * 7);
        else if (spendBase != null)
            spendBase(sign);
    }

    private static int PaidSpecs(CharacterNode skill)
    {
        int count = 0;
        foreach (CharacterNode spec in skill.Children("specs", "spec"))
        {
            if (spec.Field("free") != "True")
                count++;
        }
        return count;
    }

    private static void ReplaceColumn(Grid grid, int column, Control control)
    {
        for (int i = 0; i < grid.Children.Count; i++)
        {
            if (Grid.GetColumn(grid.Children[i]) != column)
                continue;
            grid.Children.RemoveAt(i);
            break;
        }
        AddCell(grid, control, column);
    }

    private static int AttributeKarmaCost(int starting, int karma)
    {
        if (karma <= 0)
            return 0;
        return (2 * starting + karma + 1) * karma / 2 * 5;
    }

    private static int SkillKarmaCost(int lower, int upper, int improve, int newly)
    {
        if (lower >= upper)
            return 0;
        int levels = upper * (upper + 1) / 2 - lower * (lower + 1) / 2;
        if (lower == 0)
            return (levels - 1) * improve + newly;
        return levels * improve;
    }

    private static Control PointHeader(bool wideRatings = false)
    {
        Grid grid = PointGrid("Name", "Limits", "Base", "Karma", "Total");
        grid.ColumnDefinitions = ColumnDefinitions.Parse(wideRatings ? "2*,90,120,120,40" : "2*,90,80,80,88");
        return grid;
    }

    private static bool IsSpecial(string name)
    {
        switch (name.ToUpperInvariant())
        {
            case "DEP":
            case "EDG":
            case "ESS":
            case "MAG":
            case "MAGADEPT":
            case "RES":
                return true;
            default:
                return false;
        }
    }

    private static int Unaugmented(CharacterNode attribute)
    {
        int minimum = Count(attribute.Field("metatypemin"));
        int maximum = Count(attribute.Field("metatypemax"));
        int value = minimum + Count(attribute.Field("base")) + Count(attribute.Field("karma"));
        if (value < minimum)
            value = minimum;
        if (maximum > 0 && value > maximum)
            value = maximum;
        return value;
    }

    private static int KnowledgePool(CharacterFile character)
    {
        int intuition = 0;
        int logic = 0;
        foreach (CharacterNode attribute in character.Attributes)
        {
            string name = attribute.Field("name");
            if (name == "INT")
                intuition = Unaugmented(attribute);
            else if (name == "LOG")
                logic = Unaugmented(attribute);
        }
        return (intuition + logic) * 2;
    }

    private static int KnowledgeRanks(CharacterFile character)
    {
        int sum = 0;
        foreach (CharacterNode skill in character.KnowledgeSkills)
        {
            sum += Count(skill.Field("base"));
            if (skill.Field("buywithkarma") == "True")
                continue;
            sum += PaidSpecs(skill);
        }
        return sum;
    }

    private static int SkillPointsSpent(CharacterFile character)
    {
        int sum = 0;
        foreach (CharacterNode skill in character.Skills)
        {
            sum += Count(skill.Field("base"));
            if (skill.Field("buywithkarma") == "True")
                continue;
            foreach (CharacterNode spec in skill.Children("specs", "spec"))
            {
                if (spec.Field("free") != "True")
                    sum++;
            }
        }
        return sum;
    }

    private static int SumNodeBase(IEnumerable<CharacterNode> nodes)
    {
        int sum = 0;
        foreach (CharacterNode node in nodes)
            sum += Count(node.Field("base"));
        return sum;
    }

    private static int SumBase(CharacterFile character, bool special)
    {
        int sum = 0;
        foreach (CharacterNode attribute in character.Attributes)
        {
            if (IsSpecial(attribute.Field("name")) != special)
                continue;
            if (!AttributeShown(character, attribute))
                continue;
            sum += Count(attribute.Field("base"));
        }
        return sum;
    }

    private sealed class GroupRanks
    {
        public int Base;
        public int Karma;
        public readonly List<Action> Refresh = new List<Action>();

        public void Changed()
        {
            Action[] copy = new Action[Refresh.Count];
            Refresh.CopyTo(copy);
            foreach (Action refresh in copy)
                refresh();
        }
    }

    private sealed class SkillInfo
    {
        public string Name = string.Empty;
        public string Group = string.Empty;
        public readonly List<string> Specs = new List<string>();
    }

    private static readonly object SkillDataGate = new object();
    private static volatile Dictionary<string, SkillInfo> _skillsById;
    private static Dictionary<string, SkillInfo> _skillsByName;
    private static Dictionary<string, SkillInfo> _knowledgeByName;
    private static Dictionary<string, string> _groupsByName;

    private static void LoadSkillData()
    {
        if (_skillsById != null)
            return;
        lock (SkillDataGate)
        {
            if (_skillsById != null)
                return;
            LoadSkillDataCore();
        }
    }

    private static void LoadSkillDataCore()
    {
        _skillsByName = new Dictionary<string, SkillInfo>();
        _knowledgeByName = new Dictionary<string, SkillInfo>();
        _groupsByName = new Dictionary<string, string>();
        Dictionary<string, SkillInfo> byId = new Dictionary<string, SkillInfo>(StringComparer.OrdinalIgnoreCase);
        string path = DataFilePath("skills.xml");
        if (path.Length > 0)
        {
            XElement root = XDocument.Load(path).Root;
            ReadSkillEntries(byId, root?.Element("skills"), false);
            ReadSkillEntries(byId, root?.Element("knowledgeskills"), true);
        }
        _skillsById = byId;
    }

    private static void ReadSkillEntries(Dictionary<string, SkillInfo> byId, XElement skills, bool knowledge)
    {
        if (skills == null)
            return;
        foreach (XElement skill in skills.Elements("skill"))
        {
            string id = skill.Element("id")?.Value ?? string.Empty;
            string name = skill.Element("name")?.Value ?? string.Empty;
            string group = skill.Element("skillgroup")?.Value ?? string.Empty;
            SkillInfo info = new SkillInfo { Name = name, Group = group };
            XElement specs = skill.Element("specs");
            if (specs != null)
            {
                foreach (XElement spec in specs.Elements("spec"))
                {
                    string value = spec.Value == null ? string.Empty : spec.Value.Trim();
                    if (value.Length > 0)
                        info.Specs.Add(value);
                }
            }
            if (id.Length > 0 && !byId.ContainsKey(id))
                byId.Add(id, info);
            if (name.Length == 0)
                continue;
            Dictionary<string, SkillInfo> byName = knowledge ? _knowledgeByName : _skillsByName;
            if (!byName.ContainsKey(name))
                byName.Add(name, info);
            if (!knowledge && group.Length > 0 && !_groupsByName.ContainsKey(name))
                _groupsByName.Add(name, group);
        }
    }

    private static IReadOnlyList<string> SpecChoices(CharacterNode skill)
    {
        LoadSkillData();
        if (_skillsById.TryGetValue(skill.Field("suid"), out SkillInfo byId) && byId.Specs.Count > 0)
            return byId.Specs;
        string name = SkillName(skill);
        bool knowledge = skill.Field("isknowledge") == "True" || skill.Field("type").Length > 0;
        Dictionary<string, SkillInfo> table = knowledge ? _knowledgeByName : _skillsByName;
        if (name.Length > 0 && table.TryGetValue(name, out SkillInfo byName))
            return byName.Specs;
        return new string[0];
    }

    private static string DataFilePath(string file)
    {
        DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (int i = 0; i < 6 && dir != null; i++)
        {
            string candidate = Path.Combine(dir.FullName, "data", file);
            if (File.Exists(candidate))
                return candidate;
            dir = dir.Parent;
        }
        return string.Empty;
    }

    private static string SkillName(CharacterNode skill)
    {
        LoadSkillData();
        string name = skill.Field("name");
        if (name.Length > 0)
            return name;
        if (_skillsById.TryGetValue(skill.Field("suid"), out SkillInfo info) && info.Name.Length > 0)
            return info.Name;
        return string.Empty;
    }

    private static string SkillGroupName(CharacterNode skill)
    {
        LoadSkillData();
        string name = skill.Field("name");
        if (name.Length > 0 && _groupsByName.TryGetValue(name, out string byName))
            return byName;
        if (_skillsById.TryGetValue(skill.Field("suid"), out SkillInfo info))
            return info.Group ?? string.Empty;
        return string.Empty;
    }

    private static Control PointRow(string label, string limits, CharacterNode node, int cap, bool hasTotal, Func<int, int, int> karmaCost, Action<int> spendKarma, Action<int> spendBase, GroupRanks group = null, Action changed = null, Action<Control> remove = null, Func<int> capOf = null, List<Action> refreshRows = null, bool frozen = false)
    {
        int basePoints = Count(node.Field("base"));
        int karma = Count(node.Field("karma"));
        int total = hasTotal ? Count(node.Field("totalvalue")) : basePoints + karma;
        int spent = karmaCost(basePoints, karma);
        int GroupBase()
        {
            return group != null && group.Base > 0 ? group.Base : 0;
        }
        int GroupKarma()
        {
            return group == null ? 0 : group.Karma;
        }
        TextBlock totalLabel = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        int Limit()
        {
            return capOf != null ? capOf() : cap;
        }
        NumericUpDown baseBox = Spinner(basePoints, Math.Max(Limit(), basePoints));
        NumericUpDown karmaBox = Spinner(karma, Math.Max(Limit(), karma));
        TextBlock baseNumber = hasTotal ? null : new TextBlock { FontWeight = FontWeight.Bold, MinWidth = 20, VerticalAlignment = VerticalAlignment.Center };
        TextBlock karmaNumber = hasTotal ? null : new TextBlock { FontWeight = FontWeight.Bold, MinWidth = 20, VerticalAlignment = VerticalAlignment.Center };
        bool updating = false;
        void Paint()
        {
            bool already = updating;
            updating = true;
            try
            {
                int shownBase = GroupBase() > 0 ? GroupBase() : basePoints;
                int shownKarma = karma + GroupKarma();
                int limit = Limit();
                baseBox.IsEnabled = !frozen && (group == null || group.Base <= 0);
                karmaBox.IsEnabled = !frozen;
                baseBox.Maximum = Math.Max(shownBase, GroupBase() > 0 ? shownBase : Math.Max(limit - GroupKarma() - karma, basePoints));
                karmaBox.Maximum = Math.Max(shownKarma, Math.Max(limit - shownBase, 0));
                baseBox.Value = shownBase;
                karmaBox.Value = shownKarma;
                if (baseNumber != null)
                    baseNumber.Text = shownBase.ToString();
                if (karmaNumber != null)
                    karmaNumber.Text = shownKarma.ToString();
                if (frozen)
                    totalLabel.Text = "N";
                else if (hasTotal)
                    totalLabel.Text = AttributeRatingText(node, Count(node.Field("metatypemin")) + basePoints + karma);
                else
                    totalLabel.Text = (shownBase + shownKarma).ToString();
            }
            finally
            {
                if (!already)
                    updating = false;
            }
        }
        void Apply()
        {
            if (frozen || updating)
                return;
            updating = true;
            try
            {
                int newBase = GroupBase() > 0 ? 0 : (int)(baseBox.Value ?? 0);
                int newKarma = (int)(karmaBox.Value ?? 0) - GroupKarma();
                if (newKarma < 0)
                    newKarma = 0;
                int shown = (GroupBase() > 0 ? GroupBase() : newBase) + newKarma + GroupKarma();
                int previous = (GroupBase() > 0 ? GroupBase() : basePoints) + karma + GroupKarma();
                if (shown > Limit() && shown > previous)
                {
                    Paint();
                    return;
                }
                if (newBase == basePoints && newKarma == karma)
                {
                    Paint();
                    return;
                }
                int baseDelta = newBase - basePoints;
                int delta = baseDelta + (newKarma - karma);
                int newSpent = karmaCost(newBase, newKarma);
                int karmaDelta = newSpent - spent;
                basePoints = newBase;
                karma = newKarma;
                total += delta;
                spent = newSpent;
                node.SetField("base", basePoints.ToString());
                node.SetField("karma", karma.ToString());
                spendKarma(karmaDelta);
                if (spendBase != null)
                    spendBase(baseDelta);
                if (hasTotal)
                    node.SetField("totalvalue", total.ToString());
                Paint();
                if (changed != null)
                    changed();
            }
            finally
            {
                updating = false;
            }
        }
        baseBox.ValueChanged += (_, __) => Apply();
        karmaBox.ValueChanged += (_, __) => Apply();
        void Refresh()
        {
            basePoints = Count(node.Field("base"));
            karma = Count(node.Field("karma"));
            spent = karmaCost(basePoints, karma);
            if (hasTotal)
                total = Count(node.Field("totalvalue"));
            Paint();
        }
        Grid grid = PointGrid(label, limits, null, null, null);
        if (hasTotal)
            grid.ColumnDefinitions = ColumnDefinitions.Parse("2*,90,80,80,88");
        if (baseNumber != null)
        {
            AddCell(grid, RatingReadout(baseNumber, baseBox), 2);
            AddCell(grid, RatingReadout(karmaNumber, karmaBox), 3);
        }
        else
        {
            grid.Children.Add(baseBox);
            Grid.SetColumn(baseBox, 2);
            grid.Children.Add(karmaBox);
            Grid.SetColumn(karmaBox, 3);
        }
        grid.Children.Add(totalLabel);
        Grid.SetColumn(totalLabel, 4);
        if (baseNumber != null)
            grid.ColumnDefinitions = ColumnDefinitions.Parse(remove != null ? "2*,90,120,120,40,72" : "2*,90,120,120,40");
        if (remove != null)
        {
            if (baseNumber == null)
                grid.ColumnDefinitions = ColumnDefinitions.Parse("2*,90,80,80,40,72");
            Button button = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
            button.Click += (_, __) => remove(grid);
            AddCell(grid, button, 5);
        }
        if (group != null)
        {
            group.Refresh.Add(Refresh);
            grid.DetachedFromVisualTree += (_, __) => group.Refresh.Remove(Refresh);
        }
        if (refreshRows != null)
        {
            refreshRows.Add(Refresh);
            grid.DetachedFromVisualTree += (_, __) => refreshRows.Remove(Refresh);
        }
        Refresh();
        return grid;
    }

    private static Grid PointGrid(string name, string limits, string baseText, string karmaText, string totalText)
    {
        Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("2*,90,80,80,40") };
        AddCell(grid, new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center }, 0);
        AddCell(grid, new TextBlock { Text = limits, VerticalAlignment = VerticalAlignment.Center }, 1);
        if (baseText != null)
            AddCell(grid, new TextBlock { Text = baseText, VerticalAlignment = VerticalAlignment.Center }, 2);
        if (karmaText != null)
            AddCell(grid, new TextBlock { Text = karmaText, VerticalAlignment = VerticalAlignment.Center }, 3);
        if (totalText != null)
            AddCell(grid, new TextBlock { Text = totalText, VerticalAlignment = VerticalAlignment.Center }, 4);
        return grid;
    }

    private static void AddCell(Grid grid, Control control, int column)
    {
        grid.Children.Add(control);
        Grid.SetColumn(control, column);
    }

    private static NumericUpDown Spinner(int value, int maximum)
    {
        return new NumericUpDown
        {
            Minimum = 0,
            Maximum = maximum,
            Value = value,
            Increment = 1,
            FormatString = "0",
            Width = 72,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    private static string SkillLabel(CharacterNode skill)
    {
        string specs = string.Empty;
        foreach (CharacterNode spec in skill.Children("specs", "spec"))
        {
            if (specs.Length > 0)
                specs += ", ";
            specs += spec.Field("name");
        }
        string name = SkillName(skill);
        return specs.Length == 0 ? name : name + " (" + specs + ")";
    }

    private static string AttributeRatingText(CharacterNode attribute, int natural)
    {
        string augmented = attribute.Field("totalvalue");
        if (augmented.Length == 0)
            return natural.ToString();
        decimal augmentedValue = DecimalOf(augmented);
        if (augmentedValue == natural)
            return natural.ToString();
        return natural + " (" + PointText(augmentedValue) + ")";
    }

    private static string AttributeLine(CharacterNode attribute)
    {
        int natural = Count(attribute.Field("metatypemin")) + Count(attribute.Field("base")) + Count(attribute.Field("karma"));
        return AttributeName(attribute.Field("name")) + "  " + attribute.Field("metatypemin") + "/" + attribute.Field("metatypemax") + "  " + attribute.Field("base") + "  " + AttributeRatingText(attribute, natural);
    }

    private static string EssenceLine(CharacterFile character, CharacterNode attribute)
    {
        return "Essence  " + EssenceValue(character, attribute);
    }

    private static string EssenceValue(CharacterFile character, CharacterNode attribute)
    {
        string current = character.TotalEssence;
        if (current.Length == 0)
            current = attribute.Field("metatypemax");
        string max = attribute.Field("metatypemax");
        if (max.Length == 0)
            return current;
        return current + " / " + max;
    }

    private void UpdateEssenceLabel(CharacterFile character)
    {
        CharacterNode essence = null;
        foreach (CharacterNode attribute in character.Attributes)
        {
            if (attribute.Field("name") != "ESS")
                continue;
            essence = attribute;
            break;
        }
        if (character.Created)
        {
            List(this, "AttributeList").ItemsSource = AttributeLines(character);
            return;
        }
        string text = essence == null ? character.TotalEssence : EssenceValue(character, essence);
        StackPanel rows = this.FindControl<StackPanel>("AttributeRows");
        if (rows == null)
            return;
        foreach (Control child in rows.Children)
        {
            Grid grid = child as Grid;
            if (grid == null || grid.Children.Count < 2)
                continue;
            TextBlock name = grid.Children[0] as TextBlock;
            TextBlock value = grid.Children[1] as TextBlock;
            if (name != null && value != null && name.Text == "Essence")
                value.Text = text;
        }
    }

    private static string AttributeName(string abbrev)
    {
        switch (abbrev)
        {
            case "BOD": return "Body";
            case "AGI": return "Agility";
            case "REA": return "Reaction";
            case "STR": return "Strength";
            case "WIL": return "Willpower";
            case "LOG": return "Logic";
            case "INT": return "Intuition";
            case "CHA": return "Charisma";
            case "EDG": return "Edge";
            case "MAG": return "Magic";
            case "MAGAdept": return "Magic (Adept)";
            case "RES": return "Resonance";
            case "DEP": return "Depth";
            case "ESS": return "Essence";
            default: return abbrev;
        }
    }

    private static List<CharacterNode> Ordered(IEnumerable<CharacterNode> items, string field, string[] order)
    {
        List<CharacterNode> remaining = new List<CharacterNode>(items);
        List<CharacterNode> ordered = new List<CharacterNode>();
        foreach (string name in order)
        {
            for (int i = 0; i < remaining.Count; i++)
            {
                if (remaining[i].Field(field) != name)
                    continue;
                ordered.Add(remaining[i]);
                remaining.RemoveAt(i);
                break;
            }
        }
        ordered.AddRange(remaining);
        return ordered;
    }

    private static void AddGrouped(List<string> lines, IEnumerable<CharacterNode> items, string categoryField, string[] order, Action<List<string>, CharacterNode, string> add)
    {
        List<CharacterNode> remaining = new List<CharacterNode>(items);
        foreach (string category in order)
            Take(lines, remaining, categoryField, category, category, add);
        while (remaining.Count > 0)
        {
            string category = remaining[0].Field(categoryField);
            Take(lines, remaining, categoryField, category, category.Length == 0 ? "Other" : category, add);
        }
    }

    private static void AddLocated(List<string> lines, IEnumerable<CharacterNode> locations, IEnumerable<CharacterNode> items, Action<List<string>, CharacterNode, string> add)
    {
        List<CharacterNode> remaining = new List<CharacterNode>(items);
        Take(lines, remaining, "location", string.Empty, string.Empty, add);
        List<CharacterNode> ordered = new List<CharacterNode>(locations);
        ordered.Sort((a, b) =>
        {
            int.TryParse(a.Field("sortorder"), out int left);
            int.TryParse(b.Field("sortorder"), out int right);
            return left.CompareTo(right);
        });
        foreach (CharacterNode location in ordered)
            Take(lines, remaining, "location", location.Field("guid"), location.Field("name"), add);
        while (remaining.Count > 0)
            Take(lines, remaining, "location", remaining[0].Field("location"), "Other", add);
    }

    private static void Take(List<string> lines, List<CharacterNode> remaining, string field, string value, string header, Action<List<string>, CharacterNode, string> add)
    {
        List<CharacterNode> match = new List<CharacterNode>();
        for (int i = 0; i < remaining.Count; i++)
        {
            if (remaining[i].Field(field) != value)
                continue;
            match.Add(remaining[i]);
            remaining.RemoveAt(i);
            i--;
        }
        if (match.Count == 0)
            return;
        if (header.Length > 0)
            lines.Add(header);
        string indent = header.Length == 0 ? string.Empty : "    ";
        foreach (CharacterNode item in match)
            add(lines, item, indent);
    }

    private static string Roles(CharacterFile character)
    {
        StringBuilder roles = new StringBuilder();
        AddRole(roles, "Magician", character.Magician);
        AddRole(roles, "Adept", character.Adept);
        AddRole(roles, "Technomancer", character.Technomancer);
        AddRole(roles, "AI", character.AdvancedPrograms);
        AddRole(roles, "Critter", character.Critter);
        if (character.BuildMethod.Length > 0)
        {
            if (roles.Length > 0)
                roles.Append("    ");
            roles.Append(character.BuildMethod);
        }
        return roles.ToString();
    }

    private static void AddRole(StringBuilder roles, string label, string value)
    {
        if (value != "True")
            return;
        if (roles.Length > 0)
            roles.Append(", ");
        roles.Append(label);
    }

    private static string Priorities(CharacterFile character)
    {
        StringBuilder line = new StringBuilder();
        AddPriority(line, "Metatype", character.PriorityMetatype);
        AddPriority(line, "Attributes", character.PriorityAttributes);
        AddPriority(line, "Special", character.PrioritySpecial);
        AddPriority(line, "Skills", character.PrioritySkills);
        AddPriority(line, "Resources", character.PriorityResources);
        AddPriority(line, "Talent", character.PriorityTalent);
        foreach (string skill in character.PrioritySkillChoices)
        {
            if (line.Length > 0)
                line.Append("    ");
            line.Append(skill);
        }
        return line.ToString();
    }

    private void ShowCreationNuyen(CharacterFile character, Action<int> spendKarma)
    {
        DockPanel page = this.FindControl<DockPanel>("CommonPage");
        if (page == null)
            return;
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 12) };
        DockPanel.SetDock(row, Dock.Top);
        int cap = Count(character.NuyenMaxBP);
        if (character.NuyenMaxBP.Length == 0)
            cap = 10;
        int stored = Count(character.NuyenBP);
        if (stored < 0)
            stored = 0;
        TextBlock shown = new TextBlock { Text = stored.ToString(), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
        NumericUpDown karma = new NumericUpDown
        {
            Minimum = 0,
            Maximum = Math.Max(cap, stored),
            Value = stored,
            Increment = 1,
            FormatString = "0",
            MinWidth = 88,
            VerticalAlignment = VerticalAlignment.Center
        };
        karma.ValueChanged += (_, __) =>
        {
            if (!karma.Value.HasValue)
                return;
            int next = (int)karma.Value.Value;
            shown.Text = next.ToString();
            int current = Count(character.NuyenBP);
            if (next == current)
                return;
            character.SetField("nuyenbp", next.ToString(System.Globalization.CultureInfo.InvariantCulture));
            spendKarma(next - current);
        };
        row.Children.Add(new TextBlock { Text = "Nuyen Karma", VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(shown);
        row.Children.Add(karma);
        page.Children.Insert(1, row);
    }

    private static void AddPriority(StringBuilder line, string label, string value)
    {
        if (value.Length == 0)
            return;
        if (line.Length > 0)
            line.Append("    ");
        line.Append(label);
        line.Append(" ");
        line.Append(value);
    }

    private static ListBox List(Window window, string name)
    {
        return window.FindControl<ListBox>(name);
    }

    private static List<string> Lines(IEnumerable<CharacterNode> nodes, params string[] fields)
    {
        List<string> lines = new List<string>();
        foreach (CharacterNode node in nodes)
            lines.Add(Join(node, fields));
        return lines;
    }

    private static string Join(CharacterNode node, params string[] fields)
    {
        StringBuilder line = new StringBuilder(node.Field("name"));
        foreach (string field in fields)
        {
            string value = node.Field(field);
            if (value.Length > 0)
            {
                line.Append("  ");
                line.Append(value);
            }
        }
        return line.ToString();
    }

    private static string SkillLine(CharacterFile character, CharacterNode skill)
    {
        int groupBase = 0;
        int groupKarma = 0;
        string groupName = SkillGroupName(skill);
        if (groupName.Length > 0)
        {
            foreach (CharacterNode group in character.SkillGroups)
            {
                if (group.Field("name") != groupName)
                    continue;
                groupBase = Count(group.Field("base"));
                groupKarma = Count(group.Field("karma"));
                break;
            }
        }
        if (IsNativeLanguage(skill))
            return SkillName(skill) + "  N";
        int shownBase = groupBase > 0 ? groupBase : Count(skill.Field("base"));
        int shownKarma = Count(skill.Field("karma")) + groupKarma;
        return SkillName(skill) + "  " + shownBase + " / " + shownKarma;
    }

    private sealed class CatalogItem
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public bool Magician;
        public bool Adept;
        public bool Flagged;
        public List<RequirementGroup> Requirements = new List<RequirementGroup>();

        public override string ToString()
        {
            return Name;
        }
    }

    private sealed class RequirementGroup
    {
        public bool All;
        public List<RequirementClause> Clauses = new List<RequirementClause>();
    }

    private sealed class RequirementClause
    {
        public string Kind = string.Empty;
        public string Name = string.Empty;
        public string Extra = string.Empty;
        public RequirementGroup Nested;
    }

    private sealed class RequirementFacts
    {
        public HashSet<string> Arts = new HashSet<string>();
        public HashSet<string> Qualities = new HashSet<string>();
        public Dictionary<string, HashSet<string>> QualityExtras = new Dictionary<string, HashSet<string>>();
        public HashSet<string> Metamagics = new HashSet<string>();
        public HashSet<string> Spells = new HashSet<string>();
        public HashSet<string> MartialArts = new HashSet<string>();
        public HashSet<string> CritterPowers = new HashSet<string>();
        public HashSet<string> Powers = new HashSet<string>();
        public HashSet<string> Programs = new HashSet<string>();
        public string Tradition = string.Empty;
        public string SpiritForm = string.Empty;
        public int InitiateGrade;
        public bool MagicEnabled;
    }

    private static List<CatalogItem> _metamagicCatalog;
    private static List<CatalogItem> _echoCatalog;
    private static List<CatalogItem> _artCatalog;
    private static List<CatalogItem> _enhancementCatalog;

    private void ShowInitiation(CharacterFile character, Action<int> spendKarma, Action refreshAttributes)
    {
        bool magic = character.MagicEnabled == "True";
        bool techno = !magic && character.ResonanceEnabled == "True";
        bool available = magic || techno;
        this.FindControl<StackPanel>("InitiationControls").IsVisible = available;
        CheckBox groupBox = this.FindControl<CheckBox>("InitiationGroup");
        CheckBox ordealBox = this.FindControl<CheckBox>("InitiationOrdeal");
        CheckBox schoolingBox = this.FindControl<CheckBox>("InitiationSchooling");
        groupBox.Content = techno ? "Network" : "Group";
        ordealBox.Content = techno ? "Task" : "Ordeal";
        Button add = this.FindControl<Button>("AddInitiation");
        add.Content = techno ? "Submerge" : "Initiate";
        StackPanel rows = this.FindControl<StackPanel>("InitiationRows");
        void Rebuild()
        {
            rows.Children.Clear();
            List<CharacterNode> grades = new List<CharacterNode>(character.InitiationGrades);
            grades.Sort((left, right) => Count(left.Field("grade")).CompareTo(Count(right.Field("grade"))));
            int highestMagic = 0;
            int highestResonance = 0;
            foreach (CharacterNode grade in grades)
            {
                int number = Count(grade.Field("grade"));
                if (grade.Field("res") == "True")
                    highestResonance = Math.Max(highestResonance, number);
                else
                    highestMagic = Math.Max(highestMagic, number);
            }
            foreach (CharacterNode grade in grades)
            {
                bool echo = grade.Field("res") == "True";
                rows.Children.Add(InitiationGradeBlock(character, grade, echo, echo ? highestResonance : highestMagic, spendKarma, Rebuild, refreshAttributes));
            }
        }
        add.Click += async (_, __) =>
        {
            int current = techno ? Count(character.SubmersionGrade) : Count(character.InitiateGrade);
            int next = current + 1;
            int cap = AttributeTotal(character, techno ? "RES" : "MAG");
            if (next > cap)
            {
                await Tell(techno
                    ? "Submersion grade cannot exceed Resonance."
                    : "Initiation grade cannot exceed Magic.");
                return;
            }
            bool group = groupBox.IsChecked == true;
            bool ordeal = ordealBox.IsChecked == true;
            bool schooling = schoolingBox.IsChecked == true;
            if (character.AddInitiationGrade(next, techno, group, ordeal, schooling) == null)
                return;
            spendKarma(InitiationCost(next, techno, group, ordeal, schooling));
            refreshAttributes();
            Rebuild();
        };
        Rebuild();
    }

    private Control InitiationGradeBlock(CharacterFile character, CharacterNode grade, bool techno, int highest, Action<int> spendKarma, Action rebuild, Action refreshAttributes)
    {
        bool echo = grade.Field("res") == "True";
        int number = Count(grade.Field("grade"));
        bool group = grade.Field("group") == "True";
        bool ordeal = grade.Field("ordeal") == "True";
        bool schooling = grade.Field("schooling") == "True";
        string title = (echo ? "Submersion" : "Initiation") + " " + number;
        List<string> marks = new List<string>();
        if (group)
            marks.Add(echo ? "Network" : "Group");
        if (ordeal)
            marks.Add(echo ? "Task" : "Ordeal");
        if (schooling)
            marks.Add("Schooling");
        if (marks.Count > 0)
            title += " (" + string.Join(", ", marks) + ")";
        title += "    " + InitiationCost(number, echo, group, ordeal, schooling) + " karma";
        StackPanel block = new StackPanel { Spacing = 4 };
        Grid head = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,80") };
        AddCell(head, new TextBlock { Text = title, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center }, 0);
        if (number == highest)
        {
            Button remove = new Button { Content = "Remove", HorizontalAlignment = HorizontalAlignment.Right };
            remove.Click += (_, __) =>
            {
                RemoveGradeContents(character, number, echo);
                if (grade.Element.Parent != null)
                    grade.Element.Remove();
                int left = 0;
                foreach (CharacterNode other in character.InitiationGrades)
                {
                    if ((other.Field("res") == "True") != echo)
                        continue;
                    left = Math.Max(left, Count(other.Field("grade")));
                }
                character.SetField(echo ? "submersiongrade" : "initiategrade", left.ToString());
                spendKarma(-InitiationCost(number, echo, group, ordeal, schooling));
                refreshAttributes();
                rebuild();
            };
            AddCell(head, remove, 1);
        }
        block.Children.Add(head);
        block.Children.Add(InitiationChoice(character, number, echo, echo ? "Echo" : "Metamagic", true, rebuild));
        if (!echo)
        {
            block.Children.Add(InitiationChoice(character, number, false, "Art", true, rebuild));
            block.Children.Add(InitiationChoice(character, number, false, "Enhancement", false, rebuild));
        }
        return block;
    }

    private Control InitiationChoice(CharacterFile character, int grade, bool echo, string kind, bool single, Action rebuild)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(16, 0, 0, 0) };
        List<CharacterNode> owned = OwnedForGrade(character, grade, echo, kind);
        if (owned.Count == 0)
            line.Children.Add(new TextBlock { Text = kind, VerticalAlignment = VerticalAlignment.Center });
        foreach (CharacterNode item in owned)
        {
            line.Children.Add(new TextBlock { Text = kind + "  " + item.Field("name"), VerticalAlignment = VerticalAlignment.Center });
            CharacterNode captured = item;
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            remove.Click += (_, __) =>
            {
                if (captured.Element.Parent != null)
                    captured.Element.Remove();
                rebuild();
            };
            line.Children.Add(remove);
        }
        if (!single || owned.Count == 0)
        {
            Button add = new Button { Content = "Add " + kind, VerticalAlignment = VerticalAlignment.Center };
            add.Click += async (_, __) =>
            {
                CatalogItem chosen = await AskCatalog(kind, AvailableCatalog(character, kind, echo));
                if (chosen == null)
                    return;
                if (kind == "Art")
                    character.AddArt(chosen.Id, chosen.Name, chosen.Source, chosen.Page, grade);
                else if (kind == "Enhancement")
                    character.AddEnhancement(chosen.Id, chosen.Name, chosen.Source, chosen.Page, grade);
                else
                    character.AddMetamagic(chosen.Id, chosen.Name, chosen.Source, chosen.Page, grade, echo);
                rebuild();
            };
            line.Children.Add(add);
        }
        return line;
    }

    private static List<CharacterNode> OwnedForGrade(CharacterFile character, int grade, bool echo, string kind)
    {
        List<CharacterNode> owned = new List<CharacterNode>();
        IEnumerable<CharacterNode> source = kind == "Art" ? character.Arts : kind == "Enhancement" ? character.Enhancements : character.Metamagics;
        foreach (CharacterNode item in source)
        {
            if (Count(item.Field("grade")) != grade)
                continue;
            if (kind != "Art" && kind != "Enhancement" && (item.Field("improvementsource") == "Echo") != echo)
                continue;
            owned.Add(item);
        }
        return owned;
    }

    private static void RemoveGradeContents(CharacterFile character, int grade, bool echo)
    {
        List<CharacterNode> remove = new List<CharacterNode>();
        remove.AddRange(OwnedForGrade(character, grade, echo, echo ? "Echo" : "Metamagic"));
        if (!echo)
        {
            remove.AddRange(OwnedForGrade(character, grade, false, "Art"));
            remove.AddRange(OwnedForGrade(character, grade, false, "Enhancement"));
        }
        foreach (CharacterNode item in remove)
        {
            if (item.Element.Parent != null)
                item.Element.Remove();
        }
    }

    private void RefreshLimits(CharacterFile character)
    {
        int physical = DivAwayFromZero(AttributeTotal(character, "STR") * 2 + AttributeTotal(character, "BOD") + AttributeTotal(character, "REA"), 3);
        int mental = DivAwayFromZero(AttributeTotal(character, "LOG") * 2 + AttributeTotal(character, "INT") + AttributeTotal(character, "WIL"), 3);
        int social = DivAwayFromZero(AttributeTotal(character, "CHA") * 2 + AttributeTotal(character, "WIL") + RoundedEssence(character), 3);
        List<string> lines = new List<string>();
        AddLimit(lines, character, "Physical", physical);
        AddLimit(lines, character, "Mental", mental);
        AddLimit(lines, character, "Social", social);
        AddLimit(lines, character, "Astral", Math.Max(mental, social));
        // foreach (CharacterNode modifier in character.LimitModifiers)
        // {
        //     string limit = modifier.Field("limit");
        //     if (limit == "Physical" || limit == "Mental" || limit == "Social" || limit == "Astral")
        //         continue;
        //     lines.Add("    " + LimitModifierText(modifier));
        // }
        List(this, "LimitList").ItemsSource = lines;
    }

    private static void AddLimit(List<string> lines, CharacterFile character, string name, int value)
    {
        lines.Add(name + "    " + value);
        foreach (CharacterNode modifier in character.LimitModifiers)
        {
            if (modifier.Field("limit") != name)
                continue;
            lines.Add("    " + LimitModifierText(modifier));
        }
    }

    private static string LimitModifierText(CharacterNode modifier)
    {
        string bonus = modifier.Field("bonus");
        string shown = bonus;
        if (int.TryParse(bonus, out int value))
            shown = value >= 0 ? "+" + value : value.ToString();
        string text = modifier.Field("name") + " [" + shown + "]";
        string condition = modifier.Field("condition");
        if (condition.Length > 0)
            text += " (" + condition + ")";
        return text;
    }

    private static int RoundedEssence(CharacterFile character)
    {
        if (!decimal.TryParse(character.TotalEssence, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out decimal essence)
            && !decimal.TryParse(character.TotalEssence, out essence))
            return 0;
        return (int)(essence >= 0 ? decimal.Ceiling(essence) : decimal.Floor(essence));
    }

    private static int DivAwayFromZero(int value, int divisor)
    {
        if (value == 0 || divisor == 0)
            return 0;
        int parityA = value > 0 ? 1 : -1;
        int parityB = divisor > 0 ? 1 : -1;
        return (value - parityA + parityA * parityB * divisor) / divisor;
    }

    private static string InitiativeText(CharacterFile character)
    {
        int score = AttributeTotal(character, "REA") + AttributeTotal(character, "INT") + WoundModifier(character);
        if (score < 0)
            score = 0;
        return score + " + " + InitiativeDiceCount(character) + "d6";
    }

    private sealed class DiceGrant
    {
        public string Unique = string.Empty;
        public string Formula = string.Empty;
        public bool Add;
    }

    private sealed class DiceSource
    {
        public List<DiceGrant> Normal = new List<DiceGrant>();
        public List<DiceGrant> Wireless = new List<DiceGrant>();
    }

    private struct DiceBonus
    {
        public string Unique;
        public decimal Value;
    }

    private static Dictionary<string, DiceSource> _diceById;
    private static Dictionary<string, DiceSource> _diceByName;
    private static readonly string[] CyberwareKinds = { "Cyberware", "Bioware" };
    private static readonly string[] BiowareKinds = { "Bioware", "Cyberware" };
    private static readonly string[] PowerKinds = { "Power" };
    private static readonly string[] QualityKinds = { "Quality" };
    private static readonly string[] CritterKinds = { "CritterPower" };
    private static readonly string[] MetamagicKinds = { "Metamagic", "Echo" };

    private static int InitiativeDiceCount(CharacterFile character)
    {
        int dice = Count(character.InitiativeDice);
        if (dice < 1)
            dice = 1;
        List<DiceBonus> passes = new List<DiceBonus>();
        List<DiceBonus> adds = new List<DiceBonus>();
        HashSet<string> covered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (CharacterNode ware in character.Cyberwares)
        {
            string[] kinds = ware.Field("improvementsource") == "Bioware" ? BiowareKinds : CyberwareKinds;
            AddOwnedDice(ware, kinds, passes, adds, covered, true);
        }
        foreach (CharacterNode power in character.Powers)
            AddOwnedDice(power, PowerKinds, passes, adds, covered, false);
        foreach (CharacterNode quality in character.Qualities)
            AddOwnedDice(quality, QualityKinds, passes, adds, covered, false);
        foreach (CharacterNode power in character.CritterPowers)
            AddOwnedDice(power, CritterKinds, passes, adds, covered, false);
        foreach (CharacterNode metamagic in character.Metamagics)
            AddOwnedDice(metamagic, MetamagicKinds, passes, adds, covered, false);
        foreach (CharacterNode improvement in character.Improvements)
        {
            string type = improvement.Field("improvementttype");
            bool add = type == "InitiativeDiceAdd";
            if (!add && type != "InitiativeDice")
                continue;
            string enabled = improvement.Field("enabled");
            if (enabled == "0" || string.Equals(enabled, "False", StringComparison.OrdinalIgnoreCase))
                continue;
            string source = improvement.Field("sourcename");
            if (source.Length > 0)
            {
                if (covered.Contains(source))
                    continue;
                if (character.FindGuid(source) == null)
                    continue;
            }
            decimal value = DecimalOf(improvement.Field("val"));
            if (value == 0)
                continue;
            (add ? adds : passes).Add(new DiceBonus { Unique = improvement.Field("unique"), Value = value });
        }
        dice += (int)decimal.Round(FoldDice(passes), 0, MidpointRounding.AwayFromZero);
        dice += (int)decimal.Round(FoldDice(adds), 0, MidpointRounding.AwayFromZero);
        if (dice > 5)
            dice = 5;
        if (dice < 1)
            dice = 1;
        return dice;
    }

    private static void AddOwnedDice(CharacterNode item, string[] kinds, List<DiceBonus> passes, List<DiceBonus> adds, HashSet<string> covered, bool children)
    {
        string guid = item.Field("guid");
        if (guid.Length == 0 || !covered.Contains(guid))
        {
            DiceSource source = DiceCatalog(item, kinds);
            if (source != null)
            {
                List<DiceGrant> grants = item.Field("wirelesson") == "True" && source.Wireless.Count > 0 ? source.Wireless : source.Normal;
                int rating = Count(item.Field("rating"));
                if (rating < 1)
                    rating = 1;
                bool any = false;
                foreach (DiceGrant grant in grants)
                {
                    decimal value = CyberwareFormula(grant.Formula, rating);
                    if (value == 0)
                        continue;
                    (grant.Add ? adds : passes).Add(new DiceBonus { Unique = grant.Unique, Value = value });
                    any = true;
                }
                if (any && guid.Length > 0)
                    covered.Add(guid);
            }
        }
        if (!children)
            return;
        string[] childKinds = item.Field("improvementsource") == "Bioware" ? BiowareKinds : CyberwareKinds;
        foreach (CharacterNode child in item.Children("children", "cyberware"))
        {
            string[] next = child.Field("improvementsource") == "Bioware" ? BiowareKinds : childKinds;
            AddOwnedDice(child, next, passes, adds, covered, true);
        }
    }

    private static decimal FoldDice(List<DiceBonus> bonuses)
    {
        decimal baseline = 0;
        decimal max0 = decimal.MinValue;
        bool has0 = false;
        decimal sumNeg = 0;
        decimal maxNeg = decimal.MinValue;
        bool hasNeg = false;
        decimal sum1 = 0;
        bool has1 = false;
        Dictionary<string, decimal> otherMax = new Dictionary<string, decimal>();
        foreach (DiceBonus bonus in bonuses)
        {
            if (bonus.Unique.Length == 0)
            {
                baseline += bonus.Value;
                continue;
            }
            if (bonus.Unique == "precedence0")
            {
                has0 = true;
                if (bonus.Value > max0)
                    max0 = bonus.Value;
            }
            else if (bonus.Unique == "precedence-1")
            {
                hasNeg = true;
                sumNeg += bonus.Value;
                if (bonus.Value > maxNeg)
                    maxNeg = bonus.Value;
            }
            else if (bonus.Unique == "precedence1")
            {
                has1 = true;
                sum1 += bonus.Value;
            }
            else if (!otherMax.TryGetValue(bonus.Unique, out decimal current) || bonus.Value > current)
                otherMax[bonus.Unique] = bonus.Value;
        }
        decimal result = baseline;
        if (has0)
        {
            decimal candidate = max0 + sumNeg;
            if (candidate > result)
                result = candidate;
        }
        else if (has1)
        {
            decimal candidate = sum1 + sumNeg;
            if (candidate > result)
                result = candidate;
        }
        else
        {
            foreach (decimal value in otherMax.Values)
                result += value;
            if (hasNeg)
                result += maxNeg;
        }
        return result;
    }

    private static DiceSource DiceCatalog(CharacterNode item, string[] kinds)
    {
        if (_diceById == null)
            LoadDiceCatalog();
        string id = item.Field("sourceid");
        if (id.Length > 0 && _diceById.TryGetValue(id, out DiceSource byId))
            return byId;
        string name = item.Field("name");
        if (name.Length == 0)
            return null;
        foreach (string kind in kinds)
        {
            if (_diceByName.TryGetValue(kind + "\0" + name, out DiceSource byName))
                return byName;
        }
        return null;
    }

    private static void LoadDiceCatalog()
    {
        _diceById = new Dictionary<string, DiceSource>(StringComparer.OrdinalIgnoreCase);
        _diceByName = new Dictionary<string, DiceSource>(StringComparer.OrdinalIgnoreCase);
        ReadDiceFile("cyberware.xml", "cyberwares", "cyberware", "Cyberware");
        ReadDiceFile("bioware.xml", "biowares", "bioware", "Bioware");
        ReadDiceFile("powers.xml", "powers", "power", "Power");
        ReadDiceFile("qualities.xml", "qualities", "quality", "Quality");
        ReadDiceFile("critterpowers.xml", "powers", "power", "CritterPower");
        ReadDiceFile("metamagic.xml", "metamagics", "metamagic", "Metamagic");
        ReadDiceFile("echoes.xml", "echoes", "echo", "Echo");
    }

    private static void ReadDiceFile(string file, string container, string itemName, string kind)
    {
        string path = DataFilePath(file);
        if (path.Length == 0)
            return;
        XElement root;
        try
        {
            root = XDocument.Load(path).Root?.Element(container);
        }
        catch (System.Xml.XmlException)
        {
            return;
        }
        catch (IOException)
        {
            return;
        }
        if (root == null)
            return;
        foreach (XElement item in root.Elements(itemName))
        {
            List<DiceGrant> normal = DiceGrantsIn(item.Element("bonus"));
            List<DiceGrant> wireless = DiceGrantsIn(item.Element("wirelessbonus"));
            if (wireless.Count == 0)
                wireless = DiceGrantsIn(item.Element("wirelesspairbonus"));
            if (normal.Count == 0 && wireless.Count == 0)
                continue;
            DiceSource source = new DiceSource { Normal = normal, Wireless = wireless };
            string id = item.Element("id")?.Value?.Trim() ?? string.Empty;
            if (id.Length > 0)
                _diceById[id] = source;
            string name = item.Element("name")?.Value?.Trim() ?? string.Empty;
            if (name.Length > 0)
                _diceByName[kind + "\0" + name] = source;
        }
    }

    private static List<DiceGrant> DiceGrantsIn(XElement bonus)
    {
        List<DiceGrant> grants = new List<DiceGrant>();
        if (bonus == null)
            return grants;
        foreach (XElement child in bonus.Elements())
        {
            string name = child.Name.LocalName;
            bool add = name == "initiativediceadd" || name == "initiativepassadd";
            if (!add && name != "initiativedice" && name != "initiativepass")
                continue;
            string precedence = child.Attribute("precedence")?.Value?.Trim() ?? string.Empty;
            grants.Add(new DiceGrant
            {
                Unique = precedence.Length == 0 ? string.Empty : "precedence" + precedence,
                Formula = child.Value.Trim(),
                Add = add
            });
        }
        return grants;
    }

    private static int WoundModifier(CharacterFile character)
    {
        int physical = Count(character.PhysicalCMFilled);
        int stun = Count(character.StunCMFilled);
        int physicalMax = Count(character.PhysicalCM);
        int stunMax = Count(character.StunCM);
        if (physicalMax > 0 && physical > physicalMax)
            physical = physicalMax;
        if (stunMax > 0 && stun > stunMax)
            stun = stunMax;
        int penalty = 0;
        if (physical > 0)
            penalty -= physical / 3;
        if (stun > 0)
            penalty -= stun / 3;
        return penalty;
    }

    private static int AttributeTotal(CharacterFile character, string abbrev)
    {
        foreach (CharacterNode attribute in character.Attributes)
        {
            if (attribute.Field("name") == abbrev)
                return Count(attribute.Field("totalvalue"));
        }
        return 0;
    }

    private static int InitiationCost(int grade, bool techno, bool group, bool ordeal, bool schooling)
    {
        decimal cost = 10 + grade * 3;
        decimal multiplier = 1m;
        if (group)
            multiplier -= 0.1m;
        if (ordeal)
            multiplier -= techno ? 0.2m : 0.1m;
        if (schooling)
            multiplier -= 0.1m;
        if (multiplier < 0)
            multiplier = 0;
        decimal amount = cost * multiplier;
        return (int)(amount >= 0 ? decimal.Ceiling(amount) : decimal.Floor(amount));
    }

    private List<CatalogItem> AvailableCatalog(CharacterFile character, string kind, bool echo)
    {
        LoadInitiationData();
        List<CatalogItem> source = kind == "Art" ? _artCatalog : kind == "Enhancement" ? _enhancementCatalog : echo ? _echoCatalog : _metamagicCatalog;
        HashSet<string> owned = new HashSet<string>();
        IEnumerable<CharacterNode> existing = kind == "Art" ? character.Arts : kind == "Enhancement" ? character.Enhancements : character.Metamagics;
        foreach (CharacterNode item in existing)
        {
            if (item.Field("name").Length > 0)
                owned.Add(item.Field("name"));
        }
        bool magician = character.Magician == "True";
        bool adept = character.Adept == "True";
        RequirementFacts facts = null;
        if (kind != "Art" && kind != "Enhancement" && !echo)
            facts = RequirementFactsFor(character, magician, adept, owned);
        List<CatalogItem> available = new List<CatalogItem>();
        foreach (CatalogItem item in source)
        {
            if (owned.Contains(item.Name))
                continue;
            if (facts != null && item.Flagged && !(magician && item.Magician) && !(adept && item.Adept))
                continue;
            if (facts != null && !MeetsRequirements(item, facts))
                continue;
            available.Add(item);
        }
        available.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
        return available;
    }

    private static void LoadInitiationData()
    {
        if (_metamagicCatalog != null)
            return;
        _metamagicCatalog = ReadCatalog("metamagic.xml", "metamagics", "metamagic");
        _echoCatalog = ReadCatalog("echoes.xml", "echoes", "echo");
        _artCatalog = ReadCatalog("metamagic.xml", "arts", "art");
        _enhancementCatalog = ReadCatalog("powers.xml", "enhancements", "enhancement");
    }

    private static List<CatalogItem> ReadCatalog(string file, string container, string itemName)
    {
        List<CatalogItem> items = new List<CatalogItem>();
        string path = DataFilePath(file);
        if (path.Length == 0)
            return items;
        XElement root = XDocument.Load(path).Root?.Element(container);
        if (root == null)
            return items;
        foreach (XElement item in root.Elements(itemName))
        {
            string name = item.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            CatalogItem info = new CatalogItem
            {
                Id = item.Element("id")?.Value ?? string.Empty,
                Name = name,
                Source = item.Element("source")?.Value ?? string.Empty,
                Page = item.Element("page")?.Value ?? string.Empty
            };
            XElement magician = item.Element("magician");
            XElement adept = item.Element("adept");
            info.Flagged = magician != null || adept != null;
            info.Magician = magician != null && magician.Value == "True";
            info.Adept = adept != null && adept.Value == "True";
            XElement required = item.Element("required");
            if (required != null)
            {
                foreach (XElement group in required.Elements())
                {
                    if (group.Name.LocalName != "allof" && group.Name.LocalName != "oneof")
                        continue;
                    info.Requirements.Add(ReadRequirementGroup(group, group.Name.LocalName == "allof"));
                }
            }
            items.Add(info);
        }
        return items;
    }

    private static RequirementGroup ReadRequirementGroup(XElement group, bool all)
    {
        RequirementGroup requirement = new RequirementGroup { All = all };
        foreach (XElement clause in group.Elements())
        {
            RequirementClause parsed = new RequirementClause { Kind = clause.Name.LocalName };
            if (clause.Name.LocalName == "group" || clause.Name.LocalName == "grouponeof")
                parsed.Nested = ReadRequirementGroup(clause, clause.Name.LocalName == "group");
            else
            {
                parsed.Name = clause.Value == null ? string.Empty : clause.Value.Trim();
                parsed.Extra = clause.Attribute("extra")?.Value ?? string.Empty;
                if (parsed.Name.Length == 0 && clause.Name.LocalName != "magenabled")
                    continue;
            }
            requirement.Clauses.Add(parsed);
        }
        return requirement;
    }

    private static RequirementFacts RequirementFactsFor(CharacterFile character, bool magician, bool adept, HashSet<string> metamagics)
    {
        RequirementFacts facts = new RequirementFacts
        {
            Metamagics = metamagics,
            InitiateGrade = Count(character.InitiateGrade),
            MagicEnabled = character.MagicEnabled == "True"
        };
        AddNames(facts.Arts, character.Arts);
        AddNames(facts.Spells, character.Spells);
        AddNames(facts.MartialArts, character.MartialArts);
        AddNames(facts.CritterPowers, character.CritterPowers);
        AddNames(facts.Powers, character.Powers);
        AddNames(facts.Programs, character.AIPrograms);
        foreach (CharacterNode quality in character.Qualities)
        {
            string name = quality.Field("name");
            if (name.Length == 0)
                continue;
            facts.Qualities.Add(name);
            string extra = quality.Field("extra");
            if (extra.Length == 0)
                continue;
            if (!facts.QualityExtras.TryGetValue(name, out HashSet<string> extras))
                facts.QualityExtras.Add(name, extras = new HashSet<string>());
            extras.Add(extra);
        }
        if (magician && adept)
            facts.Qualities.Add("Mystic Adept");
        else if (adept)
            facts.Qualities.Add("Adept");
        CharacterNode tradition = character.Tradition;
        if (tradition != null)
        {
            facts.Tradition = tradition.Field("name");
            facts.SpiritForm = tradition.Field("spiritform");
        }
        return facts;
    }

    private static void AddNames(HashSet<string> names, IEnumerable<CharacterNode> nodes)
    {
        foreach (CharacterNode node in nodes)
        {
            if (node.Field("name").Length > 0)
                names.Add(node.Field("name"));
        }
    }

    private static bool MeetsRequirements(CatalogItem item, RequirementFacts facts)
    {
        foreach (RequirementGroup requirement in item.Requirements)
        {
            if (!RequirementGroupMet(requirement, facts))
                return false;
        }
        return true;
    }

    private static bool RequirementGroupMet(RequirementGroup requirement, RequirementFacts facts)
    {
        if (requirement.All)
        {
            foreach (RequirementClause clause in requirement.Clauses)
            {
                if (!RequirementClauseMet(clause, facts))
                    return false;
            }
            return true;
        }
        foreach (RequirementClause clause in requirement.Clauses)
        {
            if (RequirementClauseMet(clause, facts))
                return true;
        }
        return false;
    }

    private static bool RequirementClauseMet(RequirementClause clause, RequirementFacts facts)
    {
        if (clause.Nested != null)
            return RequirementGroupMet(clause.Nested, facts);
        switch (clause.Kind)
        {
            case "art":
                return facts.Arts.Contains(clause.Name);
            case "quality":
                if (!facts.Qualities.Contains(clause.Name))
                    return false;
                return clause.Extra.Length == 0 || facts.QualityExtras.TryGetValue(clause.Name, out HashSet<string> extras) && extras.Contains(clause.Extra);
            case "metamagic":
                return facts.Metamagics.Contains(clause.Name);
            case "spell":
                return facts.Spells.Contains(clause.Name);
            case "tradition":
                return facts.Tradition == clause.Name;
            case "initiategrade":
                return facts.InitiateGrade >= Count(clause.Name);
            case "martialart":
                return facts.MartialArts.Contains(clause.Name);
            case "critterpower":
                return facts.CritterPowers.Contains(clause.Name);
            case "power":
                return facts.Powers.Contains(clause.Name);
            case "program":
                return facts.Programs.Contains(clause.Name);
            case "traditionspiritform":
                return facts.SpiritForm == clause.Name;
            case "magenabled":
                return facts.MagicEnabled;
            default:
                return false;
        }
    }

    private async Task<CatalogItem> AskCatalog(string title, IReadOnlyList<CatalogItem> items)
    {
        if (items.Count == 0)
        {
            await Tell("Nothing available to add.");
            return null;
        }
        Window dialog = new Window
        {
            Title = title,
            Width = 420,
            Height = 480,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        TextBox filter = new TextBox { Watermark = "Filter" };
        ListBox choices = new ListBox();
        void RefreshChoices()
        {
            string text = filter.Text == null ? string.Empty : filter.Text.Trim();
            List<CatalogItem> match = new List<CatalogItem>();
            foreach (CatalogItem item in items)
            {
                if (text.Length > 0 && item.Name.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                match.Add(item);
            }
            choices.ItemsSource = match;
        }
        filter.TextChanged += (_, __) => RefreshChoices();
        RefreshChoices();
        Button add = new Button { Content = "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        DockPanel panel = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(filter, Dock.Top);
        filter.Margin = new Thickness(0, 0, 0, 8);
        DockPanel.SetDock(buttons, Dock.Bottom);
        panel.Children.Add(filter);
        panel.Children.Add(buttons);
        panel.Children.Add(choices);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted)
            return null;
        return choices.SelectedItem as CatalogItem;
    }

    private async Task Tell(string text)
    {
        Window dialog = new Window
        {
            Title = "Initiation",
            Width = 420,
            Height = 160,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        Button close = new Button { Content = "OK", MinWidth = 72, HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, __) => dialog.Close();
        StackPanel panel = new StackPanel { Margin = new Thickness(12), Spacing = 12 };
        panel.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(close);
        dialog.Content = panel;
        await dialog.ShowDialog<object>(this);
    }

    private sealed class MartialArtInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public int Cost = 7;
        public bool IsQuality;
        public bool AllTechniques;
        public List<string> Techniques = new List<string>();
        public List<RequirementGroup> Requirements = new List<RequirementGroup>();
    }

    private sealed class TechniqueInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public List<RequirementGroup> Requirements = new List<RequirementGroup>();
    }

    private sealed class MartialRow
    {
        public CharacterNode Art;
        public CharacterNode Technique;
    }

    private static List<MartialArtInfo> _martialArts;
    private static Dictionary<string, TechniqueInfo> _techniques;

    private void ShowMartialArts(CharacterFile character, Action<int> spendKarma)
    {
        ListBox list = this.FindControl<ListBox>("MartialArtList");
        list.ItemTemplate = new FuncDataTemplate<MartialRow>((item, _) =>
        {
            if (item == null)
                return new Panel();
            if (item.Technique != null)
            {
                Grid technique = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,72"), Margin = new Thickness(24, 0, 0, 0) };
                AddCell(technique, new TextBlock { Text = item.Technique.Field("name"), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }, 0);
                Button removeTechnique = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
                CharacterNode art = item.Art;
                CharacterNode chosen = item.Technique;
                removeTechnique.Click += (_, __) =>
                {
                    int total = 0;
                    bool first = true;
                    bool found = false;
                    foreach (CharacterNode existing in art.Children("martialarttechniques", "martialarttechnique"))
                    {
                        total++;
                        if (found)
                            continue;
                        if (existing.Element == chosen.Element)
                            found = true;
                        else
                            first = false;
                    }
                    if (TechniqueKarma(character, art, total > 1, first) > 0)
                        spendKarma(-5);
                    if (chosen.Element.Parent != null)
                        chosen.Element.Remove();
                    BindMartialArts(list, character);
                };
                AddCell(technique, removeTechnique, 1);
                return technique;
            }
            bool quality = item.Art.Field("isquality") == "True";
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,120,72") };
            AddCell(grid, new TextBlock { Text = item.Art.Field("name"), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }, 0);
            Button addTechnique = new Button { Content = "Add Technique", VerticalAlignment = VerticalAlignment.Center };
            CharacterNode martialArt = item.Art;
            addTechnique.Click += async (_, __) =>
            {
                if (!character.Created && TechniqueCount(character) >= 5)
                {
                    await Tell("Character creation allows five techniques.");
                    return;
                }
                List<CatalogItem> choices = TechniquesFor(character, martialArt);
                CatalogItem chosenTechnique = await AskCatalog("Technique", choices);
                if (chosenTechnique == null)
                    return;
                int owned = 0;
                foreach (CharacterNode existing in martialArt.Children("martialarttechniques", "martialarttechnique"))
                    owned++;
                character.AddMartialArtTechnique(martialArt, chosenTechnique.Id, chosenTechnique.Name, chosenTechnique.Source, chosenTechnique.Page);
                if (owned > 0 && (character.Created || martialArt.Field("isquality") != "True"))
                    spendKarma(5);
                BindMartialArts(list, character);
            };
            AddCell(grid, addTechnique, 1);
            if (!quality)
            {
                Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
                remove.Click += (_, __) =>
                {
                    int techniques = 0;
                    foreach (CharacterNode existing in martialArt.Children("martialarttechniques", "martialarttechnique"))
                        techniques++;
                    int cost = Count(martialArt.Field("cost"));
                    if (cost <= 0 && martialArt.Field("cost").Length == 0)
                        cost = 7;
                    spendKarma(-(cost + Math.Max(techniques - 1, 0) * 5));
                    if (martialArt.Element.Parent != null)
                        martialArt.Element.Remove();
                    BindMartialArts(list, character);
                };
                AddCell(grid, remove, 2);
            }
            return grid;
        });
        BindMartialArts(list, character);
        this.FindControl<Button>("AddMartialArt").Click += async (_, __) =>
        {
            if (!character.Created && UserMartialArtCount(character) >= 1)
            {
                await Tell("Character creation allows one martial art.");
                return;
            }
            LoadMartialArts();
            bool magician = character.Magician == "True";
            bool adept = character.Adept == "True";
            RequirementFacts facts = RequirementFactsFor(character, magician, adept, new HashSet<string>());
            List<CatalogItem> choices = new List<CatalogItem>();
            foreach (MartialArtInfo art in _martialArts)
            {
                if (art.IsQuality)
                    continue;
                CatalogItem item = new CatalogItem
                {
                    Id = art.Id,
                    Name = art.Name,
                    Source = art.Source,
                    Page = art.Page,
                    Requirements = art.Requirements
                };
                if (!MeetsRequirements(item, facts))
                    continue;
                choices.Add(item);
            }
            choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
            CatalogItem chosen = await AskCatalog("Martial Art", choices);
            if (chosen == null)
                return;
            int cost = 7;
            foreach (MartialArtInfo art in _martialArts)
            {
                if (art.Id == chosen.Id || art.Name == chosen.Name)
                {
                    cost = art.Cost;
                    break;
                }
            }
            character.AddMartialArt(chosen.Id, chosen.Name, chosen.Source, chosen.Page, cost);
            spendKarma(cost);
            BindMartialArts(list, character);
        };
    }

    private static int TechniqueKarma(CharacterFile character, CharacterNode art, bool moreThanOne, bool first)
    {
        if (!moreThanOne)
            return 0;
        if (!character.Created && art.Field("isquality") == "True")
            return 0;
        if (character.Created && first)
            return 0;
        return 5;
    }

    private static int UserMartialArtCount(CharacterFile character)
    {
        int count = 0;
        foreach (CharacterNode art in character.MartialArts)
        {
            if (art.Field("isquality") != "True")
                count++;
        }
        return count;
    }

    private static int TechniqueCount(CharacterFile character)
    {
        int count = 0;
        foreach (CharacterNode art in character.MartialArts)
        {
            foreach (CharacterNode technique in art.Children("martialarttechniques", "martialarttechnique"))
                count++;
        }
        return count;
    }

    private static List<CatalogItem> TechniquesFor(CharacterFile character, CharacterNode art)
    {
        LoadMartialArts();
        HashSet<string> owned = new HashSet<string>();
        foreach (CharacterNode technique in art.Children("martialarttechniques", "martialarttechnique"))
        {
            if (technique.Field("name").Length > 0)
                owned.Add(technique.Field("name"));
        }
        MartialArtInfo info = null;
        MartialArtInfo byName = null;
        string sourceId = art.Field("sourceid");
        string name = art.Field("name");
        foreach (MartialArtInfo candidate in _martialArts)
        {
            if (sourceId.Length > 0 && candidate.Id == sourceId)
            {
                info = candidate;
                break;
            }
            if (byName == null && candidate.Name == name)
                byName = candidate;
        }
        if (info == null)
            info = byName;
        bool magician = character.Magician == "True";
        bool adept = character.Adept == "True";
        RequirementFacts facts = RequirementFactsFor(character, magician, adept, new HashSet<string>());
        List<CatalogItem> choices = new List<CatalogItem>();
        IEnumerable<string> names = info != null && !info.AllTechniques ? (IEnumerable<string>)info.Techniques : _techniques.Keys;
        foreach (string techniqueName in names)
        {
            if (owned.Contains(techniqueName) || !_techniques.TryGetValue(techniqueName, out TechniqueInfo technique))
                continue;
            CatalogItem item = new CatalogItem
            {
                Id = technique.Id,
                Name = technique.Name,
                Source = technique.Source,
                Page = technique.Page,
                Requirements = technique.Requirements
            };
            if (!MeetsRequirements(item, facts))
                continue;
            choices.Add(item);
        }
        choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
        return choices;
    }

    private static void LoadMartialArts()
    {
        if (_martialArts != null)
            return;
        _martialArts = new List<MartialArtInfo>();
        _techniques = new Dictionary<string, TechniqueInfo>();
        string path = DataFilePath("martialarts.xml");
        if (path.Length == 0)
            return;
        XElement root = XDocument.Load(path).Root;
        if (root == null)
            return;
        XElement arts = root.Element("martialarts");
        if (arts != null)
        {
            foreach (XElement art in arts.Elements("martialart"))
            {
                string artName = art.Element("name")?.Value ?? string.Empty;
                if (artName.Length == 0)
                    continue;
                MartialArtInfo info = new MartialArtInfo
                {
                    Id = art.Element("id")?.Value ?? string.Empty,
                    Name = artName,
                    Source = art.Element("source")?.Value ?? string.Empty,
                    Page = art.Element("page")?.Value ?? string.Empty,
                    IsQuality = art.Element("isquality")?.Value == "True",
                    AllTechniques = art.Element("alltechniques") != null
                };
                string cost = art.Element("cost")?.Value ?? string.Empty;
                if (int.TryParse(cost, out int parsed))
                    info.Cost = parsed;
                XElement techniques = art.Element("techniques");
                if (techniques != null)
                {
                    foreach (XElement technique in techniques.Elements("technique"))
                    {
                        string techniqueName = technique.Element("name")?.Value ?? string.Empty;
                        if (techniqueName.Length > 0)
                            info.Techniques.Add(techniqueName);
                    }
                }
                XElement required = art.Element("required");
                if (required != null)
                {
                    foreach (XElement group in required.Elements())
                    {
                        if (group.Name.LocalName != "allof" && group.Name.LocalName != "oneof")
                            continue;
                        info.Requirements.Add(ReadRequirementGroup(group, group.Name.LocalName == "allof"));
                    }
                }
                _martialArts.Add(info);
            }
        }
        XElement catalog = root.Element("techniques");
        if (catalog == null)
            return;
        foreach (XElement technique in catalog.Elements("technique"))
        {
            string techniqueName = technique.Element("name")?.Value ?? string.Empty;
            if (techniqueName.Length == 0 || _techniques.ContainsKey(techniqueName))
                continue;
            TechniqueInfo info = new TechniqueInfo
            {
                Id = technique.Element("id")?.Value ?? string.Empty,
                Name = techniqueName,
                Source = technique.Element("source")?.Value ?? string.Empty,
                Page = technique.Element("page")?.Value ?? string.Empty
            };
            XElement required = technique.Element("required");
            if (required != null)
            {
                foreach (XElement group in required.Elements())
                {
                    if (group.Name.LocalName != "allof" && group.Name.LocalName != "oneof")
                        continue;
                    info.Requirements.Add(ReadRequirementGroup(group, group.Name.LocalName == "allof"));
                }
            }
            _techniques.Add(techniqueName, info);
        }
    }

    private static void BindMartialArts(ListBox list, CharacterFile character)
    {
        AvaloniaList<MartialRow> items = new AvaloniaList<MartialRow>();
        foreach (CharacterNode art in character.MartialArts)
        {
            items.Add(new MartialRow { Art = art });
            foreach (CharacterNode technique in art.Children("martialarttechniques", "martialarttechnique"))
                items.Add(new MartialRow { Art = art, Technique = technique });
        }
        list.ItemsSource = items;
    }

    private enum PowerChoice { None, Attribute, Skill, Category }

    private sealed class PowerInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public string Points = "0";
        public string AdeptWay = "0";
        public string Action = string.Empty;
        public bool Levels;
        public int Limit = int.MaxValue;
        public int MaxLevels;
        public PowerChoice Choice;
        public List<string> Choices = new List<string>();
        public List<string> SkillCategories = new List<string>();
        public string ExcludeSkill = string.Empty;
        public int MinimumRating;
        public List<RequirementGroup> Requirements = new List<RequirementGroup>();
    }

    private sealed class PowerRow
    {
        public CharacterNode Power;
    }

    private static List<PowerInfo> _powerData;
    private static Dictionary<string, string> _skillCategories;

    private sealed class FocusInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Category = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public int MaxRating;
        public string Cost = string.Empty;
        public bool Tradition;
        public bool Power;
        public bool SpiritCategory;
    }

    private sealed class FocusRow
    {
        public string Text = string.Empty;
        public CharacterNode Focus;
        public CharacterNode Gear;
    }

    private static List<FocusInfo> _focusData;

    private void ShowFoci(CharacterFile character, Action<int> spendKarma, Action refreshFooter)
    {
        ListBox list = this.FindControl<ListBox>("FocusList");
        list.ItemTemplate = new FuncDataTemplate<FocusRow>((item, _) =>
        {
            if (item == null)
                return new Panel();
            if (item.Gear == null)
                return new TextBlock { Text = item.Text, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            CharacterNode gear = item.Gear;
            CharacterNode focus = item.Focus;
            int rating = Count(gear.Field("rating"));
            int max = Count(gear.Field("maxrating"));
            if (max < rating)
                max = Math.Max(rating, 18);
            bool rated = max > 0;
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse(rated ? "*,Auto,72" : "*,72") };
            AddCell(grid, new TextBlock { Text = FocusLabel(gear), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }, 0);
            if (rated)
            {
                TextBlock forceText = new TextBlock { Text = rating.ToString(), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 20 };
                NumericUpDown force = new NumericUpDown
                {
                    Minimum = 1,
                    Maximum = max,
                    Value = Math.Max(rating, 1),
                    Increment = 1,
                    FormatString = "0",
                    MinWidth = 88,
                    VerticalAlignment = VerticalAlignment.Center
                };
                force.ValueChanged += async (_, __) =>
                {
                    if (!force.Value.HasValue)
                        return;
                    int next = (int)force.Value.Value;
                    int current = Count(gear.Field("rating"));
                    if (next == current)
                        return;
                    if (next > current && FocusForce(character) - current + next > FocusForceCap(character))
                    {
                        force.Value = current;
                        await Tell("The total Force of bonded foci cannot exceed five times Magic.");
                        return;
                    }
                    forceText.Text = next.ToString();
                    spendKarma(FocusKarma(gear.Field("name"), next) - FocusKarma(gear.Field("name"), current));
                    SpendNuyen(character, FocusNuyen(gear.Field("cost"), current) - FocusNuyen(gear.Field("cost"), next), refreshFooter);
                    gear.SetField("rating", next.ToString());
                    refreshFooter();
                };
                AddCell(grid, RatingReadout(forceText, force), 1);
            }
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            remove.Click += (_, __) =>
            {
                int current = Count(gear.Field("rating"));
                spendKarma(-FocusKarma(gear.Field("name"), current));
                SpendNuyen(character, FocusNuyen(gear.Field("cost"), current), refreshFooter);
                if (gear.Element.Parent != null)
                    gear.Element.Remove();
                if (focus != null && focus.Element.Parent != null)
                    focus.Element.Remove();
                BindFoci(list, character);
            };
            AddCell(grid, remove, rated ? 2 : 1);
            return grid;
        });
        BindFoci(list, character);
        this.FindControl<Button>("AddFocus").Click += async (_, __) =>
        {
            if (FocusMagic(character) <= 0)
            {
                await Tell("Foci require Magic.");
                return;
            }
            int cap = FocusMagic(character);
            if (FocusCount(character) >= cap)
            {
                await Tell("Bonded foci cannot exceed Magic.");
                return;
            }
            LoadFoci();
            List<CatalogItem> choices = new List<CatalogItem>();
            foreach (FocusInfo info in _focusData)
            {
                string family = FocusFamily(info);
                bool listed = false;
                foreach (CatalogItem existing in choices)
                {
                    if (existing.Name == family)
                    {
                        listed = true;
                        break;
                    }
                }
                if (!listed)
                    choices.Add(new CatalogItem { Name = family, Source = info.Source, Page = info.Page });
            }
            choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
            CatalogItem chosen = await AskCatalog("Focus", choices);
            if (chosen == null)
                return;
            List<FocusInfo> variants = new List<FocusInfo>();
            foreach (FocusInfo info in _focusData)
            {
                if (FocusFamily(info) == chosen.Name)
                    variants.Add(info);
            }
            FocusInfo selected = variants.Count == 1 ? variants[0] : null;
            if (selected == null)
            {
                List<CatalogItem> subtypes = new List<CatalogItem>();
                foreach (FocusInfo info in variants)
                    subtypes.Add(new CatalogItem { Id = info.Id, Name = FocusSubtype(info), Source = info.Source, Page = info.Page });
                subtypes.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
                CatalogItem subtype = await AskCatalog("Subtype", subtypes);
                if (subtype == null)
                    return;
                foreach (FocusInfo info in variants)
                {
                    if (info.Id == subtype.Id)
                    {
                        selected = info;
                        break;
                    }
                }
            }
            if (selected == null)
                return;
            int rating = 1;
            if (selected.MaxRating > 0)
            {
                int? force = await AskForce(selected.MaxRating);
                if (!force.HasValue)
                    return;
                rating = force.Value;
            }
            if (FocusForce(character) + rating > FocusForceCap(character))
            {
                await Tell("The total Force of bonded foci cannot exceed five times Magic.");
                return;
            }
            string extra = string.Empty;
            if (selected.Power)
            {
                LoadPowers();
                List<CatalogItem> powers = new List<CatalogItem>();
                foreach (PowerInfo power in _powerData)
                    powers.Add(new CatalogItem { Id = power.Id, Name = power.Name });
                powers.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
                CatalogItem powerChoice = await AskCatalog("Power", powers);
                if (powerChoice == null)
                    return;
                extra = powerChoice.Name;
            }
            else if (selected.SpiritCategory)
            {
                CatalogItem category = await AskCatalog("Spirit", SpiritCategories());
                if (category == null)
                    return;
                extra = category.Name;
            }
            else if (selected.Tradition && character.Tradition != null)
                extra = character.Tradition.Field("name");
            character.AddFocusGear(selected.Id, selected.Name, selected.Category, rating, selected.MaxRating, selected.Cost, extra, selected.Source, selected.Page);
            spendKarma(FocusKarma(selected.Name, rating));
            SpendNuyen(character, -FocusNuyen(selected.Cost, rating), refreshFooter);
            BindFoci(list, character);
        };
    }

    private static void BindFoci(ListBox list, CharacterFile character)
    {
        AvaloniaList<FocusRow> items = new AvaloniaList<FocusRow>();
        foreach (CharacterNode focus in character.Foci)
        {
            CharacterNode gear = character.FindGuid(focus.Field("gearid"));
            if (gear == null)
                items.Add(new FocusRow { Text = "Focus" });
            else
                items.Add(new FocusRow { Focus = focus, Gear = gear });
        }
        foreach (CharacterNode stack in character.StackedFoci)
        {
            items.Add(new FocusRow { Text = "Stacked" });
            List<string> lines = new List<string>();
            foreach (CharacterNode gear in stack.Children("gears", "gear"))
                AddGear(lines, gear, "    ");
            foreach (string line in lines)
                items.Add(new FocusRow { Text = line });
        }
        list.ItemsSource = items;
    }

    private static bool SpellFocus(string name)
    {
        return name.StartsWith("Spellcasting Focus", StringComparison.Ordinal)
            || name.StartsWith("Sustaining Focus", StringComparison.Ordinal)
            || name.StartsWith("Counterspelling Focus", StringComparison.Ordinal)
            || name.StartsWith("Ritual Spellcasting Focus", StringComparison.Ordinal);
    }

    private static string FocusFamily(FocusInfo info)
    {
        if (SpellFocus(info.Name))
            return "Spell Focus";
        int comma = info.Name.IndexOf(',');
        if (comma > 0)
            return info.Name.Substring(0, comma);
        return info.Name;
    }

    private static string FocusSubtype(FocusInfo info)
    {
        if (SpellFocus(info.Name))
            return info.Name.Replace(" Focus", string.Empty);
        int comma = info.Name.IndexOf(',');
        if (comma > 0 && comma + 1 < info.Name.Length)
            return info.Name.Substring(comma + 1).Trim();
        return info.Name;
    }

    private static string FocusLabel(CharacterNode gear)
    {
        string name = gear.Field("name");
        string extra = gear.Field("extra");
        if (extra.Length == 0)
            return name;
        return name + " (" + extra + ")";
    }

    private static int FocusMagic(CharacterFile character)
    {
        int magic = AttributeTotal(character, "MAG");
        if (magic > 0)
            return magic;
        return AttributeTotal(character, "MAGAdept");
    }

    private static int FocusForceCap(CharacterFile character)
    {
        return FocusMagic(character) * 5;
    }

    private static int FocusCount(CharacterFile character)
    {
        int count = 0;
        foreach (CharacterNode focus in character.Foci)
            count++;
        foreach (CharacterNode stack in character.StackedFoci)
        {
            if (stack.Field("bonded") == "True")
                count++;
        }
        return count;
    }

    private static int FocusForce(CharacterFile character)
    {
        int total = 0;
        foreach (CharacterNode focus in character.Foci)
        {
            CharacterNode gear = character.FindGuid(focus.Field("gearid"));
            if (gear != null)
                total += Count(gear.Field("rating"));
        }
        foreach (CharacterNode stack in character.StackedFoci)
        {
            if (stack.Field("bonded") != "True")
                continue;
            CharacterNode gear = character.FindGuid(stack.Field("gearid"));
            if (gear != null)
                total += Count(gear.Field("rating"));
        }
        return total;
    }

    private static int FocusKarma(string name, int rating)
    {
        int extra = 0;
        if (name.EndsWith(", Individualized, Complete", StringComparison.Ordinal))
        {
            extra = -2;
            name = name.Replace(", Individualized, Complete", string.Empty);
        }
        else if (name.EndsWith(", Individualized, Partial", StringComparison.Ordinal))
        {
            extra = -1;
            name = name.Replace(", Individualized, Partial", string.Empty);
        }
        int paren = name.IndexOf('(');
        if (paren > 0)
            name = name.Substring(0, paren - 1);
        int comma = name.IndexOf(',');
        if (comma > 0)
            name = name.Substring(0, comma);
        int multiplier = 1;
        switch (name)
        {
            case "Qi Focus":
                multiplier = 2;
                break;
            case "Sustaining Focus":
            case "Counterspelling Focus":
            case "Banishing Focus":
            case "Binding Focus":
            case "Spellcasting Focus":
            case "Ritual Spellcasting Focus":
            case "Summoning Focus":
                multiplier = 2;
                break;
            case "Weapon Focus":
            case "Alchemical Focus":
            case "Centering Focus":
            case "Masking Focus":
            case "Disenchanting Focus":
            case "Spell Shaping Focus":
            case "Flexible Signature Focus":
                multiplier = 3;
                break;
            case "Power Focus":
                multiplier = 6;
                break;
        }
        decimal amount = rating * multiplier + extra;
        return (int)(amount >= 0 ? decimal.Ceiling(amount) : decimal.Floor(amount));
    }

    private static decimal FocusNuyen(string formula, int rating)
    {
        if (string.IsNullOrWhiteSpace(formula))
            return 0;
        string text = formula.Trim();
        if (DecimalOf(text) != 0 || text == "0")
            return DecimalOf(text);
        string ratingText = rating.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (text.StartsWith("Rating *", StringComparison.Ordinal))
            return rating * DecimalOf(text.Substring("Rating *".Length));
        if (text.EndsWith("* Rating", StringComparison.Ordinal))
            return rating * DecimalOf(text.Substring(0, text.Length - "* Rating".Length));
        return DecimalOf(text.Replace("Rating", ratingText));
    }

    private static void SpendNuyen(CharacterFile character, decimal delta, Action refreshFooter)
    {
        if (!character.Created)
        {
            if (refreshFooter != null)
                refreshFooter();
            return;
        }
        if (delta == 0)
            return;
        decimal nuyen = DecimalOf(character.Nuyen) + delta;
        character.SetField("nuyen", PointText(nuyen));
        if (refreshFooter != null)
            refreshFooter();
    }

    private static decimal CreationNuyen(CharacterFile character)
    {
        decimal karma = DecimalOf(character.NuyenBP);
        decimal cap = DecimalOf(character.NuyenMaxBP);
        if (cap > 0 && karma > cap)
            karma = cap;
        if (karma < 0)
            karma = 0;
        decimal total = karma * 2000 + DecimalOf(character.StartingNuyen);
        foreach (CharacterNode gear in character.Gears)
            total -= CreationGear(gear);
        foreach (CharacterNode ware in character.Cyberwares)
            total -= CyberwareNuyen(ware);
        foreach (CharacterNode armor in character.Armors)
        {
            if (armor.Field("included") == "True")
                continue;
            total -= PurchasePrice(PurchaseKind.Armor, armor);
            total -= ArmorModRefund(armor);
            foreach (CharacterNode gear in armor.Children("gears", "gear"))
                total -= CreationGear(gear);
        }
        foreach (CharacterNode weapon in character.Weapons)
        {
            if (weapon.Field("included") == "True")
                continue;
            total -= PurchasePrice(PurchaseKind.Weapon, weapon);
            total -= WeaponAccessoryRefund(weapon);
        }
        foreach (CharacterNode vehicle in character.Vehicles)
        {
            if (vehicle.Field("included") != "True")
                total -= PurchasePrice(PurchaseKind.Vehicle, vehicle);
            total -= VehicleModRefund(vehicle);
            total -= WeaponMountRefund(vehicle);
            total -= VehicleGearRefund(vehicle);
        }
        foreach (CharacterNode drug in character.Drugs)
            total -= PurchasePrice(PurchaseKind.Drug, drug);
        foreach (CharacterNode lifestyle in character.Lifestyles)
            total -= LifestyleShown(character, lifestyle) * LifestyleMonths(lifestyle);
        return total;
    }

    private sealed class LifestyleRate
    {
        public string Lifestyle = string.Empty;
        public decimal Percent;
        public bool Basic;
    }

    private static Dictionary<string, List<LifestyleRate>> _lifestyleRates;

    private static decimal LifestyleMetatypePercent(CharacterFile character, CharacterNode lifestyle)
    {
        List<LifestyleRate> rates = LifestyleRates(character.Metatype, character.Metavariant);
        string type = lifestyle.Field("type");
        bool standard = type.Length == 0 || type == "Standard";
        string name = lifestyle.Field("baselifestyle");
        if (name.Length == 0)
            name = lifestyle.Field("name");
        decimal percent = 0;
        foreach (LifestyleRate rate in rates)
        {
            if (rate.Basic && !standard)
                continue;
            if (rate.Lifestyle.Length > 0 && rate.Lifestyle != name)
                continue;
            percent += rate.Percent;
        }
        return percent;
    }

    private static List<LifestyleRate> LifestyleRates(string metatype, string variant)
    {
        if (_lifestyleRates == null)
            LoadLifestyleRates();
        string key = metatype + "\n" + (variant == null ? string.Empty : variant);
        if (_lifestyleRates.TryGetValue(key, out List<LifestyleRate> rates))
            return rates;
        if (variant != null && variant.Length > 0 && _lifestyleRates.TryGetValue(metatype + "\n", out rates))
            return rates;
        return new List<LifestyleRate>();
    }

    private static void LoadLifestyleRates()
    {
        _lifestyleRates = new Dictionary<string, List<LifestyleRate>>();
        string path = DataFilePath("metatypes.xml");
        if (path.Length == 0)
            return;
        XElement root = XDocument.Load(path).Root;
        XElement types = root?.Element("metatypes");
        if (types == null)
            return;
        foreach (XElement metatype in types.Elements("metatype"))
        {
            string name = metatype.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            _lifestyleRates[name + "\n"] = ReadLifestyleRates(metatype.Element("bonus"));
            XElement variants = metatype.Element("metavariants");
            if (variants == null)
                continue;
            foreach (XElement variant in variants.Elements("metavariant"))
            {
                string variantName = variant.Element("name")?.Value ?? string.Empty;
                if (variantName.Length == 0)
                    continue;
                _lifestyleRates[name + "\n" + variantName] = ReadLifestyleRates(variant.Element("bonus"));
            }
        }
    }

    private static List<LifestyleRate> ReadLifestyleRates(XElement bonus)
    {
        List<LifestyleRate> rates = new List<LifestyleRate>();
        if (bonus == null)
            return rates;
        foreach (XElement child in bonus.Elements())
        {
            bool basic = child.Name.LocalName == "basiclifestylecost";
            if (!basic && child.Name.LocalName != "lifestylecost")
                continue;
            rates.Add(new LifestyleRate
            {
                Lifestyle = child.Attribute("lifestyle")?.Value ?? string.Empty,
                Percent = DecimalOf(child.Value),
                Basic = basic
            });
        }
        return rates;
    }

    private static decimal CreationGear(CharacterNode gear)
    {
        if (gear.Field("included") == "True")
            return 0;
        return GearNuyen(gear);
    }

    private async Task<int?> AskForce(int maximum)
    {
        Window dialog = new Window
        {
            Title = "Force",
            Width = 280,
            Height = 160,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        NumericUpDown force = new NumericUpDown { Minimum = 1, Maximum = maximum, Value = 1, Increment = 1, FormatString = "0", MinWidth = 88 };
        Button add = new Button { Content = "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        StackPanel panel = new StackPanel { Margin = new Thickness(12), Spacing = 12 };
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        line.Children.Add(new TextBlock { Text = "Force", VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(new TextBlock { Text = "1", FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 20 });
        TextBlock shown = (TextBlock)line.Children[1];
        force.ValueChanged += (_, __) =>
        {
            if (force.Value.HasValue)
                shown.Text = ((int)force.Value.Value).ToString();
        };
        line.Children.Add(force);
        panel.Children.Add(line);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted || !force.Value.HasValue)
            return null;
        return (int)force.Value.Value;
    }

    private static List<CatalogItem> SpiritCategories()
    {
        List<CatalogItem> items = new List<CatalogItem>();
        string path = DataFilePath("strings.xml");
        if (path.Length == 0)
            return items;
        XElement categories = XDocument.Load(path).Root?.Element("spiritcategories");
        if (categories == null)
            return items;
        foreach (XElement category in categories.Elements("category"))
        {
            string name = category.Value == null ? string.Empty : category.Value.Trim();
            if (name.Length > 0)
                items.Add(new CatalogItem { Name = name });
        }
        return items;
    }

    private static void LoadFoci()
    {
        if (_focusData != null)
            return;
        _focusData = new List<FocusInfo>();
        string path = DataFilePath("gear.xml");
        if (path.Length == 0)
            return;
        XElement gears = XDocument.Load(path).Root?.Element("gears");
        if (gears == null)
            return;
        foreach (XElement gear in gears.Elements("gear"))
        {
            string category = gear.Element("category")?.Value ?? string.Empty;
            if (category != "Foci" && category != "Metamagic Foci")
                continue;
            string name = gear.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            FocusInfo info = new FocusInfo
            {
                Id = gear.Element("id")?.Value ?? string.Empty,
                Name = name,
                Category = category,
                Source = gear.Element("source")?.Value ?? string.Empty,
                Page = gear.Element("page")?.Value ?? string.Empty,
                MaxRating = Count(gear.Element("rating")?.Value),
                Cost = gear.Element("cost")?.Value ?? string.Empty
            };
            XElement bonus = gear.Element("bonus");
            if (bonus != null)
            {
                foreach (XElement node in bonus.DescendantsAndSelf())
                {
                    if (node.Name.LocalName == "selectpower")
                        info.Power = true;
                    else if (node.Name.LocalName == "selecttext" && (node.Attribute("xpath")?.Value ?? string.Empty).Contains("spiritcategories"))
                        info.SpiritCategory = true;
                    else if (node.Name.LocalName == "selecttradition")
                        info.Tradition = true;
                }
            }
            _focusData.Add(info);
        }
    }

    private sealed class CritterPowerInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Category = string.Empty;
        public string Type = string.Empty;
        public string Action = string.Empty;
        public string Range = string.Empty;
        public string Duration = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public int Karma;
        public bool HasRating;
        public int MaxRating = 100;
        public XElement Select;
        public XElement Required;
        public XElement Forbidden;

        public override string ToString()
        {
            if (Karma <= 0)
                return Name;
            return Name + "    " + Karma;
        }
    }

    private static List<CritterPowerInfo> _critterPowers;

    private void ShowCritterPowers(CharacterFile character, Action<int> spendKarma, Action refreshFooter)
    {
        ListBox list = this.FindControl<ListBox>("CritterPowerList");
        list.ItemTemplate = new FuncDataTemplate<CharacterNode>((item, _) =>
        {
            if (item == null)
                return new Panel();
            bool removable = Count(item.Field("grade")) == 0;
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse(removable ? "*,72" : "*") };
            StackPanel text = new StackPanel();
            text.Children.Add(new TextBlock { Text = CritterPowerLabel(item), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
            string detail = CritterPowerDetail(item);
            if (detail.Length > 0)
                text.Children.Add(new TextBlock { Text = detail, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            AddCell(grid, text, 0);
            if (!removable)
                return grid;
            CharacterNode captured = item;
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            remove.Click += (_, __) =>
            {
                string id = captured.Field("guid");
                List<CharacterNode> sustained = new List<CharacterNode>();
                foreach (CharacterNode link in character.Sustained)
                {
                    if (link.Field("linkedobject") == id)
                        sustained.Add(link);
                }
                foreach (CharacterNode link in sustained)
                {
                    if (link.Element != null)
                        link.Element.Remove();
                }
                if (captured.Element != null)
                    captured.Element.Remove();
                BindCritterPowers(list, character);
                refreshFooter();
            };
            AddCell(grid, remove, 1);
            return grid;
        });
        BindCritterPowers(list, character);
        this.FindControl<Button>("AddCritterPower").Click += async (_, __) =>
        {
            CritterPowerInfo chosen = await AskCritterPower(character);
            if (chosen == null)
                return;
            int rating = 0;
            if (chosen.HasRating)
            {
                int max = chosen.MaxRating < 1 ? 100 : chosen.MaxRating;
                decimal? picked = await AskNumber("Rating", chosen.Name, 1, max, 1, true);
                if (!picked.HasValue)
                    return;
                rating = (int)picked.Value;
            }
            string extra = await AskCritterExtra(chosen);
            if (extra == null)
                return;
            if (extra.Length == 0 && rating != 0)
                extra = rating.ToString(System.Globalization.CultureInfo.InvariantCulture);
            CharacterNode power = character.AddCritterPower(chosen.Id, chosen.Name, extra, rating, chosen.Category, chosen.Type, chosen.Action, chosen.Range, chosen.Duration, chosen.Karma, chosen.Source, chosen.Page);
            if (character.Created)
            {
                spendKarma(chosen.Karma);
                CharacterNode expense = character.AddExpense(DateTime.Now, -chosen.Karma, "Purchased Critter Power " + chosen.Name, false, false, false, "AddCritterPower", string.Empty);
                XElement objectId = expense == null || expense.Element == null ? null : expense.Element.Element("undo")?.Element("objectid");
                if (objectId != null && power != null)
                    objectId.Value = power.Field("guid");
                CheckBox freeKarma = this.FindControl<CheckBox>("ShowFreeKarma");
                BindExpenses(this.FindControl<ListBox>("KarmaExpenseList"), character, false, freeKarma != null && freeKarma.IsChecked == true);
            }
            else
                refreshFooter();
            BindCritterPowers(list, character);
        };
    }

    private static void BindCritterPowers(ListBox list, CharacterFile character)
    {
        List<CharacterNode> powers = new List<CharacterNode>();
        foreach (CharacterNode power in character.CritterPowers)
            powers.Add(power);
        powers.Sort((left, right) => string.Compare(CritterPowerLabel(left), CritterPowerLabel(right), StringComparison.CurrentCultureIgnoreCase));
        list.ItemsSource = powers;
    }

    private static string CritterPowerLabel(CharacterNode power)
    {
        string name = power.Field("name");
        string extra = power.Field("extra");
        int rating = Count(power.Field("rating"));
        string ratingText = rating.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (extra.Length > 0)
        {
            name += " (" + extra + ")";
            if (rating > 0 && extra != ratingText)
                name += " " + ratingText;
        }
        else if (rating > 0)
            name += " (" + ratingText + ")";
        return name;
    }

    private static string CritterPowerDetail(CharacterNode power)
    {
        List<string> parts = new List<string>();
        string type = CritterWord(power.Field("type"));
        string action = CritterWord(power.Field("action"));
        string range = power.Field("range");
        string duration = CritterWord(power.Field("duration"));
        if (type.Length > 0)
            parts.Add(type);
        if (action.Length > 0)
            parts.Add(action);
        if (range.Length > 0)
            parts.Add(range);
        if (duration.Length > 0)
            parts.Add(duration);
        string source = power.Field("source");
        string page = power.Field("page");
        if (source.Length > 0 || page.Length > 0)
            parts.Add((source + " " + page).Trim());
        return string.Join("    ", parts);
    }

    private static string CritterWord(string text)
    {
        switch (text.ToUpperInvariant())
        {
            case "M":
                return "Mana";
            case "P":
                return "Physical";
            case "AUTO":
                return "Automatic";
            case "FREE":
                return "Free";
            case "SIMPLE":
                return "Simple";
            case "COMPLEX":
                return "Complex";
            case "SPECIAL":
                return "Special";
            case "INSTANT":
                return "Instant";
            case "SUSTAINED":
                return "Sustained";
            case "ALWAYS":
                return "Always";
            default:
                return text;
        }
    }

    private static void LoadCritterPowers()
    {
        if (_critterPowers != null)
            return;
        _critterPowers = new List<CritterPowerInfo>();
        string path = DataFilePath("critterpowers.xml");
        if (path.Length == 0)
            return;
        XElement powers;
        try
        {
            powers = XDocument.Load(path).Root?.Element("powers");
        }
        catch (System.Xml.XmlException)
        {
            return;
        }
        catch (IOException)
        {
            return;
        }
        if (powers == null)
            return;
        foreach (XElement power in powers.Elements("power"))
        {
            if (power.Element("hide") != null)
                continue;
            string name = power.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            CritterPowerInfo info = new CritterPowerInfo
            {
                Id = power.Element("id")?.Value ?? string.Empty,
                Name = name,
                Category = power.Element("category")?.Value ?? string.Empty,
                Type = power.Element("type")?.Value ?? string.Empty,
                Action = power.Element("action")?.Value ?? string.Empty,
                Range = power.Element("range")?.Value ?? string.Empty,
                Duration = power.Element("duration")?.Value ?? string.Empty,
                Source = power.Element("source")?.Value ?? string.Empty,
                Page = power.Element("page")?.Value ?? string.Empty,
                Karma = Count(power.Element("karma")?.Value),
                Required = power.Element("required"),
                Forbidden = power.Element("forbidden")
            };
            XElement rating = power.Element("rating");
            if (rating != null)
            {
                info.HasRating = true;
                int max = Count(rating.Value);
                info.MaxRating = max > 0 ? max : 100;
            }
            XElement bonus = power.Element("bonus");
            if (bonus != null)
            {
                foreach (XElement node in bonus.Descendants())
                {
                    string nodeName = node.Name.LocalName;
                    if (nodeName == "selecttext" || nodeName == "selectattribute" || nodeName == "selectskill" || nodeName == "selectspell")
                    {
                        info.Select = node;
                        break;
                    }
                }
            }
            _critterPowers.Add(info);
        }
        _critterPowers.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
    }

    private async Task<CritterPowerInfo> AskCritterPower(CharacterFile character)
    {
        LoadCritterPowers();
        List<CritterPowerInfo> available = new List<CritterPowerInfo>();
        foreach (CritterPowerInfo power in _critterPowers)
        {
            if (CritterPowerAvailable(character, power))
                available.Add(power);
        }
        if (available.Count == 0)
        {
            Window empty = new Window
            {
                Title = "Critter Power",
                Width = 360,
                Height = 140,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                CanResize = false
            };
            Button close = new Button { Content = "OK", MinWidth = 72, HorizontalAlignment = HorizontalAlignment.Right };
            close.Click += (_, __) => empty.Close();
            StackPanel notice = new StackPanel { Margin = new Thickness(12), Spacing = 12 };
            notice.Children.Add(new TextBlock { Text = "Nothing available to add.", TextWrapping = TextWrapping.Wrap });
            notice.Children.Add(close);
            empty.Content = notice;
            await empty.ShowDialog(this);
            return null;
        }
        Window dialog = new Window
        {
            Title = "Critter Power",
            Width = 480,
            Height = 560,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        List<string> categories = new List<string>();
        foreach (CritterPowerInfo power in available)
        {
            if (power.Category.Length > 0 && !categories.Contains(power.Category))
                categories.Add(power.Category);
        }
        categories.Sort(StringComparer.CurrentCultureIgnoreCase);
        categories.Insert(0, "All");
        ComboBox category = new ComboBox { ItemsSource = categories, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
        TextBox filter = new TextBox { Watermark = "Filter" };
        ListBox choices = new ListBox();
        void RefreshChoices()
        {
            string text = filter.Text == null ? string.Empty : filter.Text.Trim();
            string selected = category.SelectedItem as string ?? "All";
            List<CritterPowerInfo> match = new List<CritterPowerInfo>();
            foreach (CritterPowerInfo power in available)
            {
                if (selected != "All" && power.Category != selected)
                    continue;
                if (text.Length > 0 && power.Name.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                match.Add(power);
            }
            choices.ItemsSource = match;
        }
        category.SelectionChanged += (_, __) => RefreshChoices();
        filter.TextChanged += (_, __) => RefreshChoices();
        RefreshChoices();
        Button add = new Button { Content = "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        DockPanel panel = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(category, Dock.Top);
        category.Margin = new Thickness(0, 0, 0, 8);
        DockPanel.SetDock(filter, Dock.Top);
        filter.Margin = new Thickness(0, 0, 0, 8);
        DockPanel.SetDock(buttons, Dock.Bottom);
        panel.Children.Add(category);
        panel.Children.Add(filter);
        panel.Children.Add(buttons);
        panel.Children.Add(choices);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted)
            return null;
        return choices.SelectedItem as CritterPowerInfo;
    }

    private static bool CritterPowerAvailable(CharacterFile character, CritterPowerInfo power)
    {
        if (power.Forbidden != null && CritterNodeMet(character, power.Forbidden))
            return false;
        if (power.Required != null && !CritterNodeMet(character, power.Required))
            return false;
        return true;
    }

    private static bool CritterNodeMet(CharacterFile character, XElement node)
    {
        string name = node.Name.LocalName;
        if (name == "required" || name == "allof" || name == "group")
        {
            foreach (XElement child in node.Elements())
            {
                if (!CritterNodeMet(character, child))
                    return false;
            }
            return true;
        }
        if (name == "forbidden" || name == "oneof" || name == "grouponeof")
        {
            foreach (XElement child in node.Elements())
            {
                if (CritterNodeMet(character, child))
                    return true;
            }
            return false;
        }
        if (name == "attribute")
        {
            string attribute = node.Element("name")?.Value ?? string.Empty;
            return AttributeTotal(character, attribute) >= Count(node.Element("total")?.Value);
        }
        if (name == "parentdetails")
        {
            string who = node.Element("name")?.Value ?? string.Empty;
            who = who.Trim();
            return who.Length > 0 && (string.Equals(character.Metatype, who, StringComparison.OrdinalIgnoreCase) || string.Equals(character.Metavariant, who, StringComparison.OrdinalIgnoreCase));
        }
        string value = node.Value == null ? string.Empty : node.Value.Trim();
        if (name == "quality")
        {
            foreach (CharacterNode quality in character.Qualities)
            {
                if (quality.Field("name") == value)
                    return true;
            }
            return false;
        }
        if (name == "critterpower")
        {
            foreach (CharacterNode power in character.CritterPowers)
            {
                if (power.Field("name") == value)
                    return true;
            }
            return false;
        }
        if (name == "metatypecategory")
            return string.Equals(character.MetatypeCategory, value, StringComparison.OrdinalIgnoreCase);
        return false;
    }

    private async Task<string> AskCritterExtra(CritterPowerInfo power)
    {
        XElement select = power.Select;
        if (select == null)
            return string.Empty;
        string kind = select.Name.LocalName;
        if (kind == "selectattribute")
        {
            List<CatalogItem> attributes = new List<CatalogItem>();
            string[] names = { "BOD", "AGI", "REA", "STR", "CHA", "INT", "LOG", "WIL", "EDG", "MAG", "RES" };
            foreach (string name in names)
            {
                bool excluded = false;
                foreach (XElement exclude in select.Elements("excludeattribute"))
                {
                    if (exclude.Value == name)
                        excluded = true;
                }
                if (!excluded)
                    attributes.Add(new CatalogItem { Name = name });
            }
            CatalogItem chosen = await AskCatalog("Attribute", attributes);
            return chosen == null ? null : chosen.Name;
        }
        if (kind == "selectskill")
        {
            List<CatalogItem> skills = CritterSkillChoices(select.Attribute("skillcategory")?.Value ?? string.Empty);
            CatalogItem chosen = await AskCatalog("Skill", skills);
            return chosen == null ? null : chosen.Name;
        }
        if (kind == "selectspell")
        {
            LoadSpellData();
            List<CatalogItem> spells = new List<CatalogItem>();
            foreach (SpellInfo spell in _spellData)
                spells.Add(new CatalogItem { Name = spell.Name });
            spells.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
            CatalogItem chosen = await AskCatalog("Spell", spells);
            return chosen == null ? null : chosen.Name;
        }
        List<string> choices = CritterTextChoices(select);
        bool editable = string.Equals(select.Attribute("allowedit")?.Value, "True", StringComparison.OrdinalIgnoreCase);
        if (choices.Count == 0)
            return await AskText(power.Name, "Extra");
        if (editable)
            return await AskEditable(power.Name, choices);
        List<CatalogItem> items = new List<CatalogItem>();
        foreach (string choice in choices)
            items.Add(new CatalogItem { Name = choice });
        CatalogItem picked = await AskCatalog(power.Name, items);
        return picked == null ? null : picked.Name;
    }

    private static List<CatalogItem> CritterSkillChoices(string category)
    {
        List<CatalogItem> skills = new List<CatalogItem>();
        string path = DataFilePath("skills.xml");
        if (path.Length == 0)
            return skills;
        XElement root;
        try
        {
            root = XDocument.Load(path).Root?.Element("skills");
        }
        catch (System.Xml.XmlException)
        {
            return skills;
        }
        catch (IOException)
        {
            return skills;
        }
        if (root == null)
            return skills;
        foreach (XElement skill in root.Elements("skill"))
        {
            string name = skill.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            if (category.Length > 0 && (skill.Element("category")?.Value ?? string.Empty) != category)
                continue;
            skills.Add(new CatalogItem { Name = name });
        }
        skills.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
        return skills;
    }

    private static List<string> CritterTextChoices(XElement select)
    {
        List<string> choices = new List<string>();
        string file = select.Attribute("xml")?.Value ?? string.Empty;
        string xpath = select.Attribute("xpath")?.Value ?? string.Empty;
        if (file.Length == 0 || xpath.Length == 0)
            return choices;
        if (file == "spells.xml")
        {
            LoadSpellData();
            foreach (SpellInfo spell in _spellData)
            {
                if (xpath.IndexOf("Rituals", StringComparison.Ordinal) >= 0 && spell.Category != "Rituals")
                    continue;
                if (spell.Name.Length > 0)
                    choices.Add(spell.Name);
            }
            choices.Sort(StringComparer.CurrentCultureIgnoreCase);
            return choices;
        }
        string path = DataFilePath(file);
        if (path.Length == 0)
            return choices;
        XElement root;
        try
        {
            root = XDocument.Load(path).Root;
        }
        catch (System.Xml.XmlException)
        {
            return choices;
        }
        catch (IOException)
        {
            return choices;
        }
        if (root == null)
            return choices;
        if (xpath.IndexOf("elements", StringComparison.Ordinal) >= 0)
            AddNamedValues(choices, root.Element("elements"), "element");
        if (xpath.IndexOf("immunities", StringComparison.Ordinal) >= 0)
            AddNamedValues(choices, root.Element("immunities"), "immunity");
        choices.Sort(StringComparer.CurrentCultureIgnoreCase);
        return choices;
    }

    private static void AddNamedValues(List<string> choices, XElement container, string itemName)
    {
        if (container == null)
            return;
        foreach (XElement item in container.Elements(itemName))
        {
            string value = item.Value == null ? string.Empty : item.Value.Trim();
            if (value.Length > 0 && !choices.Contains(value))
                choices.Add(value);
        }
    }

    private async Task<string> AskEditable(string title, List<string> choices)
    {
        Window dialog = new Window
        {
            Title = title,
            Width = 420,
            Height = 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        ComboBox value = new ComboBox { IsEditable = true, ItemsSource = choices, HorizontalAlignment = HorizontalAlignment.Stretch };
        Button add = new Button { Content = "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        StackPanel panel = new StackPanel { Margin = new Thickness(12), Spacing = 8 };
        panel.Children.Add(new TextBlock { Text = title });
        panel.Children.Add(value);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted)
            return null;
        return value.Text == null ? string.Empty : value.Text.Trim();
    }

    private void ShowPowers(CharacterFile character, Action refreshFooter)
    {
        TextBlock pool = this.FindControl<TextBlock>("PowerPoints");
        ListBox list = this.FindControl<ListBox>("PowerList");
        void RefreshPool()
        {
            decimal used = 0;
            foreach (CharacterNode power in character.Powers)
                used += PowerPointCost(power);
            decimal total = PowerPointPool(character);
            pool.Text = "Power Points " + PointText(total - used) + " remaining of " + PointText(total);
            refreshFooter();
        }
        list.ItemTemplate = new FuncDataTemplate<PowerRow>((item, _) =>
        {
            if (item == null || item.Power == null)
                return new Panel();
            CharacterNode power = item.Power;
            bool levels = power.Field("levels") == "True";
            int rating = Count(power.Field("rating"));
            if (rating <= 0)
                rating = 1;
            int cap = PowerRatingCap(character, power);
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse(levels ? "*,Auto,72,72" : "*,Auto,72") };
            AddCell(grid, new TextBlock { Text = PowerLabel(power), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }, 0);
            TextBlock points = new TextBlock { Text = PointText(PowerPointCost(power)), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 36 };
            int column = 1;
            if (levels)
            {
                NumericUpDown spinner = new NumericUpDown
                {
                    Minimum = 1,
                    Maximum = Math.Max(cap, rating),
                    Value = rating,
                    Increment = 1,
                    FormatString = "0",
                    MinWidth = 88,
                    VerticalAlignment = VerticalAlignment.Center
                };
                TextBlock ratingText = new TextBlock { Text = rating.ToString(), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 20 };
                spinner.ValueChanged += (_, __) =>
                {
                    if (!spinner.Value.HasValue)
                        return;
                    int next = (int)spinner.Value.Value;
                    if (next == Count(power.Field("rating")))
                        return;
                    ratingText.Text = next.ToString();
                    power.SetField("rating", next.ToString());
                    points.Text = PointText(PowerPointCost(power));
                    RefreshPool();
                };
                AddCell(grid, RatingReadout(ratingText, spinner), column);
                column++;
            }
            AddCell(grid, points, column);
            column++;
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            remove.Click += (_, __) =>
            {
                if (power.Element.Parent != null)
                    power.Element.Remove();
                BindPowers(list, character);
                RefreshPool();
            };
            AddCell(grid, remove, column);
            return grid;
        });
        BindPowers(list, character);
        RefreshPool();
        this.FindControl<Button>("AddPower").Click += async (_, __) =>
        {
            if (character.Adept != "True")
            {
                await Tell("Adept powers require an adept.");
                return;
            }
            LoadPowers();
            bool magician = character.Magician == "True";
            RequirementFacts facts = RequirementFactsFor(character, magician, true, new HashSet<string>());
            List<CatalogItem> choices = new List<CatalogItem>();
            foreach (PowerInfo info in _powerData)
            {
                if (PowerCopies(character, info) >= info.Limit)
                    continue;
                CatalogItem item = new CatalogItem
                {
                    Id = info.Id,
                    Name = info.Name,
                    Source = info.Source,
                    Page = info.Page,
                    Requirements = info.Requirements
                };
                if (!MeetsRequirements(item, facts))
                    continue;
                if (info.Choice != PowerChoice.None && PowerChoices(character, info).Count == 0)
                    continue;
                choices.Add(item);
            }
            choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
            CatalogItem chosen = await AskCatalog("Adept Power", choices);
            if (chosen == null)
                return;
            PowerInfo selected = null;
            foreach (PowerInfo info in _powerData)
            {
                if (info.Id == chosen.Id || info.Id.Length == 0 && info.Name == chosen.Name)
                {
                    selected = info;
                    break;
                }
            }
            if (selected == null)
                return;
            string extra = string.Empty;
            if (selected.Choice != PowerChoice.None)
            {
                CatalogItem picked = await AskCatalog(selected.Choice == PowerChoice.Attribute ? "Attribute" : selected.Choice == PowerChoice.Skill ? "Skill" : "Category", PowerChoices(character, selected));
                if (picked == null)
                    return;
                extra = picked.Id.Length > 0 ? picked.Id : picked.Name;
            }
            character.AddPower(selected.Id, selected.Name, extra, selected.Points, selected.AdeptWay, selected.Action, selected.Levels, selected.MaxLevels, selected.Source, selected.Page);
            BindPowers(list, character);
            RefreshPool();
        };
    }

    private static void BindPowers(ListBox list, CharacterFile character)
    {
        AvaloniaList<PowerRow> items = new AvaloniaList<PowerRow>();
        foreach (CharacterNode power in character.Powers)
            items.Add(new PowerRow { Power = power });
        list.ItemsSource = items;
    }

    private static string PowerLabel(CharacterNode power)
    {
        string name = power.Field("name");
        string extra = power.Field("extra");
        if (extra.Length == 0)
            return name;
        string shown = extra;
        switch (extra.ToUpperInvariant())
        {
            case "BOD":
            case "AGI":
            case "REA":
            case "STR":
            case "WIL":
            case "LOG":
            case "INT":
            case "CHA":
            case "EDG":
            case "MAG":
            case "RES":
                shown = AttributeName(extra);
                break;
        }
        return name + " (" + shown + ")";
    }

    private static int PowerRatingCap(CharacterFile character, CharacterNode power)
    {
        int mag = AttributeTotal(character, "MAG");
        int cap = mag > 0 ? mag : 1;
        int maxLevels = Count(power.Field("maxlevels"));
        if (maxLevels > 0)
            cap = Math.Min(cap, maxLevels);
        int rating = Count(power.Field("rating"));
        return Math.Max(cap, rating);
    }

    private static decimal PowerPointPool(CharacterFile character)
    {
        if (character.Magician == "True" && character.Adept == "True")
        {
            int split = Count(character.MysticAdeptPowerPoints);
            int mag = AttributeTotal(character, "MAG");
            if (mag > 0 && split > mag)
                split = mag;
            return split;
        }
        int adeptMagic = AttributeTotal(character, "MAGAdept");
        if (adeptMagic > 0)
            return adeptMagic;
        if (character.Adept == "True")
            return AttributeTotal(character, "MAG");
        return 0;
    }

    private static decimal PowerPointCost(CharacterNode power)
    {
        int rating = Count(power.Field("rating"));
        if (rating <= 0)
            return 0;
        decimal points = DecimalOf(power.Field("pointsperlevel"));
        decimal cost = DecimalOf(power.Field("extrapointcost"));
        if (power.Field("discounted") == "True")
            cost -= DecimalOf(power.Field("adeptway"));
        decimal free = DecimalOf(power.Field("freepoints"));
        if (rating * points >= free)
            cost += rating * points;
        else
            cost += rating * points - free;
        return cost < 0 ? 0 : cost;
    }

    private static string PointText(decimal value)
    {
        return value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static decimal DecimalOf(string text)
    {
        decimal.TryParse(text, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out decimal value);
        return value;
    }

    private static int PowerCopies(CharacterFile character, PowerInfo info)
    {
        int count = 0;
        foreach (CharacterNode power in character.Powers)
        {
            if (info.Id.Length > 0 && power.Field("sourceid") == info.Id || power.Field("name") == info.Name)
                count++;
        }
        return count;
    }

    private static List<CatalogItem> PowerChoices(CharacterFile character, PowerInfo info)
    {
        List<CatalogItem> choices = new List<CatalogItem>();
        if (info.Choice == PowerChoice.Attribute || info.Choice == PowerChoice.Category)
        {
            foreach (string choice in info.Choices)
            {
                if (PowerExtraUsed(character, info, choice))
                    continue;
                choices.Add(new CatalogItem { Id = choice, Name = info.Choice == PowerChoice.Attribute ? AttributeName(choice) : choice });
            }
            return choices;
        }
        if (info.Choice != PowerChoice.Skill)
            return choices;
        foreach (CharacterNode skill in character.Skills)
        {
            string name = SkillName(skill);
            if (name.Length == 0 || name == info.ExcludeSkill)
                continue;
            string category = skill.Field("skillcategory");
            if (category.Length == 0 && _skillCategories != null && _skillCategories.TryGetValue(name, out string found))
                category = found;
            if (info.SkillCategories.Count > 0 && !info.SkillCategories.Contains(category))
                continue;
            if (PowerSkillRating(character, skill) < info.MinimumRating)
                continue;
            if (PowerExtraUsed(character, info, name))
                continue;
            choices.Add(new CatalogItem { Name = name });
        }
        choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
        return choices;
    }

    private static bool PowerExtraUsed(CharacterFile character, PowerInfo info, string extra)
    {
        foreach (CharacterNode power in character.Powers)
        {
            bool same = info.Id.Length > 0 && power.Field("sourceid") == info.Id || power.Field("name") == info.Name;
            if (same && power.Field("extra") == extra)
                return true;
        }
        return false;
    }

    private static int PowerSkillRating(CharacterFile character, CharacterNode skill)
    {
        int groupBase = 0;
        int groupKarma = 0;
        string groupName = SkillGroupName(skill);
        if (groupName.Length > 0)
        {
            foreach (CharacterNode group in character.SkillGroups)
            {
                if (group.Field("name") != groupName)
                    continue;
                groupBase = Count(group.Field("base"));
                groupKarma = Count(group.Field("karma"));
                break;
            }
        }
        int shownBase = groupBase > 0 ? groupBase : Count(skill.Field("base"));
        return shownBase + Count(skill.Field("karma")) + groupKarma;
    }

    private static void LoadPowers()
    {
        if (_powerData != null)
            return;
        _powerData = new List<PowerInfo>();
        _skillCategories = new Dictionary<string, string>();
        string skillsPath = DataFilePath("skills.xml");
        if (skillsPath.Length > 0)
        {
            XElement skills = XDocument.Load(skillsPath).Root?.Element("skills");
            if (skills != null)
            {
                foreach (XElement skill in skills.Elements("skill"))
                {
                    string name = skill.Element("name")?.Value ?? string.Empty;
                    string category = skill.Element("category")?.Value ?? string.Empty;
                    if (name.Length > 0 && category.Length > 0 && !_skillCategories.ContainsKey(name))
                        _skillCategories.Add(name, category);
                }
            }
        }
        string path = DataFilePath("powers.xml");
        if (path.Length == 0)
            return;
        XElement powers = XDocument.Load(path).Root?.Element("powers");
        if (powers == null)
            return;
        foreach (XElement power in powers.Elements("power"))
        {
            string name = power.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            PowerInfo info = new PowerInfo
            {
                Id = power.Element("id")?.Value ?? string.Empty,
                Name = name,
                Source = power.Element("source")?.Value ?? string.Empty,
                Page = power.Element("page")?.Value ?? string.Empty,
                Points = power.Element("points")?.Value ?? "0",
                AdeptWay = power.Element("adeptway")?.Value ?? "0",
                Action = power.Element("action")?.Value ?? string.Empty,
                Levels = power.Element("levels")?.Value == "True"
            };
            string maxLevels = power.Element("maxlevels")?.Value ?? power.Element("maxlevel")?.Value ?? string.Empty;
            if (int.TryParse(maxLevels, out int parsedMax))
                info.MaxLevels = parsedMax;
            string limit = power.Element("limit")?.Value ?? string.Empty;
            if (limit.Length > 0 && limit != "False" && int.TryParse(limit, out int parsedLimit))
                info.Limit = parsedLimit;
            XElement bonus = power.Element("bonus");
            if (bonus != null)
            {
                XElement attributes = null;
                XElement skill = null;
                XElement category = null;
                foreach (XElement node in bonus.Descendants())
                {
                    if (node.Name.LocalName == "selectattribute" && attributes == null)
                        attributes = node;
                    else if (node.Name.LocalName == "selectskill" && skill == null)
                        skill = node;
                    else if (node.Name.LocalName == "selectcategory" && category == null)
                        category = node;
                }
                if (attributes != null)
                {
                    info.Choice = PowerChoice.Attribute;
                    foreach (XElement attribute in attributes.Elements("attribute"))
                    {
                        if (attribute.Value != null && attribute.Value.Length > 0)
                            info.Choices.Add(attribute.Value.Trim());
                    }
                }
                else if (skill != null)
                {
                    info.Choice = PowerChoice.Skill;
                    info.ExcludeSkill = skill.Attribute("excludeskill")?.Value ?? string.Empty;
                    info.MinimumRating = Count(skill.Attribute("minimumrating")?.Value);
                    string oneCategory = skill.Attribute("skillcategory")?.Value ?? string.Empty;
                    if (oneCategory.Length > 0)
                        info.SkillCategories.Add(oneCategory);
                    XElement categories = skill.Element("skillcategories");
                    if (categories != null)
                    {
                        foreach (XElement item in categories.Elements("category"))
                        {
                            if (item.Value != null && item.Value.Length > 0)
                                info.SkillCategories.Add(item.Value.Trim());
                        }
                    }
                }
                else if (category != null)
                {
                    info.Choice = PowerChoice.Category;
                    foreach (XElement item in category.Elements("category"))
                    {
                        if (item.Value != null && item.Value.Length > 0)
                            info.Choices.Add(item.Value.Trim());
                    }
                }
            }
            XElement required = power.Element("required");
            if (required != null)
            {
                foreach (XElement group in required.Elements())
                {
                    if (group.Name.LocalName != "allof" && group.Name.LocalName != "oneof")
                        continue;
                    info.Requirements.Add(ReadRequirementGroup(group, group.Name.LocalName == "allof"));
                }
            }
            _powerData.Add(info);
        }
    }

    private sealed class SpiritRow
    {
        public bool Header;
        public CharacterNode Spirit;
    }

    private static Dictionary<string, bool> _spiritBoundIgnore;

    private void ShowSpirits(CharacterFile character, Action<int> spendKarma)
    {
        bool sprite = character.ResonanceEnabled == "True" && character.MagicEnabled != "True";
        Button add = this.FindControl<Button>("AddSpirit");
        add.Content = sprite ? "Add Sprite" : "Add Spirit";
        ListBox list = this.FindControl<ListBox>("SpiritList");
        list.ItemTemplate = new FuncDataTemplate<SpiritRow>((item, _) =>
        {
            if (item == null)
                return new Panel();
            if (item.Header)
                return new TextBlock { Text = sprite ? "Sprite    Force    Services    Registered" : "Spirit    Force    Services    Bound", FontWeight = FontWeight.Bold, Margin = new Thickness(0, 0, 0, 4) };
            CharacterNode spirit = item.Spirit;
            bool rowSprite = spirit.Field("type") == "Sprite";
            int max = SpiritMaxForce(character, rowSprite);
            int forceValue = Count(spirit.Field("force"));
            int servicesValue = Count(spirit.Field("services"));
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,Auto,Auto,Auto,72") };
            AddCell(grid, new TextBlock { Text = spirit.Field("name"), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }, 0);
            TextBlock forceText = new TextBlock { Text = forceValue.ToString(), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
            NumericUpDown force = new NumericUpDown
            {
                Minimum = 1,
                Maximum = Math.Max(max, forceValue),
                Value = forceValue,
                Increment = 1,
                FormatString = "0",
                MinWidth = 88,
                VerticalAlignment = VerticalAlignment.Center
            };
            force.ValueChanged += (_, __) =>
            {
                if (!force.Value.HasValue)
                    return;
                int next = (int)force.Value.Value;
                forceText.Text = next.ToString();
                spirit.SetField("force", next.ToString());
            };
            AddCell(grid, SpiritRating("Force", forceText, force), 1);
            TextBlock servicesText = new TextBlock { Text = servicesValue.ToString(), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
            NumericUpDown services = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 99,
                Value = servicesValue,
                Increment = 1,
                FormatString = "0",
                MinWidth = 88,
                VerticalAlignment = VerticalAlignment.Center
            };
            services.ValueChanged += (_, __) =>
            {
                if (!services.Value.HasValue)
                    return;
                int next = (int)services.Value.Value;
                int current = Count(spirit.Field("services"));
                if (next == current)
                    return;
                servicesText.Text = next.ToString();
                if (!character.Created)
                    spendKarma(next - current);
                spirit.SetField("services", next.ToString());
            };
            AddCell(grid, SpiritRating("Services", servicesText, services), 2);
            CheckBox bound = new CheckBox { IsChecked = spirit.Field("bound") == "True", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            bound.IsCheckedChanged += async (_, __) =>
            {
                bool on = bound.IsChecked == true;
                if (on && spirit.Field("bound") != "True" && spirit.Field("fettered") != "True" && spirit.Field("ignoreboundspiritlimit") != "True" && BoundSpiritCount(character, rowSprite) >= SpiritBoundLimit(character, rowSprite))
                {
                    bound.IsChecked = false;
                    await Tell(rowSprite
                        ? "Registered sprites cannot exceed Logic."
                        : "Bound spirits cannot exceed Charisma.");
                    return;
                }
                spirit.SetField("bound", on ? "True" : "False");
            };
            StackPanel boundLine = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            boundLine.Children.Add(bound);
            boundLine.Children.Add(new Border
            {
                BorderThickness = new Thickness(1),
                BorderBrush = Brushes.Gray,
                Padding = new Thickness(6, 2),
                Child = new TextBlock { Text = "Bound", VerticalAlignment = VerticalAlignment.Center }
            });
            AddCell(grid, boundLine, 3);
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            remove.Click += (_, __) =>
            {
                if (!character.Created)
                    spendKarma(-Count(spirit.Field("services")));
                if (spirit.Element.Parent != null)
                    spirit.Element.Remove();
                BindSpirits(list, character);
            };
            AddCell(grid, remove, 4);
            return grid;
        });
        BindSpirits(list, character);
        add.Click += async (_, __) =>
        {
            int max = SpiritMaxForce(character, sprite);
            if (max <= 0)
            {
                await Tell(sprite ? "Sprites require Resonance." : "Spirits require Magic.");
                return;
            }
            List<string> names = TraditionSpirits(character, sprite);
            if (names.Count == 0)
            {
                await Tell(sprite ? "This stream has no sprites." : "This tradition has no spirits.");
                return;
            }
            string name = await AskSpirit(names, max, sprite);
            if (name == null)
                return;
            bool ignore = SpiritIgnoresBoundLimit(name, sprite);
            bool bound = _pendingSpiritBound && !ignore;
            if (bound && BoundSpiritCount(character, sprite) >= SpiritBoundLimit(character, sprite))
            {
                await Tell(sprite
                    ? "Registered sprites cannot exceed Logic."
                    : "Bound spirits cannot exceed Charisma.");
                return;
            }
            character.AddSpirit(name, _pendingSpiritForce, _pendingSpiritServices, bound, sprite, ignore);
            if (!character.Created)
                spendKarma(_pendingSpiritServices);
            BindSpirits(list, character);
        };
    }

    private static Control RatingReadout(TextBlock value, NumericUpDown spinner)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(value);
        line.Children.Add(spinner);
        return line;
    }

    private static Control SpiritRating(string label, TextBlock value, NumericUpDown spinner)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(12, 0, 0, 0) };
        line.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(value);
        line.Children.Add(spinner);
        return line;
    }

    private static void BindSpirits(ListBox list, CharacterFile character)
    {
        AvaloniaList<SpiritRow> items = new AvaloniaList<SpiritRow>();
        bool any = false;
        foreach (CharacterNode spirit in character.Spirits)
        {
            if (!any)
            {
                items.Add(new SpiritRow { Header = true });
                any = true;
            }
            items.Add(new SpiritRow { Spirit = spirit });
        }
        list.ItemsSource = items;
    }

    private static int SpiritMaxForce(CharacterFile character, bool sprite)
    {
        int rating = AttributeTotal(character, sprite ? "RES" : "MAG");
        if (rating <= 0)
            return 0;
        return character.Created ? rating * 2 : rating;
    }

    private static int SpiritBoundLimit(CharacterFile character, bool sprite)
    {
        return AttributeTotal(character, sprite ? "LOG" : "CHA");
    }

    private static int BoundSpiritCount(CharacterFile character, bool sprite)
    {
        int count = 0;
        foreach (CharacterNode spirit in character.Spirits)
        {
            bool rowSprite = spirit.Field("type") == "Sprite";
            if (rowSprite != sprite)
                continue;
            if (spirit.Field("bound") != "True" || spirit.Field("fettered") == "True" || spirit.Field("ignoreboundspiritlimit") == "True")
                continue;
            count++;
        }
        return count;
    }

    private static List<string> TraditionSpirits(CharacterFile character, bool sprite)
    {
        List<string> names = new List<string>();
        CharacterNode tradition = character.Tradition;
        if (tradition != null)
        {
            foreach (CharacterNode spirit in tradition.Children("spirits", "spirit"))
            {
                string name = spirit.Field("name");
                if (name.Length == 0)
                    name = spirit.Element.Value == null ? string.Empty : spirit.Element.Value.Trim();
                if (name.Length > 0 && !names.Contains(name))
                    names.Add(name);
            }
            if (names.Count == 0)
            {
                foreach (string field in new[] { "spiritcombat", "spiritdetection", "spirithealth", "spiritillusion", "spiritmanipulation" })
                {
                    string name = tradition.Field(field);
                    if (name.Length > 0 && !names.Contains(name))
                        names.Add(name);
                }
            }
        }
        if (names.Count == 0)
            names.AddRange(TraditionSpiritsFromData(tradition == null ? string.Empty : tradition.Field("name"), sprite));
        names.Sort(StringComparer.CurrentCultureIgnoreCase);
        return names;
    }

    private static List<string> TraditionSpiritsFromData(string traditionName, bool sprite)
    {
        List<string> names = new List<string>();
        string path = DataFilePath(sprite ? "streams.xml" : "traditions.xml");
        if (path.Length == 0)
            return names;
        XElement traditions = XDocument.Load(path).Root?.Element("traditions");
        if (traditions == null)
            return names;
        XElement match = null;
        foreach (XElement tradition in traditions.Elements("tradition"))
        {
            if (traditionName.Length > 0 && tradition.Element("name")?.Value == traditionName)
            {
                match = tradition;
                break;
            }
            if (match == null && sprite && tradition.Element("name")?.Value == "Default")
                match = tradition;
        }
        if (match == null)
            return names;
        XElement spirits = match.Element("spirits");
        if (spirits != null)
        {
            foreach (XElement spirit in spirits.Elements("spirit"))
            {
                string name = spirit.Value == null ? string.Empty : spirit.Value.Trim();
                if (name.Length > 0 && !names.Contains(name))
                    names.Add(name);
            }
        }
        foreach (string field in new[] { "spiritcombat", "spiritdetection", "spirithealth", "spiritillusion", "spiritmanipulation" })
        {
            string name = match.Element(field)?.Value ?? string.Empty;
            if (name.Length > 0 && !names.Contains(name))
                names.Add(name);
        }
        return names;
    }

    private static bool SpiritIgnoresBoundLimit(string name, bool sprite)
    {
        if (_spiritBoundIgnore == null)
            _spiritBoundIgnore = new Dictionary<string, bool>();
        if (_spiritBoundIgnore.TryGetValue(name, out bool ignore))
            return ignore;
        ignore = false;
        string path = DataFilePath(sprite ? "streams.xml" : "traditions.xml");
        if (path.Length > 0)
        {
            XElement spirits = XDocument.Load(path).Root?.Element("spirits");
            if (spirits != null)
            {
                foreach (XElement spirit in spirits.Elements("spirit"))
                {
                    if (spirit.Element("name")?.Value != name)
                        continue;
                    ignore = spirit.Element("ignoreboundspiritlimit")?.Value == "True";
                    break;
                }
            }
        }
        _spiritBoundIgnore[name] = ignore;
        return ignore;
    }

    private async Task<string> AskSpirit(List<string> names, int maxForce, bool sprite)
    {
        Window dialog = new Window
        {
            Title = sprite ? "Sprite" : "Spirit",
            Width = 420,
            Height = 480,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        ListBox choices = new ListBox { ItemsSource = names };
        TextBlock forceText = new TextBlock { Text = maxForce.ToString(), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
        TextBlock servicesText = new TextBlock { Text = maxForce.ToString(), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
        NumericUpDown force = new NumericUpDown { Minimum = 1, Maximum = maxForce, Value = maxForce, Increment = 1, FormatString = "0", MinWidth = 88 };
        NumericUpDown services = new NumericUpDown { Minimum = 0, Maximum = 99, Value = maxForce, Increment = 1, FormatString = "0", MinWidth = 88 };
        force.ValueChanged += (_, __) =>
        {
            if (!force.Value.HasValue)
                return;
            forceText.Text = ((int)force.Value.Value).ToString();
            if (services.Value.HasValue && services.Value > force.Value)
                services.Value = force.Value;
        };
        services.ValueChanged += (_, __) =>
        {
            if (services.Value.HasValue)
                servicesText.Text = ((int)services.Value.Value).ToString();
        };
        CheckBox bound = new CheckBox { Content = sprite ? "Registered" : "Bound", IsChecked = true };
        StackPanel forceLine = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        forceLine.Children.Add(new TextBlock { Text = "Force", VerticalAlignment = VerticalAlignment.Center });
        forceLine.Children.Add(forceText);
        forceLine.Children.Add(force);
        forceLine.Children.Add(new TextBlock { Text = "Services", VerticalAlignment = VerticalAlignment.Center });
        forceLine.Children.Add(servicesText);
        forceLine.Children.Add(services);
        StackPanel bottom = new StackPanel { Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
        bottom.Children.Add(forceLine);
        bottom.Children.Add(bound);
        Button add = new Button { Content = "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        bottom.Children.Add(buttons);
        DockPanel panel = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(bottom, Dock.Bottom);
        panel.Children.Add(bottom);
        panel.Children.Add(choices);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted || !(choices.SelectedItem is string name))
            return null;
        int chosenForce = force.Value.HasValue ? (int)force.Value.Value : maxForce;
        int chosenServices = services.Value.HasValue ? (int)services.Value.Value : chosenForce;
        bool chosenBound = bound.IsChecked == true;
        _pendingSpiritForce = chosenForce;
        _pendingSpiritServices = chosenServices;
        _pendingSpiritBound = chosenBound;
        return name;
    }

    private int _pendingSpiritForce;
    private int _pendingSpiritServices;
    private bool _pendingSpiritBound;

    private sealed class SpellInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Category = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public string Type = string.Empty;
        public string Range = string.Empty;
        public string Damage = string.Empty;
        public string Duration = string.Empty;
        public string Drain = string.Empty;
        public string Descriptors = string.Empty;
        public string UseSkill = string.Empty;
        public bool SelectAttribute;
        public bool SelectText;
        public List<string> ExcludedAttributes = new List<string>();

        public override string ToString()
        {
            return Name;
        }
    }

    private sealed class SpellChoice
    {
        public SpellInfo Spell;
        public bool Limited;
        public bool Extended;
        public bool Alchemical;
    }

    private sealed class SpellRow
    {
        public bool Header;
        public string Text = string.Empty;
        public CharacterNode Spell;
    }

    private static readonly string[] MatrixAttributes = { "Attack", "Data Processing", "Firewall", "Sleaze" };
    private static List<ComplexFormInfo> _complexForms;

    private sealed class ComplexFormInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Target = string.Empty;
        public string Duration = string.Empty;
        public string Fv = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public bool SelectText;
        public bool MatrixAttribute;
        public List<RequirementGroup> Requirements = new List<RequirementGroup>();
    }

    private sealed class AIProgramInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Category = string.Empty;
        public string Requires = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public bool Advanced;
        public bool SelectText;
        public List<RequirementGroup> Requirements = new List<RequirementGroup>();
    }

    private sealed class AIProgramRow
    {
        public bool Header;
        public string Text = string.Empty;
        public CharacterNode Program;
    }

    private static List<AIProgramInfo> _aiPrograms;

    private void ShowAIPrograms(CharacterFile character, Action<int> spendKarma)
    {
        bool ai = character.AdvancedPrograms == "True";
        this.FindControl<TabItem>("AIProgramTab").IsVisible = ai || HasAny(character.AIPrograms);
        this.FindControl<Button>("AddAIProgram").IsVisible = ai;
        ListBox list = this.FindControl<ListBox>("AIProgramList");
        list.ItemTemplate = new FuncDataTemplate<AIProgramRow>((item, _) =>
        {
            if (item == null)
                return new Panel();
            if (item.Header)
                return new TextBlock { Text = item.Text, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 8, 0, 2) };
            bool removable = item.Program.Field("candelete") != "False";
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse(removable ? "*,72" : "*") };
            AddCell(grid, new TextBlock { Text = AIProgramText(item.Program), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }, 0);
            if (!removable)
                return grid;
            CharacterNode captured = item.Program;
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            remove.Click += (_, __) =>
            {
                int before = character.Created ? 0 : AIProgramKarmaTotal(character);
                bool advanced = captured.Field("isadvancedprogram") == "True";
                if (captured.Element.Parent != null)
                    captured.Element.Remove();
                if (character.Created)
                    spendKarma(advanced ? -8 : -5);
                else
                    spendKarma(AIProgramKarmaTotal(character) - before);
                BindAIPrograms(list, character);
            };
            AddCell(grid, remove, 1);
            return grid;
        });
        BindAIPrograms(list, character);
        this.FindControl<Button>("AddAIProgram").Click += async (_, __) =>
        {
            if (character.AdvancedPrograms != "True")
            {
                await Tell("Programs require an AI.");
                return;
            }
            LoadAIPrograms();
            bool magician = character.Magician == "True";
            bool adept = character.Adept == "True";
            RequirementFacts facts = RequirementFactsFor(character, magician, adept, new HashSet<string>());
            HashSet<string> owned = new HashSet<string>();
            foreach (CharacterNode program in character.AIPrograms)
            {
                if (program.Field("name").Length > 0)
                    owned.Add(program.Field("name"));
                if (program.Field("sourceid").Length > 0)
                    owned.Add(program.Field("sourceid"));
            }
            List<CatalogItem> choices = new List<CatalogItem>();
            foreach (AIProgramInfo info in _aiPrograms)
            {
                if (!AIProgramAvailable(info, owned))
                    continue;
                CatalogItem item = new CatalogItem
                {
                    Id = info.Id,
                    Name = info.Name,
                    Source = info.Source,
                    Page = info.Page,
                    Requirements = info.Requirements
                };
                if (!MeetsRequirements(item, facts))
                    continue;
                choices.Add(item);
            }
            choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
            CatalogItem chosen = await AskCatalog("Program", choices);
            if (chosen == null)
                return;
            AIProgramInfo selected = null;
            foreach (AIProgramInfo info in _aiPrograms)
            {
                if (info.Id == chosen.Id || info.Name == chosen.Name)
                {
                    selected = info;
                    break;
                }
            }
            if (selected == null)
                return;
            string extra = string.Empty;
            if (selected.SelectText)
            {
                extra = await AskText("Program", selected.Name);
                if (extra == null)
                    return;
            }
            int before = character.Created ? 0 : AIProgramKarmaTotal(character);
            if (character.AddAIProgram(selected.Id, selected.Name, selected.Advanced, selected.Requires, extra, selected.Source, selected.Page) == null)
                return;
            if (character.Created)
                spendKarma(selected.Advanced ? 8 : 5);
            else
                spendKarma(AIProgramKarmaTotal(character) - before);
            BindAIPrograms(list, character);
        };
    }

    private static void BindAIPrograms(ListBox list, CharacterFile character)
    {
        string[] order = { "Common Programs", "Hacking Programs", "Software", "Autosofts", "Advanced Programs" };
        AvaloniaList<AIProgramRow> items = new AvaloniaList<AIProgramRow>();
        List<CharacterNode> remaining = new List<CharacterNode>(character.AIPrograms);
        foreach (string category in order)
            AddAIProgramGroup(items, remaining, category);
        while (remaining.Count > 0)
        {
            string category = AIProgramCategory(remaining[0]);
            AddAIProgramGroup(items, remaining, category.Length == 0 ? "Other" : category);
        }
        list.ItemsSource = items;
    }

    private static void AddAIProgramGroup(AvaloniaList<AIProgramRow> items, List<CharacterNode> remaining, string category)
    {
        List<CharacterNode> matched = new List<CharacterNode>();
        for (int i = remaining.Count - 1; i >= 0; i--)
        {
            if (AIProgramCategory(remaining[i]) != category)
                continue;
            matched.Add(remaining[i]);
            remaining.RemoveAt(i);
        }
        if (matched.Count == 0)
            return;
        matched.Sort((left, right) => string.Compare(AIProgramText(left), AIProgramText(right), StringComparison.CurrentCultureIgnoreCase));
        items.Add(new AIProgramRow { Header = true, Text = category });
        foreach (CharacterNode program in matched)
            items.Add(new AIProgramRow { Program = program });
    }

    private static string AIProgramCategory(CharacterNode program)
    {
        LoadAIPrograms();
        string id = program.Field("sourceid");
        string name = program.Field("name");
        foreach (AIProgramInfo info in _aiPrograms)
        {
            if (id.Length > 0 && info.Id == id || info.Name == name)
                return info.Category.Length == 0 ? "Programs" : info.Category;
        }
        return program.Field("isadvancedprogram") == "True" ? "Advanced Programs" : "Programs";
    }

    private static string AIProgramText(CharacterNode program)
    {
        StringBuilder line = new StringBuilder(program.Field("name"));
        string extra = program.Field("extra");
        if (extra.Length > 0)
        {
            line.Append(" (");
            line.Append(extra);
            line.Append(')');
        }
        string requires = program.Field("requiresprogram");
        if (requires.Length > 0)
        {
            line.Append("  requires ");
            line.Append(requires);
        }
        return line.ToString();
    }

    private static int AIProgramKarmaTotal(CharacterFile character)
    {
        int normal = 0;
        int advanced = 0;
        foreach (CharacterNode program in character.AIPrograms)
        {
            if (program.Field("candelete") == "False")
                continue;
            if (program.Field("isadvancedprogram") == "True")
                advanced++;
            else
                normal++;
        }
        int normalLimit = Count(character.AINormalProgramLimit);
        int advancedLimit = Count(character.AIAdvancedProgramLimit);
        int karma = 0;
        if (normal > normalLimit)
        {
            int spare = Math.Max(0, advancedLimit - advanced);
            normal -= Math.Min(normal - normalLimit, spare);
            if (normal > normalLimit)
                karma += (normal - normalLimit) * 5;
        }
        if (advanced > advancedLimit)
            karma += (advanced - advancedLimit) * 8;
        return karma;
    }

    private static bool AIProgramAvailable(AIProgramInfo info, HashSet<string> owned)
    {
        if (info.Requires.Length > 0 && !owned.Contains(info.Requires))
            return false;
        if (info.SelectText)
            return true;
        return !owned.Contains(info.Name) && (info.Id.Length == 0 || !owned.Contains(info.Id));
    }

    private static void LoadAIPrograms()
    {
        if (_aiPrograms != null)
            return;
        _aiPrograms = new List<AIProgramInfo>();
        string path = DataFilePath("programs.xml");
        if (path.Length == 0)
            return;
        XElement programs = XDocument.Load(path).Root?.Element("programs");
        if (programs == null)
            return;
        foreach (XElement program in programs.Elements("program"))
        {
            string name = program.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            string category = program.Element("category")?.Value ?? string.Empty;
            AIProgramInfo info = new AIProgramInfo
            {
                Id = program.Element("id")?.Value ?? string.Empty,
                Name = name,
                Category = category,
                Requires = program.Element("require")?.Value ?? string.Empty,
                Source = program.Element("source")?.Value ?? string.Empty,
                Page = program.Element("page")?.Value ?? string.Empty,
                Advanced = category == "Advanced Programs",
                SelectText = program.Element("bonus")?.Element("selecttext") != null
            };
            XElement required = program.Element("required");
            if (required != null)
            {
                foreach (XElement group in required.Elements())
                {
                    if (group.Name.LocalName != "allof" && group.Name.LocalName != "oneof")
                        continue;
                    info.Requirements.Add(ReadRequirementGroup(group, group.Name.LocalName == "allof"));
                }
            }
            _aiPrograms.Add(info);
        }
    }

    private void ShowComplexForms(CharacterFile character, Action<int> spendKarma)
    {
        ListBox list = this.FindControl<ListBox>("ComplexFormList");
        list.ItemTemplate = new FuncDataTemplate<CharacterNode>((item, _) =>
        {
            if (item == null)
                return new Panel();
            bool removable = item.Field("grade").Length == 0 || item.Field("grade") == "0";
            string formula = item.Field("fv");
            bool leveled = formula.IndexOf('L') >= 0;
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse(removable ? "*,Auto,Auto,72" : "*,Auto,Auto") };
            AddCell(grid, new TextBlock { Text = ComplexFormText(item), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }, 0);
            CharacterNode captured = item;
            if (leveled)
            {
                int cap = ComplexFormLevelCap(character);
                int levelValue = Count(captured.Field("level"));
                if (levelValue < 1)
                    levelValue = 1;
                TextBlock levelText = new TextBlock { Text = levelValue.ToString(), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
                NumericUpDown level = new NumericUpDown
                {
                    Minimum = 1,
                    Maximum = Math.Max(cap, levelValue),
                    Value = levelValue,
                    Increment = 1,
                    FormatString = "0",
                    MinWidth = 88,
                    VerticalAlignment = VerticalAlignment.Center
                };
                TextBlock fadingText = new TextBlock { Text = ComplexFormFading(formula, levelValue), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
                level.ValueChanged += (_, __) =>
                {
                    if (!level.Value.HasValue)
                        return;
                    int next = (int)level.Value.Value;
                    int current = Count(captured.Field("level"));
                    if (current < 1)
                        current = 1;
                    levelText.Text = next.ToString();
                    fadingText.Text = ComplexFormFading(formula, next);
                    if (next == current)
                        return;
                    captured.SetField("level", next.ToString());
                };
                AddCell(grid, SpiritRating("Level", levelText, level), 1);
                StackPanel fadingLine = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                fadingLine.Children.Add(new TextBlock { Text = "Fading", VerticalAlignment = VerticalAlignment.Center });
                fadingLine.Children.Add(fadingText);
                AddCell(grid, fadingLine, 2);
            }
            else if (formula.Length > 0)
            {
                AddCell(grid, new TextBlock { Text = formula, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) }, 2);
            }
            if (!removable)
                return grid;
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            remove.Click += (_, __) =>
            {
                int before = character.Created ? 0 : ComplexFormKarmaTotal(character);
                if (captured.Element.Parent != null)
                    captured.Element.Remove();
                if (character.Created)
                    spendKarma(-4);
                else
                    spendKarma(ComplexFormKarmaTotal(character) - before);
                BindComplexForms(list, character);
            };
            AddCell(grid, remove, 3);
            return grid;
        });
        BindComplexForms(list, character);
        this.FindControl<Button>("AddComplexForm").Click += async (_, __) =>
        {
            if (AttributeTotal(character, "RES") <= 0)
            {
                await Tell("Complex Forms require Resonance.");
                return;
            }
            if (ComplexFormCount(character) >= AttributeTotal(character, "RES") * 2)
            {
                await Tell("The number of Complex Forms cannot exceed twice Resonance.");
                return;
            }
            LoadComplexForms();
            bool magician = character.Magician == "True";
            bool adept = character.Adept == "True";
            RequirementFacts facts = RequirementFactsFor(character, magician, adept, new HashSet<string>());
            List<CatalogItem> choices = new List<CatalogItem>();
            foreach (ComplexFormInfo info in _complexForms)
            {
                if (!ComplexFormAvailable(character, info))
                    continue;
                CatalogItem item = new CatalogItem
                {
                    Id = info.Id,
                    Name = info.Name,
                    Source = info.Source,
                    Page = info.Page,
                    Requirements = info.Requirements
                };
                if (!MeetsRequirements(item, facts))
                    continue;
                choices.Add(item);
            }
            choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
            CatalogItem chosen = await AskCatalog("Complex Form", choices);
            if (chosen == null)
                return;
            ComplexFormInfo selected = null;
            foreach (ComplexFormInfo info in _complexForms)
            {
                if (info.Id == chosen.Id || info.Name == chosen.Name)
                {
                    selected = info;
                    break;
                }
            }
            if (selected == null)
                return;
            string extra = string.Empty;
            if (selected.MatrixAttribute)
            {
                List<CatalogItem> attributes = new List<CatalogItem>();
                foreach (string attribute in MatrixAttributes)
                {
                    if (!ComplexFormHasExtra(character, selected, attribute))
                        attributes.Add(new CatalogItem { Name = attribute });
                }
                CatalogItem attributeChoice = await AskCatalog("Matrix Attribute", attributes);
                if (attributeChoice == null)
                    return;
                extra = attributeChoice.Name;
            }
            else if (selected.SelectText)
            {
                extra = await AskText("Complex Form", selected.Name);
                if (extra == null)
                    return;
            }
            if (ComplexFormCount(character) >= AttributeTotal(character, "RES") * 2)
            {
                await Tell("The number of Complex Forms cannot exceed twice Resonance.");
                return;
            }
            int before = character.Created ? 0 : ComplexFormKarmaTotal(character);
            if (character.AddComplexForm(selected.Id, selected.Name, selected.Target, selected.Duration, selected.Fv, extra, selected.Source, selected.Page) == null)
                return;
            if (character.Created)
                spendKarma(4);
            else
                spendKarma(ComplexFormKarmaTotal(character) - before);
            BindComplexForms(list, character);
        };
    }

    private static void BindComplexForms(ListBox list, CharacterFile character)
    {
        List<CharacterNode> forms = new List<CharacterNode>(character.ComplexForms);
        forms.Sort((left, right) => string.Compare(ComplexFormText(left), ComplexFormText(right), StringComparison.CurrentCultureIgnoreCase));
        list.ItemsSource = forms;
    }

    private static string ComplexFormText(CharacterNode form)
    {
        StringBuilder line = new StringBuilder(form.Field("name"));
        string extra = form.Field("extra");
        if (extra.Length > 0)
        {
            line.Append(" (");
            line.Append(extra);
            line.Append(')');
        }
        string target = form.Field("target");
        if (target.Length > 0)
        {
            line.Append("  ");
            line.Append(target);
        }
        string duration = ComplexFormDuration(form.Field("duration"));
        if (duration.Length > 0)
        {
            line.Append("  ");
            line.Append(duration);
        }
        string fading = form.Field("fv");
        if (fading.Length > 0)
        {
            line.Append("  ");
            line.Append(fading);
        }
        return line.ToString();
    }

    private static int ComplexFormLevelCap(CharacterFile character)
    {
        int cap = AttributeTotal(character, "RES") * 2;
        return cap < 1 ? 1 : cap;
    }

    private static string ComplexFormFading(string formula, int level)
    {
        if (formula.Length == 0 || formula.IndexOf('L') < 0)
            return formula;
        string expression = formula.Replace("L", level.ToString());
        int sign = expression.IndexOf('+');
        if (sign < 0)
            sign = expression.IndexOf('-', 1);
        decimal value;
        if (sign < 0)
        {
            if (!decimal.TryParse(expression, out value))
                return formula;
        }
        else
        {
            if (!decimal.TryParse(expression.Substring(0, sign), out decimal left) || !decimal.TryParse(expression.Substring(sign + 1), out decimal right))
                return formula;
            value = expression[sign] == '+' ? left + right : left - right;
        }
        int fading = value >= 0 ? (int)decimal.Ceiling(value) : (int)decimal.Floor(value);
        if (fading < 2)
            fading = 2;
        return fading.ToString();
    }

    private static string ComplexFormDuration(string value)
    {
        switch (value.ToUpperInvariant())
        {
            case "P":
                return "Permanent";
            case "S":
                return "Sustained";
            case "I":
                return "Instant";
            case "SPECIAL":
                return "Special";
            default:
                return value;
        }
    }

    private static int ComplexFormCount(CharacterFile character)
    {
        int count = 0;
        foreach (CharacterNode form in character.ComplexForms)
            count++;
        return count;
    }

    private static int ComplexFormKarmaTotal(CharacterFile character)
    {
        int used = 0;
        foreach (CharacterNode form in character.ComplexForms)
        {
            string grade = form.Field("grade");
            if (grade.Length > 0 && grade != "0")
                continue;
            used++;
        }
        return Math.Max(0, used - Count(character.CfpLimit)) * 4;
    }

    private static bool ComplexFormAvailable(CharacterFile character, ComplexFormInfo info)
    {
        if (info.MatrixAttribute)
        {
            foreach (string attribute in MatrixAttributes)
            {
                if (!ComplexFormHasExtra(character, info, attribute))
                    return true;
            }
            return false;
        }
        if (info.SelectText)
            return true;
        return !ComplexFormOwned(character, info);
    }

    private static bool ComplexFormOwned(CharacterFile character, ComplexFormInfo info)
    {
        foreach (CharacterNode form in character.ComplexForms)
        {
            if ((info.Id.Length > 0 && form.Field("sourceid") == info.Id) || form.Field("name") == info.Name)
                return true;
        }
        return false;
    }

    private static bool ComplexFormHasExtra(CharacterFile character, ComplexFormInfo info, string extra)
    {
        foreach (CharacterNode form in character.ComplexForms)
        {
            bool same = (info.Id.Length > 0 && form.Field("sourceid") == info.Id) || form.Field("name") == info.Name;
            if (same && form.Field("extra") == extra)
                return true;
        }
        return false;
    }

    private static void LoadComplexForms()
    {
        if (_complexForms != null)
            return;
        _complexForms = new List<ComplexFormInfo>();
        string path = DataFilePath("complexforms.xml");
        if (path.Length == 0)
            return;
        XElement forms = XDocument.Load(path).Root?.Element("complexforms");
        if (forms == null)
            return;
        foreach (XElement form in forms.Elements("complexform"))
        {
            string name = form.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            ComplexFormInfo info = new ComplexFormInfo
            {
                Id = form.Element("id")?.Value ?? string.Empty,
                Name = name,
                Target = form.Element("target")?.Value ?? string.Empty,
                Duration = form.Element("duration")?.Value ?? string.Empty,
                Fv = form.Element("fv")?.Value ?? string.Empty,
                Source = form.Element("source")?.Value ?? string.Empty,
                Page = form.Element("page")?.Value ?? string.Empty
            };
            XElement select = form.Element("bonus")?.Element("selecttext");
            if (select != null)
            {
                info.SelectText = true;
                string xpath = select.Attribute("xpath")?.Value ?? string.Empty;
                info.MatrixAttribute = xpath.IndexOf("matrixattributes", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            XElement required = form.Element("required");
            if (required != null)
            {
                foreach (XElement group in required.Elements())
                {
                    if (group.Name.LocalName != "allof" && group.Name.LocalName != "oneof")
                        continue;
                    info.Requirements.Add(ReadRequirementGroup(group, group.Name.LocalName == "allof"));
                }
            }
            _complexForms.Add(info);
        }
    }

    private static List<SpellInfo> _spellData;

    private void ShowSpells(CharacterFile character, Action<int> spendKarma)
    {
        ListBox list = this.FindControl<ListBox>("SpellList");
        list.ItemTemplate = new FuncDataTemplate<SpellRow>((item, _) =>
        {
            if (item == null)
                return new Panel();
            if (item.Header)
                return new TextBlock { Text = item.Text, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 8, 0, 2) };
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,72") };
            AddCell(grid, new TextBlock { Text = SpellText(item.Spell), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }, 0);
            CharacterNode captured = item.Spell;
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            remove.Click += (_, __) =>
            {
                int before = character.Created ? 0 : SpellKarmaTotal(character);
                bool refund = captured.Field("grade") == "0" && captured.Field("freebonus") != "True";
                if (captured.Element.Parent != null)
                    captured.Element.Remove();
                if (character.Created)
                {
                    if (refund)
                        spendKarma(-5);
                }
                else
                    spendKarma(SpellKarmaTotal(character) - before);
                BindSpells(list, character);
            };
            AddCell(grid, remove, 1);
            return grid;
        });
        BindSpells(list, character);
        Button add = this.FindControl<Button>("AddSpell");
        add.Click += async (_, __) =>
        {
            if (FocusMagic(character) <= 0)
            {
                await Tell("Spells require Magic.");
                return;
            }
            SpellChoice chosen = await AskSpell(character);
            if (chosen == null)
                return;
            string extra = string.Empty;
            if (chosen.Spell.SelectAttribute)
            {
                extra = await AskAttribute(character, chosen.Spell);
                if (extra == null)
                    return;
            }
            else if (chosen.Spell.SelectText)
            {
                extra = await AskText("Spell", chosen.Spell.Name);
                if (extra == null)
                    return;
            }
            bool customExtended = chosen.Extended && chosen.Spell.Descriptors.IndexOf("Extended Area", StringComparison.OrdinalIgnoreCase) < 0;
            int before = character.Created ? 0 : SpellKarmaTotal(character);
            if (character.AddSpell(chosen.Spell.Id, chosen.Spell.Name, chosen.Spell.Descriptors, chosen.Spell.Category, chosen.Spell.Type, chosen.Spell.Range, chosen.Spell.Damage, chosen.Spell.Duration, chosen.Spell.Drain, chosen.Spell.UseSkill, chosen.Limited, chosen.Extended, customExtended, chosen.Alchemical, chosen.Spell.Source, chosen.Spell.Page, extra) == null)
                return;
            if (character.Created)
                spendKarma(5);
            else
                spendKarma(SpellKarmaTotal(character) - before);
            BindSpells(list, character);
        };
    }

    private static void BindSpells(ListBox list, CharacterFile character)
    {
        string[] order = { "Combat", "Detection", "Health", "Illusion", "Manipulation", "Enchantments", "Rituals" };
        AvaloniaList<SpellRow> items = new AvaloniaList<SpellRow>();
        List<CharacterNode> remaining = new List<CharacterNode>(character.Spells);
        foreach (string category in order)
            AddSpellGroup(items, remaining, category);
        while (remaining.Count > 0)
        {
            string category = remaining[0].Field("category");
            AddSpellGroup(items, remaining, category.Length == 0 ? "Other" : category);
        }
        list.ItemsSource = items;
    }

    private static void AddSpellGroup(AvaloniaList<SpellRow> items, List<CharacterNode> remaining, string category)
    {
        List<CharacterNode> matched = new List<CharacterNode>();
        for (int i = remaining.Count - 1; i >= 0; i--)
        {
            string spellCategory = remaining[i].Field("category");
            if (category == "Other")
            {
                if (spellCategory.Length > 0)
                    continue;
            }
            else if (spellCategory != category)
            {
                continue;
            }
            matched.Add(remaining[i]);
            remaining.RemoveAt(i);
        }
        if (matched.Count == 0)
            return;
        matched.Sort((left, right) => string.Compare(SpellText(left), SpellText(right), StringComparison.CurrentCultureIgnoreCase));
        items.Add(new SpellRow { Header = true, Text = category });
        foreach (CharacterNode spell in matched)
            items.Add(new SpellRow { Spell = spell });
    }

    private static string SpellText(CharacterNode spell)
    {
        StringBuilder line = new StringBuilder(spell.Field("name"));
        string extra = spell.Field("extra");
        if (extra.Length > 0)
        {
            string shown = AttributeName(extra);
            line.Append(" (");
            line.Append(shown.Length == 0 ? extra : shown);
            line.Append(')');
        }
        if (spell.Field("limited") == "True")
            line.Append(" (Limited)");
        if (spell.Field("extended") == "True")
            line.Append(" (Extended)");
        if (spell.Field("alchemical") == "True")
            line.Append(" (Alchemical)");
        foreach (string field in new[] { "type", "range", "damage", "duration", "dv" })
        {
            string value = spell.Field(field);
            if (value.Length == 0)
                continue;
            line.Append("  ");
            line.Append(value);
        }
        return line.ToString();
    }

    private static int SpellKarmaTotal(CharacterFile character)
    {
        int spells = 0;
        int rituals = 0;
        int preparations = 0;
        foreach (CharacterNode spell in character.Spells)
        {
            if (spell.Field("grade") != "0" && spell.Field("grade").Length > 0)
                continue;
            if (spell.Field("freebonus") == "True")
                continue;
            if (spell.Field("alchemical") == "True")
                preparations++;
            else if (spell.Field("category") == "Rituals")
                rituals++;
            else
                spells++;
        }
        int pool = Count(character.SpellLimit);
        int paid = Math.Max(0, spells - pool);
        pool = Math.Max(0, pool - spells);
        paid += Math.Max(0, rituals - pool);
        pool = Math.Max(0, pool - rituals);
        paid += Math.Max(0, preparations - pool);
        return paid * 5;
    }

    private static void LoadSpellData()
    {
        if (_spellData != null)
            return;
        _spellData = new List<SpellInfo>();
        string path = DataFilePath("spells.xml");
        if (path.Length == 0)
            return;
        XElement root = XDocument.Load(path).Root;
        if (root == null)
            return;
        Dictionary<string, string> skills = new Dictionary<string, string>();
        XElement categories = root.Element("categories");
        if (categories != null)
        {
            foreach (XElement category in categories.Elements("category"))
            {
                if (category.Value.Length == 0)
                    continue;
                skills[category.Value] = category.Attribute("useskill")?.Value ?? string.Empty;
            }
        }
        XElement spells = root.Element("spells");
        if (spells == null)
            return;
        foreach (XElement spell in spells.Elements("spell"))
        {
            string name = spell.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            string category = spell.Element("category")?.Value ?? string.Empty;
            SpellInfo info = new SpellInfo
            {
                Id = spell.Element("id")?.Value ?? string.Empty,
                Name = name,
                Category = category,
                Source = spell.Element("source")?.Value ?? string.Empty,
                Page = spell.Element("page")?.Value ?? string.Empty,
                Type = spell.Element("type")?.Value ?? string.Empty,
                Range = spell.Element("range")?.Value ?? string.Empty,
                Damage = spell.Element("damage")?.Value ?? string.Empty,
                Duration = spell.Element("duration")?.Value ?? string.Empty,
                Drain = spell.Element("dv")?.Value ?? string.Empty,
                Descriptors = spell.Element("descriptor")?.Value ?? string.Empty,
                UseSkill = spell.Element("useskill")?.Value ?? string.Empty
            };
            if (info.UseSkill.Length == 0 && skills.TryGetValue(category, out string skill))
                info.UseSkill = skill;
            XElement select = spell.Element("bonus")?.Element("selectattribute");
            if (select != null)
            {
                info.SelectAttribute = true;
                foreach (XElement excluded in select.Elements("excludeattribute"))
                {
                    if (excluded.Value.Length > 0)
                        info.ExcludedAttributes.Add(excluded.Value);
                }
            }
            info.SelectText = spell.Element("bonus")?.Element("selecttext") != null;
            _spellData.Add(info);
        }
        _spellData.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
    }

    private async Task<SpellChoice> AskSpell(CharacterFile character)
    {
        LoadSpellData();
        List<SpellInfo> available = new List<SpellInfo>();
        foreach (SpellInfo spell in _spellData)
        {
            if (SpellTaken(character, spell))
                continue;
            available.Add(spell);
        }
        if (available.Count == 0)
        {
            await Tell("Nothing available to add.");
            return null;
        }
        Window dialog = new Window
        {
            Title = "Spell",
            Width = 480,
            Height = 560,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        List<string> categories = new List<string>();
        foreach (SpellInfo spell in available)
        {
            if (spell.Category.Length > 0 && !categories.Contains(spell.Category))
                categories.Add(spell.Category);
        }
        categories.Sort(StringComparer.CurrentCultureIgnoreCase);
        categories.Insert(0, "All");
        ComboBox category = new ComboBox { ItemsSource = categories, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
        TextBox filter = new TextBox { Watermark = "Filter" };
        CheckBox limited = new CheckBox { Content = "Limited" };
        CheckBox extended = new CheckBox { Content = "Extended" };
        CheckBox alchemical = new CheckBox { Content = "Alchemical" };
        ListBox choices = new ListBox();
        void RefreshChoices()
        {
            string selected = category.SelectedItem as string ?? "All";
            string text = filter.Text == null ? string.Empty : filter.Text.Trim();
            List<SpellInfo> match = new List<SpellInfo>();
            foreach (SpellInfo spell in available)
            {
                if (selected != "All" && spell.Category != selected)
                    continue;
                if (text.Length > 0 && spell.Name.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                match.Add(spell);
            }
            choices.ItemsSource = match;
        }
        category.SelectionChanged += (_, __) => RefreshChoices();
        filter.TextChanged += (_, __) => RefreshChoices();
        RefreshChoices();
        Button add = new Button { Content = "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel flags = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        flags.Children.Add(limited);
        flags.Children.Add(extended);
        flags.Children.Add(alchemical);
        StackPanel top = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 0, 8) };
        top.Children.Add(category);
        top.Children.Add(filter);
        top.Children.Add(flags);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        DockPanel panel = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(buttons, Dock.Bottom);
        panel.Children.Add(top);
        panel.Children.Add(buttons);
        panel.Children.Add(choices);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted || !(choices.SelectedItem is SpellInfo selectedSpell))
            return null;
        return new SpellChoice
        {
            Spell = selectedSpell,
            Limited = limited.IsChecked == true,
            Extended = extended.IsChecked == true,
            Alchemical = alchemical.IsChecked == true
        };
    }

    private static bool SpellTaken(CharacterFile character, SpellInfo spell)
    {
        if (spell.SelectText)
            return false;
        if (!spell.SelectAttribute)
        {
            foreach (CharacterNode owned in character.Spells)
            {
                if (owned.Field("name") == spell.Name || owned.Field("sourceid") == spell.Id && spell.Id.Length > 0)
                    return true;
            }
            return false;
        }
        foreach (string abbrev in SpellAttributes(character, spell))
        {
            bool used = false;
            foreach (CharacterNode owned in character.Spells)
            {
                if (owned.Field("name") != spell.Name && !(spell.Id.Length > 0 && owned.Field("sourceid") == spell.Id))
                    continue;
                if (owned.Field("extra") == abbrev)
                    used = true;
            }
            if (!used)
                return false;
        }
        return true;
    }

    private static List<string> SpellAttributes(CharacterFile character, SpellInfo spell)
    {
        string[] abbrevs = { "BOD", "AGI", "REA", "STR", "CHA", "INT", "LOG", "WIL", "EDG", "MAG", "RES", "DEP" };
        List<string> allowed = new List<string>();
        bool magic = character.MagicEnabled == "True";
        foreach (string abbrev in abbrevs)
        {
            if (spell.ExcludedAttributes.Contains(abbrev))
                continue;
            if (abbrev == "MAG" && !magic)
                continue;
            if (abbrev == "RES" && character.ResonanceEnabled != "True")
                continue;
            if (abbrev == "DEP" && AttributeTotal(character, "DEP") <= 0)
                continue;
            allowed.Add(abbrev);
        }
        return allowed;
    }

    private async Task<string> AskAttribute(CharacterFile character, SpellInfo spell)
    {
        List<string> abbrevs = SpellAttributes(character, spell);
        List<CatalogItem> choices = new List<CatalogItem>();
        foreach (string abbrev in abbrevs)
        {
            bool used = false;
            foreach (CharacterNode owned in character.Spells)
            {
                if ((owned.Field("name") == spell.Name || spell.Id.Length > 0 && owned.Field("sourceid") == spell.Id) && owned.Field("extra") == abbrev)
                    used = true;
            }
            if (used)
                continue;
            choices.Add(new CatalogItem { Name = AttributeName(abbrev), Id = abbrev });
        }
        CatalogItem chosen = await AskCatalog("Attribute", choices);
        return chosen == null ? null : chosen.Id;
    }

    private sealed class QualityInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public int Karma;
        public string Category = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public bool Contribute = true;
        public bool NeedsExtra;
        public bool NoLevels;
        public int Limit = -1;
        public int ChargenLimit = -1;

        public int MaxLevels(bool created)
        {
            if (NoLevels)
                return 0;
            if (!created && ChargenLimit >= 0)
                return ChargenLimit;
            return Limit < 0 ? 0 : Limit;
        }

        public override string ToString()
        {
            return Name + "    " + Karma;
        }
    }

    private sealed class QualityRow
    {
        public bool Header;
        public string Text = string.Empty;
        public CharacterNode Quality;
        public int Levels;
        public int MaxLevels;
    }

    private static List<QualityInfo> _qualityData;

    private void ShowQualityEditor(CharacterFile character, Action<int> spendKarma)
    {
        ListBox list = this.FindControl<ListBox>("QualityList");
        list.ItemTemplate = new FuncDataTemplate<QualityRow>((item, _) =>
        {
            if (item == null)
                return new Panel();
            if (item.Header)
                return new TextBlock { Text = item.Text, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 8, 0, 2) };
            bool leveled = item.MaxLevels > 1;
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse(leveled ? "*,72,50,72" : "*,50,72") };
            string text = item.Quality.Field("name");
            string extra = item.Quality.Field("extra");
            if (extra.Length > 0)
                text += " (" + extra + ")";
            if (item.MaxLevels == 1)
                text += " " + item.Levels;
            AddCell(grid, new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap }, 0);
            int column = 1;
            if (leveled)
            {
                CharacterNode captured = item.Quality;
                int shown = item.Levels;
                NumericUpDown level = new NumericUpDown
                {
                    Minimum = 1,
                    Maximum = Math.Max(item.MaxLevels, shown),
                    Value = shown,
                    Increment = 1,
                    FormatString = "0",
                    Width = 72,
                    VerticalAlignment = VerticalAlignment.Center
                };
                level.ValueChanged += (_, __) =>
                {
                    int next = level.Value.HasValue ? (int)level.Value.Value : shown;
                    if (next == QualityLevel(character, captured))
                        return;
                    SetQualityLevel(character, captured, next, spendKarma);
                    BindQualities(list, character);
                    if (captured.Field("name") == "Bilingual")
                        RefreshKnowledgeLanguages();
                };
                AddCell(grid, level, column);
                column++;
            }
            int karma = Count(item.Quality.Field("bp")) * Math.Max(item.Levels, 1);
            AddCell(grid, new TextBlock { Text = karma.ToString(), VerticalAlignment = VerticalAlignment.Center }, column);
            column++;
            if (CanRemoveQuality(item.Quality))
            {
                CharacterNode captured = item.Quality;
                Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
                remove.Click += (_, __) =>
                {
                    List<CharacterNode> copies = item.MaxLevels > 0 ? QualityCopies(character, captured) : new List<CharacterNode> { captured };
                    foreach (CharacterNode copy in copies)
                    {
                        int cost = Count(copy.Field("bp"));
                        bool contribute = copy.Field("contributetobp") != "False";
                        if (copy.Element.Parent != null)
                            copy.Element.Remove();
                        if (contribute)
                            spendKarma(-cost);
                    }
                    BindQualities(list, character);
                    if (captured.Field("name") == "Bilingual")
                        RefreshKnowledgeLanguages();
                };
                AddCell(grid, remove, column);
            }
            return grid;
        });
        BindQualities(list, character);
        Button add = this.FindControl<Button>("AddQuality");
        add.IsVisible = true;
        add.Click += async (_, __) =>
        {
            QualityInfo chosen = await AskQuality();
            if (chosen == null)
                return;
            string extra = string.Empty;
            if (chosen.NeedsExtra)
            {
                extra = await AskText("Quality", chosen.Name);
                if (extra == null)
                    return;
            }
            if (character.AddQuality(chosen.Id, chosen.Name, extra, chosen.Karma, chosen.Category, chosen.Source, chosen.Page, chosen.Contribute) == null)
                return;
            if (chosen.Contribute)
                spendKarma(chosen.Karma);
            BindQualities(list, character);
            if (chosen.Name == "Bilingual")
                RefreshKnowledgeLanguages();
        };
    }

    private static void BindQualities(ListBox list, CharacterFile character)
    {
        AvaloniaList<QualityRow> items = new AvaloniaList<QualityRow>();
        AddQualityGroup(items, character, "Negative");
        AddQualityGroup(items, character, "Positive");
        List<string> others = new List<string>();
        foreach (CharacterNode quality in character.Qualities)
        {
            string type = quality.Field("qualitytype");
            if (type == "Negative" || type == "Positive" || type.Length == 0 || others.Contains(type))
                continue;
            others.Add(type);
        }
        foreach (string type in others)
            AddQualityGroup(items, character, type);
        list.ItemsSource = items;
    }

    private static void AddQualityGroup(AvaloniaList<QualityRow> items, CharacterFile character, string type)
    {
        bool header = false;
        HashSet<string> seen = new HashSet<string>();
        foreach (CharacterNode quality in character.Qualities)
        {
            if (quality.Field("qualitytype") != type)
                continue;
            int max = QualityMaxLevels(quality, character.Created);
            if (max > 0 && !seen.Add(QualityKey(quality)))
                continue;
            if (!header)
            {
                items.Add(new QualityRow { Header = true, Text = type });
                header = true;
            }
            items.Add(new QualityRow
            {
                Quality = quality,
                Levels = max > 0 ? QualityLevel(character, quality) : 1,
                MaxLevels = max
            });
        }
    }

    private static void SetQualityLevel(CharacterFile character, CharacterNode quality, int level, Action<int> spendKarma)
    {
        if (level < 1)
            level = 1;
        List<CharacterNode> copies = QualityCopies(character, quality);
        int current = copies.Count;
        if (level == current || copies.Count == 0)
            return;
        CharacterNode sample = copies[0];
        int cost = Count(sample.Field("bp"));
        bool contribute = sample.Field("contributetobp") != "False";
        if (level > current)
        {
            for (int i = current; i < level; i++)
            {
                CharacterNode added = character.AddQuality(sample.Field("sourceid"), sample.Field("name"), sample.Field("extra"), cost, sample.Field("qualitytype"), sample.Field("source"), sample.Field("page"), contribute);
                if (added != null && sample.Field("sourcename").Length > 0)
                    added.SetField("sourcename", sample.Field("sourcename"));
            }
            if (contribute)
                spendKarma(cost * (level - current));
            return;
        }
        int removed = 0;
        for (int i = copies.Count - 1; i >= 0 && current - removed > level; i--)
        {
            if (!CanRemoveQuality(copies[i]))
                continue;
            if (copies[i].Element.Parent != null)
                copies[i].Element.Remove();
            removed++;
        }
        if (contribute && removed > 0)
            spendKarma(-cost * removed);
    }

    private static int QualityLevel(CharacterFile character, CharacterNode quality)
    {
        return QualityCopies(character, quality).Count;
    }

    private static List<CharacterNode> QualityCopies(CharacterFile character, CharacterNode quality)
    {
        List<CharacterNode> copies = new List<CharacterNode>();
        string key = QualityKey(quality);
        foreach (CharacterNode other in character.Qualities)
        {
            if (QualityKey(other) == key)
                copies.Add(other);
        }
        return copies;
    }

    private static string QualityKey(CharacterNode quality)
    {
        string id = quality.Field("sourceid");
        if (id.Length == 0)
            id = quality.Field("name");
        return id + "|" + quality.Field("extra") + "|" + quality.Field("qualitytype") + "|" + quality.Field("sourcename");
    }

    private static int QualityMaxLevels(CharacterNode quality, bool created)
    {
        LoadQualityData();
        string id = quality.Field("sourceid");
        foreach (QualityInfo info in _qualityData)
        {
            if (id.Length > 0 && info.Id == id)
                return info.MaxLevels(created);
            if (id.Length == 0 && info.Name == quality.Field("name"))
                return info.MaxLevels(created);
        }
        return 0;
    }

    private static bool CanRemoveQuality(CharacterNode quality)
    {
        string source = quality.Field("qualitysource");
        return source.Length == 0 || source == "Selected" || source == "MetatypeRemovable";
    }

    private async Task<QualityInfo> AskQuality()
    {
        LoadQualityData();
        Window dialog = new Window
        {
            Title = "Quality",
            Width = 480,
            Height = 560,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        List<string> categories = new List<string> { "Negative", "Positive" };
        foreach (QualityInfo quality in _qualityData)
        {
            if (quality.Category.Length > 0 && !categories.Contains(quality.Category))
                categories.Add(quality.Category);
        }
        categories.Add("All");
        ComboBox category = new ComboBox { ItemsSource = categories, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
        TextBox filter = new TextBox { Watermark = "Filter" };
        ListBox choices = new ListBox();
        void RefreshChoices()
        {
            string selected = category.SelectedItem as string ?? "All";
            string text = filter.Text == null ? string.Empty : filter.Text.Trim();
            List<QualityInfo> match = new List<QualityInfo>();
            foreach (QualityInfo quality in _qualityData)
            {
                if (selected != "All" && quality.Category != selected)
                    continue;
                if (text.Length > 0 && quality.Name.IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                match.Add(quality);
            }
            choices.ItemsSource = match;
        }
        category.SelectionChanged += (_, __) => RefreshChoices();
        filter.TextChanged += (_, __) => RefreshChoices();
        RefreshChoices();
        Button add = new Button { Content = "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        DockPanel panel = new DockPanel { Margin = new Thickness(12) };
        StackPanel top = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 0, 8) };
        DockPanel.SetDock(top, Dock.Top);
        top.Children.Add(category);
        top.Children.Add(filter);
        DockPanel.SetDock(buttons, Dock.Bottom);
        buttons.Margin = new Thickness(0, 8, 0, 0);
        panel.Children.Add(top);
        panel.Children.Add(buttons);
        panel.Children.Add(choices);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted)
            return null;
        return choices.SelectedItem as QualityInfo;
    }

    private async Task<string> AskText(string title, string prompt)
    {
        Window dialog = new Window
        {
            Title = title,
            Width = 420,
            Height = 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        TextBox value = new TextBox { Watermark = prompt };
        Button add = new Button { Content = "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        StackPanel panel = new StackPanel { Margin = new Thickness(12), Spacing = 8 };
        panel.Children.Add(new TextBlock { Text = prompt });
        panel.Children.Add(value);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted)
            return null;
        return value.Text == null ? string.Empty : value.Text.Trim();
    }

    private static void LoadQualityData()
    {
        if (_qualityData != null)
            return;
        _qualityData = new List<QualityInfo>();
        string path = DataFilePath("qualities.xml");
        if (path.Length == 0)
            return;
        XElement qualities = XDocument.Load(path).Root?.Element("qualities");
        if (qualities == null)
            return;
        foreach (XElement quality in qualities.Elements("quality"))
        {
            string name = quality.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            QualityInfo info = new QualityInfo
            {
                Id = quality.Element("id")?.Value ?? string.Empty,
                Name = name,
                Category = quality.Element("category")?.Value ?? string.Empty,
                Source = quality.Element("source")?.Value ?? string.Empty,
                Page = quality.Element("page")?.Value ?? string.Empty,
                Contribute = (quality.Element("contributetobp")?.Value ?? string.Empty) != "False"
            };
            int.TryParse(quality.Element("karma")?.Value, out info.Karma);
            info.NoLevels = quality.Element("nolevels") != null;
            if (int.TryParse(quality.Element("limit")?.Value, out int limit))
                info.Limit = limit;
            if (int.TryParse(quality.Element("chargenlimit")?.Value, out int chargenLimit))
                info.ChargenLimit = chargenLimit;
            XElement bonus = quality.Element("bonus");
            if (bonus != null)
            {
                foreach (XElement child in bonus.Elements())
                {
                    info.NeedsExtra = true;
                    break;
                }
            }
            _qualityData.Add(info);
        }
    }

    private static List<string> QualityLines(CharacterFile character)
    {
        List<string> lines = new List<string>();
        AddQualities(lines, character.Qualities, "Negative");
        AddQualities(lines, character.Qualities, "Positive");
        AddQualities(lines, character.Qualities, null);
        return lines;
    }

    private static void AddQualities(List<string> lines, IEnumerable<CharacterNode> qualities, string type)
    {
        foreach (CharacterNode quality in qualities)
        {
            string qualityType = quality.Field("qualitytype");
            if (type == null)
            {
                if (qualityType == "Negative" || qualityType == "Positive")
                    continue;
            }
            else if (qualityType != type)
            {
                continue;
            }
            int later = LaterCopies(qualities, quality);
            if (later < 0)
                continue;
            string line = Join(quality, "extra");
            int max = QualityMaxLevels(quality, true);
            if (max > 0)
                line += " " + (later + 1);
            else if (later > 0)
                line += " (" + (later + 1) + ")";
            lines.Add(line);
        }
    }

    private static int LaterCopies(IEnumerable<CharacterNode> qualities, CharacterNode quality)
    {
        int counter = 0;
        bool seen = false;
        foreach (CharacterNode other in qualities)
        {
            if (other.Element == quality.Element)
            {
                seen = true;
                continue;
            }
            if (other.Field("name") != quality.Field("name") || other.Field("extra") != quality.Field("extra"))
                continue;
            if (!seen)
                return -1;
            counter++;
        }
        return counter;
    }

    private sealed class GearInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Category = string.Empty;
        public string Cost = string.Empty;
        public decimal CostFor = 1;
        public string Capacity = string.Empty;
        public string ArmorCapacity = string.Empty;
        public string Avail = string.Empty;
        public string Weight = string.Empty;
        public string MinRating = string.Empty;
        public string MaxRating = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public string AmmoFor = string.Empty;
        public string Addons = string.Empty;
        public bool RequiresParent;
        public bool NeedsExtra;
        public List<GearWeaponGrant> Weapons = new List<GearWeaponGrant>();
    }

    private sealed class GearWeaponGrant
    {
        public string Name = string.Empty;
        public string Rating = string.Empty;
    }

    private sealed class GearChoice
    {
        public GearInfo Item;
        public int Rating;
        public string Extra = string.Empty;
        public string Cost = string.Empty;
        public decimal Quantity = 1;
    }

    private sealed class GearRow
    {
        public bool Header;
        public string Text = string.Empty;
        public CharacterNode Gear;
    }

    private static List<GearInfo> _gear;
    private static List<string> _gearCategories;

    private void ShowGears(CharacterFile character, Action refresh)
    {
        ListBox list = this.FindControl<ListBox>("GearList");
        list.ItemTemplate = new FuncDataTemplate<GearRow>((item, _) =>
        {
            if (item == null)
                return new Panel();
            if (item.Header)
                return new TextBlock { Text = item.Text, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 8, 0, 2) };
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,72") };
            StackPanel text = new StackPanel();
            text.Children.Add(new TextBlock { Text = GearText(item.Gear), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
            string children = GearChildren(item.Gear, "    ");
            if (children.Length > 0)
                text.Children.Add(new TextBlock { Text = children, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            AddCell(grid, text, 0);
            CharacterNode captured = item.Gear;
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            remove.Click += (_, __) =>
            {
                decimal nuyen = GearNuyen(captured);
                if (captured.Element.Parent != null)
                    captured.Element.Remove();
                SpendNuyen(character, nuyen, refresh);
                BindGears(list, character);
            };
            AddCell(grid, remove, 1);
            return grid;
        });
        BindGears(list, character);
        this.FindControl<Button>("AddGear").Click += async (_, __) =>
        {
            GearChoice choice = await AskGear();
            if (choice == null)
                return;
            GearInfo selected = choice.Item;
            decimal costFor = selected.CostFor <= 0 ? 1 : selected.CostFor;
            CharacterNode added = character.AddGear(selected.Id, selected.Name, selected.Category, choice.Rating, selected.MinRating, selected.MaxRating, choice.Quantity, costFor, choice.Cost, selected.Capacity, selected.ArmorCapacity, selected.Avail, selected.Weight, choice.Extra, selected.Source, selected.Page);
            if (added == null)
                return;
            SpendNuyen(character, -GearNuyen(added), refresh);
            BindGears(list, character);
        };
    }

    private async Task<GearChoice> AskGear()
    {
        LoadGear();
        List<CatalogItem> categories = new List<CatalogItem>();
        foreach (string category in _gearCategories)
        {
            bool any = false;
            foreach (GearInfo info in _gear)
            {
                if (info.RequiresParent)
                    continue;
                if (info.Category == category)
                {
                    any = true;
                    break;
                }
            }
            if (any)
                categories.Add(new CatalogItem { Name = category });
        }
        CatalogItem categoryChoice = await AskCatalog("Category", categories);
        if (categoryChoice == null)
            return null;
        List<CatalogItem> choices = new List<CatalogItem>();
        foreach (GearInfo info in _gear)
        {
            if (info.RequiresParent || info.Category != categoryChoice.Name)
                continue;
            choices.Add(new CatalogItem { Id = info.Id, Name = info.Name, Source = info.Source, Page = info.Page });
        }
        choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
        CatalogItem chosen = await AskCatalog("Gear", choices);
        if (chosen == null)
            return null;
        GearInfo selected = null;
        foreach (GearInfo info in _gear)
        {
            if (info.Id == chosen.Id)
            {
                selected = info;
                break;
            }
        }
        if (selected == null)
            return null;
        return await FinishGearChoice(selected, _ => 10000);
    }

    private async Task<GearChoice> FinishGearChoice(GearInfo selected, Func<int, decimal> maxForRating)
    {
        int rating = 0;
        int maxRating = Count(selected.MaxRating);
        if (maxRating > 0)
        {
            int minRating = Count(selected.MinRating);
            if (minRating <= 0)
                minRating = 1;
            decimal? picked = await AskNumber("Rating", selected.Name, minRating, maxRating, minRating, true);
            if (!picked.HasValue)
                return null;
            rating = (int)picked.Value;
        }
        string extra = string.Empty;
        if (selected.NeedsExtra)
        {
            extra = await AskText("Gear", selected.Name);
            if (extra == null)
                return null;
        }
        string cost = selected.Cost;
        if (cost.StartsWith("Variable(", StringComparison.Ordinal) && cost.EndsWith(")"))
        {
            string span = cost.Substring("Variable(".Length, cost.Length - "Variable(".Length - 1);
            int hyphen = span.IndexOf('-');
            decimal minimum = 0;
            decimal maximum = 1000000;
            if (hyphen >= 0)
            {
                minimum = DecimalOf(span.Substring(0, hyphen));
                maximum = DecimalOf(span.Substring(hyphen + 1));
            }
            else
                minimum = DecimalOf(span);
            if (maximum > 1000000)
                maximum = 1000000;
            decimal? picked = await AskNumber("Cost", selected.Name, minimum, maximum, minimum, false);
            if (!picked.HasValue)
                return null;
            cost = PointText(picked.Value);
        }
        decimal costFor = selected.CostFor <= 0 ? 1 : selected.CostFor;
        decimal maxQuantity = maxForRating(rating);
        if (maxQuantity < 1)
            return null;
        decimal? quantity = await AskNumber("Quantity", selected.Name, 1, maxQuantity, costFor > maxQuantity ? maxQuantity : costFor, false);
        if (!quantity.HasValue)
            return null;
        return new GearChoice { Item = selected, Rating = rating, Extra = extra, Cost = cost, Quantity = quantity.Value };
    }

    private static void BindGears(ListBox list, CharacterFile character)
    {
        AvaloniaList<GearRow> items = new AvaloniaList<GearRow>();
        List<CharacterNode> remaining = new List<CharacterNode>(character.Gears);
        AddGearGroup(items, remaining, string.Empty, string.Empty);
        List<CharacterNode> locations = new List<CharacterNode>(character.GearLocations);
        locations.Sort((left, right) => Count(left.Field("sortorder")).CompareTo(Count(right.Field("sortorder"))));
        foreach (CharacterNode location in locations)
            AddGearGroup(items, remaining, location.Field("guid"), location.Field("name"));
        while (remaining.Count > 0)
            AddGearGroup(items, remaining, remaining[0].Field("location"), "Other");
        list.ItemsSource = items;
    }

    private static void AddGearGroup(AvaloniaList<GearRow> items, List<CharacterNode> remaining, string location, string header)
    {
        List<CharacterNode> matched = new List<CharacterNode>();
        for (int i = remaining.Count - 1; i >= 0; i--)
        {
            if (remaining[i].Field("location") != location)
                continue;
            matched.Add(remaining[i]);
            remaining.RemoveAt(i);
        }
        if (matched.Count == 0)
            return;
        matched.Sort((left, right) => string.Compare(GearText(left), GearText(right), StringComparison.CurrentCultureIgnoreCase));
        if (header.Length > 0)
            items.Add(new GearRow { Header = true, Text = header });
        foreach (CharacterNode gear in matched)
            items.Add(new GearRow { Gear = gear });
    }

    private static string GearText(CharacterNode gear)
    {
        StringBuilder line = new StringBuilder(gear.Field("name"));
        string extra = gear.Field("extra");
        if (extra.Length > 0)
        {
            line.Append(" (");
            line.Append(extra);
            line.Append(')');
        }
        string qty = gear.Field("qty");
        if (qty.Length > 0 && qty != "1")
        {
            line.Append("  x");
            line.Append(qty);
        }
        if (Count(gear.Field("rating")) > 0)
        {
            line.Append("  ");
            line.Append(gear.Field("rating"));
        }
        return line.ToString();
    }

    private static string GearChildren(CharacterNode gear, string indent)
    {
        StringBuilder text = new StringBuilder();
        foreach (CharacterNode child in gear.Children("children", "gear"))
        {
            if (text.Length > 0)
                text.Append('\n');
            text.Append(indent);
            text.Append(GearText(child));
            string nested = GearChildren(child, indent + "    ");
            if (nested.Length > 0)
            {
                text.Append('\n');
                text.Append(nested);
            }
        }
        return text.ToString();
    }

    private static decimal GearNuyen(CharacterNode gear)
    {
        decimal cost = CyberwareFormula(gear.Field("cost"), Count(gear.Field("rating")));
        decimal qty = DecimalOf(gear.Field("qty"));
        if (qty == 0)
            qty = 1;
        decimal costFor = DecimalOf(gear.Field("costfor"));
        if (costFor <= 0)
            costFor = 1;
        decimal total = cost * qty / costFor;
        foreach (CharacterNode child in gear.Children("children", "gear"))
            total += GearNuyen(child) * qty;
        return total;
    }

    private static void LoadGear()
    {
        if (_gear != null)
            return;
        _gear = new List<GearInfo>();
        _gearCategories = new List<string>();
        string path = DataFilePath("gear.xml");
        if (path.Length == 0)
            return;
        XElement root = XDocument.Load(path).Root;
        if (root == null)
            return;
        XElement categories = root.Element("categories");
        if (categories != null)
        {
            foreach (XElement category in categories.Elements("category"))
            {
                if (category.Value.Length > 0)
                    _gearCategories.Add(category.Value);
            }
        }
        XElement gears = root.Element("gears");
        if (gears == null)
            return;
        foreach (XElement gear in gears.Elements("gear"))
        {
            string name = gear.Element("name")?.Value ?? string.Empty;
            string category = gear.Element("category")?.Value ?? string.Empty;
            if (name.Length == 0 || category.Length == 0)
                continue;
            GearInfo info = new GearInfo
            {
                Id = gear.Element("id")?.Value ?? string.Empty,
                Name = name,
                Category = category,
                Cost = gear.Element("cost")?.Value ?? "0",
                CostFor = DecimalOf(gear.Element("costfor")?.Value),
                Capacity = gear.Element("capacity")?.Value ?? string.Empty,
                ArmorCapacity = gear.Element("armorcapacity")?.Value ?? string.Empty,
                Avail = gear.Element("avail")?.Value ?? string.Empty,
                Weight = gear.Element("weight")?.Value ?? string.Empty,
                MinRating = gear.Element("minrating")?.Value ?? string.Empty,
                MaxRating = gear.Element("rating")?.Value ?? string.Empty,
                Source = gear.Element("source")?.Value ?? string.Empty,
                Page = gear.Element("page")?.Value ?? string.Empty,
                AmmoFor = gear.Element("ammoforweapontype")?.Value ?? string.Empty,
                Addons = JoinElements(gear, "addoncategory"),
                RequiresParent = gear.Element("requireparent") != null
            };
            foreach (XElement add in gear.Elements("addweapon"))
            {
                string weaponName = add.Value.Trim();
                if (weaponName.Length == 0)
                    continue;
                info.Weapons.Add(new GearWeaponGrant { Name = weaponName, Rating = add.Attribute("rating")?.Value ?? string.Empty });
            }
            if (info.CostFor <= 0)
                info.CostFor = 1;
            XElement bonus = gear.Element("bonus");
            if (bonus != null)
            {
                foreach (XElement node in bonus.Descendants())
                {
                    if (node.Name.LocalName == "selecttext" || node.Name.LocalName == "selectattribute" || node.Name.LocalName == "selectskill")
                        info.NeedsExtra = true;
                }
            }
            if (!_gearCategories.Contains(category))
                _gearCategories.Add(category);
            _gear.Add(info);
        }
    }

    private enum PurchaseKind { Armor, Weapon, Drug, Lifestyle, Vehicle }

    private sealed class PurchaseItem
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Category = string.Empty;
        public string Cost = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public string Avail = string.Empty;
        public string MinRating = string.Empty;
        public string MaxRating = string.Empty;
        public bool NeedsExtra;
        public string Armor = string.Empty;
        public string ArmorCapacity = string.Empty;
        public string Type = string.Empty;
        public string Damage = string.Empty;
        public string Ap = string.Empty;
        public string Mode = string.Empty;
        public string Ammo = string.Empty;
        public string Accuracy = string.Empty;
        public string Reach = string.Empty;
        public string Threshold = string.Empty;
        public string Addiction = string.Empty;
        public string Vectors = string.Empty;
        public string Dice = string.Empty;
        public string Lp = string.Empty;
        public string Multiplier = string.Empty;
        public string Handling = string.Empty;
        public string Accel = string.Empty;
        public string Speed = string.Empty;
        public string Pilot = string.Empty;
        public string Body = string.Empty;
        public string Seats = string.Empty;
        public string Sensor = string.Empty;
        public string Slots = string.Empty;
        public string DoubleSlots = string.Empty;
        public bool AllowAccessory = true;
        public string Spec = string.Empty;
        public string Spec2 = string.Empty;
        public string AmmoCategory = string.Empty;
        public string Conceal = string.Empty;
        public string UseSkill = string.Empty;
        public string ForceModCategory = string.Empty;
        public string AddModCategory = string.Empty;
        public string ModSlots = string.Empty;
        public string PowertrainModSlots = string.Empty;
        public string ProtectionModSlots = string.Empty;
        public string WeaponModSlots = string.Empty;
        public string BodyModSlots = string.Empty;
        public string ElectromagneticModSlots = string.Empty;
        public string CosmeticModSlots = string.Empty;
    }

    private sealed class VehicleModInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Category = string.Empty;
        public string Slots = string.Empty;
        public string Capacity = string.Empty;
        public string Cost = string.Empty;
        public string Avail = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public string RatingText = string.Empty;
        public string MinRating = string.Empty;
        public string Limit = string.Empty;
        public string ConditionMonitor = string.Empty;
        public string Subsystems = string.Empty;
        public string WeaponMountCategories = string.Empty;
        public string AmmoBonus = string.Empty;
        public string AmmoReplace = string.Empty;
        public bool Downgrade;
        public XElement Required;
        public XElement Forbidden;
    }

    private sealed class WeaponMountPart
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Category = string.Empty;
        public string Slots = "0";
        public string Cost = "0";
        public string Avail = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public string WeaponCategories = string.Empty;
        public string WeaponFilter = string.Empty;
        public bool OptionalDrone;
        public XElement RequiredVehicle;
        public XElement ForbiddenVehicle;
        public XElement RequiredDetails;
        public XElement ForbiddenDetails;
    }

    private sealed class ArmorModInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Category = string.Empty;
        public string Armor = string.Empty;
        public string Capacity = string.Empty;
        public string Cost = string.Empty;
        public string Avail = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public int MaxRating;
        public XElement Required;
    }

    private sealed class WeaponAccessoryInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Mount = string.Empty;
        public string ExtraMount = string.Empty;
        public string AddMount = string.Empty;
        public string Cost = string.Empty;
        public string Avail = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public string Rc = string.Empty;
        public string Conceal = string.Empty;
        public string Accuracy = string.Empty;
        public string AmmoBonus = string.Empty;
        public string AmmoReplace = string.Empty;
        public string ModifyAmmo = string.Empty;
        public int MaxRating;
        public XElement Required;
        public XElement Forbidden;
    }

    private sealed class WeaponMountModInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Category = string.Empty;
        public string Cost = string.Empty;
        public string Slots = string.Empty;
        public string Avail = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public string RatingText = string.Empty;
        public string AmmoBonus = string.Empty;
        public string AmmoReplace = string.Empty;
        public string AmmoBonusPercent = string.Empty;
        public bool OptionalDrone;
        public XElement Required;
        public XElement Forbidden;
    }

    private sealed class PurchaseChoice
    {
        public PurchaseItem Item;
        public int Rating;
        public string Extra = string.Empty;
        public string Cost = string.Empty;
        public decimal Quantity = 1;
        public string Grade = string.Empty;
        public decimal GradeThreshold;
    }

    private sealed class DrugGradeInfo
    {
        public string Name = string.Empty;
        public decimal Cost = 1;
        public decimal Threshold;
    }

    private sealed class PurchaseRow
    {
        public bool Header;
        public string Text = string.Empty;
        public CharacterNode Item;
    }

    private int _contactKarma = int.MinValue;

    private sealed class ContactDraft
    {
        public string Name = string.Empty;
        public string Role = string.Empty;
        public string Metatype = string.Empty;
        public string Location = string.Empty;
        public int Connection = 1;
        public int Loyalty = 1;
        public bool Group;
    }

    private void ShowContacts(CharacterFile character, Action<int> spendKarma)
    {
        Button add = this.FindControl<Button>("AddContact");
        ListBox list = this.FindControl<ListBox>("ContactList");
        add.Click += async (_, __) =>
        {
            ContactDraft draft = await AskContact(character.Created ? 12 : 6);
            if (draft == null)
                return;
            character.AddContact(draft.Name, draft.Role, draft.Location, draft.Metatype, draft.Connection, draft.Loyalty, draft.Group);
            BindContacts(list, character);
            AdjustContactKarma(character, spendKarma);
        };
        list.ItemTemplate = new FuncDataTemplate<CharacterNode>((item, _) =>
        {
            if (item == null)
                return new Panel();
            CharacterNode contact = item;
            bool locked = contact.Element != null && contact.Element.Element("readonly") != null;
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,Auto,Auto,Auto,72") };
            AddCell(grid, new TextBlock { Text = ContactText(contact), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 0);
            if (locked)
            {
                AddCell(grid, new TextBlock { Text = "Connection " + Count(contact.Field("connection")), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) }, 1);
                AddCell(grid, new TextBlock { Text = "Loyalty " + Count(contact.Field("loyalty")), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) }, 2);
                return grid;
            }
            int connectionCap = character.Created ? 12 : 6;
            AddCell(grid, ContactRating(contact, "connection", "Connection", connectionCap, character, spendKarma), 1);
            AddCell(grid, ContactRating(contact, "loyalty", "Loyalty", 6, character, spendKarma), 2);
            StackPanel flags = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(12, 0, 0, 0) };
            flags.Children.Add(ContactFlag(contact, "group", "Group", character, spendKarma, list));
            flags.Children.Add(ContactFlag(contact, "family", "Family", character, spendKarma, null));
            flags.Children.Add(ContactFlag(contact, "blackmail", "Blackmail", character, spendKarma, null));
            AddCell(grid, flags, 3);
            Button remove = new Button { Content = "Remove", HorizontalAlignment = HorizontalAlignment.Right };
            remove.Click += (_, __) =>
            {
                contact.Element?.Remove();
                BindContacts(list, character);
                AdjustContactKarma(character, spendKarma);
            };
            AddCell(grid, remove, 4);
            return grid;
        });
        BindContacts(list, character);
        AdjustContactKarma(character, spendKarma);
    }

    private static void BindContacts(ListBox list, CharacterFile character)
    {
        AvaloniaList<CharacterNode> items = new AvaloniaList<CharacterNode>();
        foreach (CharacterNode contact in character.Contacts)
            items.Add(contact);
        list.ItemsSource = items;
    }

    private static string ContactText(CharacterNode contact)
    {
        StringBuilder line = new StringBuilder(contact.Field("name"));
        AppendContact(line, contact, "role");
        AppendContact(line, contact, "metatype");
        AppendContact(line, contact, "location");
        string type = contact.Field("type");
        if (type.Length > 0 && type != "Contact")
        {
            line.Append("  ");
            line.Append(type);
        }
        return line.ToString();
    }

    private static void AppendContact(StringBuilder line, CharacterNode contact, string field)
    {
        string value = contact.Field(field);
        if (value.Length == 0)
            return;
        line.Append("  ");
        line.Append(value);
    }

    private Control ContactRating(CharacterNode contact, string field, string label, int cap, CharacterFile character, Action<int> spendKarma)
    {
        int stored = Count(contact.Field(field));
        bool groupedLoyalty = field == "loyalty" && contact.Field("group") == "True";
        int shown = groupedLoyalty ? 1 : stored;
        TextBlock count = new TextBlock { Text = shown.ToString(), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
        NumericUpDown spinner = new NumericUpDown
        {
            Minimum = shown > 0 ? 1 : 0,
            Maximum = Math.Max(cap, shown),
            Value = shown,
            Increment = 1,
            FormatString = "0",
            MinWidth = 88,
            IsEnabled = !groupedLoyalty,
            VerticalAlignment = VerticalAlignment.Center
        };
        spinner.ValueChanged += (_, __) =>
        {
            if (!spinner.Value.HasValue || (field == "loyalty" && contact.Field("group") == "True"))
                return;
            int next = (int)spinner.Value.Value;
            count.Text = next.ToString();
            if (next == Count(contact.Field(field)))
                return;
            contact.SetField(field, next.ToString());
            AdjustContactKarma(character, spendKarma);
        };
        return SpiritRating(label, count, spinner);
    }

    private CheckBox ContactFlag(CharacterNode contact, string field, string label, CharacterFile character, Action<int> spendKarma, ListBox list)
    {
        CheckBox box = new CheckBox
        {
            Content = label,
            IsChecked = contact.Field(field) == "True",
            VerticalAlignment = VerticalAlignment.Center
        };
        box.IsCheckedChanged += (_, __) =>
        {
            bool on = box.IsChecked == true;
            if (on == (contact.Field(field) == "True"))
                return;
            contact.SetField(field, on ? "True" : "False");
            if (list != null)
                BindContacts(list, character);
            AdjustContactKarma(character, spendKarma);
        };
        return box;
    }

    private void AdjustContactKarma(CharacterFile character, Action<int> spendKarma)
    {
        int next = ContactKarmaCost(character);
        if (_contactKarma != int.MinValue && next != _contactKarma)
            spendKarma(next - _contactKarma);
        _contactKarma = next;
        TextBlock label = this.FindControl<TextBlock>("ContactPoints");
        if (label == null)
            return;
        if (character.Created)
        {
            label.Text = string.Empty;
            label.IsVisible = false;
            return;
        }
        label.IsVisible = true;
        label.Text = ContactPointsUsed(character) + " of " + ContactPointPool(character);
    }

    private static int ContactKarmaCost(CharacterFile character)
    {
        int personal = 0;
        int group = 0;
        foreach (CharacterNode contact in character.Contacts)
        {
            int points = ContactPointCost(contact);
            if (string.Equals(contact.Field("group"), "True", StringComparison.Ordinal))
                group += points;
            else
                personal += points;
        }
        if (character.Created)
            return group;
        int over = personal - ContactPointPool(character);
        if (over < 0)
            over = 0;
        return over + group;
    }

    private static int ContactPointsUsed(CharacterFile character)
    {
        int used = 0;
        foreach (CharacterNode contact in character.Contacts)
        {
            if (string.Equals(contact.Field("group"), "True", StringComparison.Ordinal))
                continue;
            used += ContactPointCost(contact);
        }
        return used;
    }

    private static int ContactPointPool(CharacterFile character)
    {
        int cha = 0;
        foreach (CharacterNode attribute in character.Attributes)
        {
            if (attribute.Field("name") != "CHA")
                continue;
            cha = Count(attribute.Field("metatypemin")) + Count(attribute.Field("base")) + Count(attribute.Field("karma")) + Count(attribute.Field("freebase"));
            if (cha <= 0)
                cha = Count(attribute.Field("totalvalue"));
            break;
        }
        if (cha < 0)
            cha = 0;
        return cha * 3;
    }

    private static int ContactPointCost(CharacterNode contact)
    {
        if (string.Equals(contact.Field("free"), "True", StringComparison.Ordinal))
            return 0;
        string type = contact.Field("type");
        if (type.Length > 0 && !string.Equals(type, "Contact", StringComparison.Ordinal))
            return 0;
        int loyalty = string.Equals(contact.Field("group"), "True", StringComparison.Ordinal) ? 1 : Count(contact.Field("loyalty"));
        int points = Count(contact.Field("connection")) + loyalty;
        if (string.Equals(contact.Field("family"), "True", StringComparison.Ordinal))
            points++;
        if (string.Equals(contact.Field("blackmail"), "True", StringComparison.Ordinal))
            points += 2;
        if (points < 2)
            points = 2;
        return points;
    }

    private async Task<ContactDraft> AskContact(int connectionMax)
    {
        Window dialog = new Window
        {
            Title = "Contact",
            Width = 440,
            Height = 520,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        TextBox name = new TextBox { Watermark = "Name" };
        ComboBox archetype = new ComboBox { ItemsSource = ContactArchetypes(), IsEditable = true, HorizontalAlignment = HorizontalAlignment.Stretch };
        TextBox metatype = new TextBox { Watermark = "Metatype" };
        TextBox location = new TextBox { Watermark = "Location" };
        TextBlock nameMissing = new TextBlock { Text = "Enter a name.", IsVisible = false };
        CheckBox group = new CheckBox { Content = "Group" };
        TextBlock connectionText = new TextBlock { Text = "1", FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
        NumericUpDown connection = new NumericUpDown { Minimum = 1, Maximum = connectionMax, Value = 1, Increment = 1, FormatString = "0", MinWidth = 88 };
        connection.ValueChanged += (_, __) =>
        {
            if (connection.Value.HasValue)
                connectionText.Text = ((int)connection.Value.Value).ToString();
        };
        TextBlock loyaltyText = new TextBlock { Text = "1", FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
        NumericUpDown loyalty = new NumericUpDown { Minimum = 1, Maximum = 6, Value = 1, Increment = 1, FormatString = "0", MinWidth = 88 };
        loyalty.ValueChanged += (_, __) =>
        {
            if (group.IsChecked == true)
            {
                loyaltyText.Text = "1";
                return;
            }
            if (loyalty.Value.HasValue)
                loyaltyText.Text = ((int)loyalty.Value.Value).ToString();
        };
        group.IsCheckedChanged += (_, __) =>
        {
            bool on = group.IsChecked == true;
            loyalty.IsEnabled = !on;
            loyaltyText.Text = on || !loyalty.Value.HasValue ? "1" : ((int)loyalty.Value.Value).ToString();
        };
        Button add = new Button { Content = "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) =>
        {
            if (string.IsNullOrWhiteSpace(name.Text))
            {
                nameMissing.IsVisible = true;
                return;
            }
            dialog.Close(true);
        };
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        StackPanel panel = new StackPanel { Margin = new Thickness(12), Spacing = 8 };
        panel.Children.Add(new TextBlock { Text = "Name" });
        panel.Children.Add(name);
        panel.Children.Add(nameMissing);
        panel.Children.Add(new TextBlock { Text = "Archetype" });
        panel.Children.Add(archetype);
        panel.Children.Add(new TextBlock { Text = "Metatype" });
        panel.Children.Add(metatype);
        panel.Children.Add(new TextBlock { Text = "Location" });
        panel.Children.Add(location);
        panel.Children.Add(ContactPrompt("Connection", connectionText, connection));
        panel.Children.Add(ContactPrompt("Loyalty", loyaltyText, loyalty));
        panel.Children.Add(group);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted)
            return null;
        return new ContactDraft
        {
            Name = name.Text.Trim(),
            Role = ChosenArchetype(archetype),
            Metatype = metatype.Text == null ? string.Empty : metatype.Text.Trim(),
            Location = location.Text == null ? string.Empty : location.Text.Trim(),
            Connection = connection.Value.HasValue ? (int)connection.Value.Value : 1,
            Loyalty = loyalty.Value.HasValue ? (int)loyalty.Value.Value : 1,
            Group = group.IsChecked == true
        };
    }

    private static List<string> _contactArchetypes;

    private static List<string> ContactArchetypes()
    {
        if (_contactArchetypes != null)
            return _contactArchetypes;
        List<string> names = new List<string>();
        string path = DataFilePath("contacts.xml");
        if (path.Length > 0)
        {
            XElement contacts = XDocument.Load(path).Root?.Element("contacts");
            if (contacts != null)
            {
                foreach (XElement contact in contacts.Elements("contact"))
                {
                    string name = contact.Value.Trim();
                    if (name.Length > 0)
                        names.Add(name);
                }
            }
        }
        names.Sort(StringComparer.OrdinalIgnoreCase);
        names.Insert(0, string.Empty);
        _contactArchetypes = names;
        return _contactArchetypes;
    }

    private static string ChosenArchetype(ComboBox archetype)
    {
        if (archetype.SelectedItem is string selected)
            return selected.Trim();
        return archetype.Text == null ? string.Empty : archetype.Text.Trim();
    }

    private static StackPanel ContactPrompt(string label, TextBlock shown, NumericUpDown spinner)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        line.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, MinWidth = 88 });
        line.Children.Add(shown);
        line.Children.Add(spinner);
        return line;
    }

    private static List<PurchaseItem> _armor;
    private static List<PurchaseItem> _weapons;
    private static List<PurchaseItem> _drugs;
    private static List<PurchaseItem> _lifestyles;
    private static List<PurchaseItem> _vehicles;
    private static List<string> _armorCategories;
    private static List<string> _vehicleCategories;
    private static List<string> _weaponCategories;
    private static List<string> _drugCategories;
    private static List<DrugGradeInfo> _drugGrades;
    private static List<WeaponAccessoryInfo> _accessories;
    private static List<ArmorModInfo> _armorMods;
    private static List<VehicleModInfo> _vehicleMods;
    private static List<WeaponMountPart> _weaponMounts;
    private static List<WeaponMountModInfo> _weaponMountMods;
    private static List<LifestyleQualityInfo> _lifestyleQualities;
    private static Dictionary<string, List<LifestyleFreeGrid>> _lifestyleFreeGrids;
    private static Dictionary<string, LifestyleBand> _lifestyleBands;

    private sealed class LifestyleQualityInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Category = string.Empty;
        public string Cost = string.Empty;
        public string Multiplier = string.Empty;
        public string BaseMultiplier = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public string Allowed = string.Empty;
        public int Lp;
        public bool Free;
        public bool AllowMultiple;
        public bool NeedsExtra;
        public readonly List<LifestyleQualityRule> Required = new List<LifestyleQualityRule>();
        public readonly List<string> ForbiddenLifestyle = new List<string>();
        public readonly List<string> ForbiddenCharacter = new List<string>();
    }

    private sealed class LifestyleQualityRule
    {
        public bool All;
        public readonly List<string> CharacterNames = new List<string>();
        public readonly List<string> LifestyleNames = new List<string>();
    }

    private static void LoadLifestyleQualities(XElement root)
    {
        if (_lifestyleQualities == null)
            _lifestyleQualities = new List<LifestyleQualityInfo>();
        XElement qualities = root.Element("qualities");
        if (qualities == null)
            return;
        foreach (XElement node in qualities.Elements("quality"))
        {
            string name = node.Element("name")?.Value ?? string.Empty;
            string category = node.Element("category")?.Value ?? string.Empty;
            if (name.Length == 0 || (category != "Positive" && category != "Negative" && category != "Contracts" && !category.StartsWith("Entertainment", StringComparison.Ordinal)))
                continue;
            LifestyleQualityInfo info = new LifestyleQualityInfo
            {
                Id = node.Element("id")?.Value ?? string.Empty,
                Name = name,
                Category = category,
                Cost = node.Element("cost")?.Value ?? string.Empty,
                Multiplier = node.Element("multiplier")?.Value ?? string.Empty,
                BaseMultiplier = node.Element("multiplierbaseonly")?.Value ?? string.Empty,
                Source = node.Element("source")?.Value ?? string.Empty,
                Page = node.Element("page")?.Value ?? string.Empty,
                Allowed = node.Element("allowed")?.Value ?? string.Empty,
                Lp = Count(node.Element("lp")?.Value),
                Free = node.Element("free") != null && node.Element("free").Value != "False",
                AllowMultiple = node.Element("allowmultiple") != null,
                NeedsExtra = node.Element("bonus")?.Element("selecttext") != null
            };
            XElement required = node.Element("required");
            if (required != null)
            {
                foreach (XElement group in required.Elements())
                {
                    LifestyleQualityRule rule = new LifestyleQualityRule { All = group.Name.LocalName == "allof" };
                    foreach (XElement child in group.Elements())
                    {
                        string value = child.Value == null ? string.Empty : child.Value.Trim();
                        if (value.Length == 0)
                            continue;
                        if (child.Name.LocalName == "characterquality")
                            rule.CharacterNames.Add(value);
                        else if (child.Name.LocalName == "lifestylequality")
                            rule.LifestyleNames.Add(value);
                    }
                    if (rule.CharacterNames.Count > 0 || rule.LifestyleNames.Count > 0)
                        info.Required.Add(rule);
                }
            }
            XElement forbidden = node.Element("forbidden");
            if (forbidden != null)
            {
                foreach (XElement child in forbidden.Descendants())
                {
                    string value = child.Value == null ? string.Empty : child.Value.Trim();
                    if (value.Length == 0 || child.HasElements)
                        continue;
                    if (child.Name.LocalName == "characterquality")
                        info.ForbiddenCharacter.Add(value);
                    else if (child.Name.LocalName == "lifestylequality")
                        info.ForbiddenLifestyle.Add(value);
                }
            }
            _lifestyleQualities.Add(info);
        }
        if (_lifestyleFreeGrids == null)
            _lifestyleFreeGrids = new Dictionary<string, List<LifestyleFreeGrid>>();
        XElement lifestyles = root.Element("lifestyles");
        if (lifestyles == null)
            return;
        foreach (XElement lifestyle in lifestyles.Elements("lifestyle"))
        {
            string id = lifestyle.Element("id")?.Value ?? string.Empty;
            XElement grids = lifestyle.Element("freegrids");
            if (id.Length == 0 || grids == null)
                continue;
            List<LifestyleFreeGrid> list = new List<LifestyleFreeGrid>();
            foreach (XElement grid in grids.Elements("freegrid"))
            {
                string gridName = grid.Value == null ? string.Empty : grid.Value.Trim();
                if (gridName.Length == 0)
                    continue;
                string extra = grid.Attribute("select") == null ? string.Empty : grid.Attribute("select").Value;
                list.Add(new LifestyleFreeGrid { Name = gridName, Extra = extra ?? string.Empty });
            }
            if (list.Count > 0)
                _lifestyleFreeGrids[id] = list;
        }
    }

    private sealed class LifestyleFreeGrid
    {
        public string Name = string.Empty;
        public string Extra = string.Empty;
    }

    private static void AddLifestyleFreeGrids(CharacterFile character, CharacterNode lifestyle, string lifestyleId)
    {
        if (_lifestyleFreeGrids == null || lifestyleId.Length == 0 || !_lifestyleFreeGrids.TryGetValue(lifestyleId, out List<LifestyleFreeGrid> grids))
            return;
        foreach (LifestyleFreeGrid grid in grids)
        {
            LifestyleQualityInfo info = null;
            foreach (LifestyleQualityInfo candidate in _lifestyleQualities)
            {
                if (candidate.Name == grid.Name)
                {
                    info = candidate;
                    break;
                }
            }
            if (info == null)
                character.AddLifestyleQuality(lifestyle, string.Empty, grid.Name, "Entertainment - Asset", grid.Extra, "0", string.Empty, string.Empty, 0, true, string.Empty, string.Empty);
            else
                character.AddLifestyleQuality(lifestyle, info.Id, info.Name, info.Category, grid.Extra, info.Cost, info.Multiplier, info.BaseMultiplier, info.Lp, true, info.Source, info.Page);
        }
    }

    private static bool LifestyleQualityAllowed(CharacterFile character, CharacterNode lifestyle, LifestyleQualityInfo info)
    {
        if (!LifestyleFits(lifestyle, info.Allowed))
            return false;
        if (!info.AllowMultiple && LifestyleHasQuality(lifestyle, info.Name, info.Id))
            return false;
        int now = LifestylePointsRemaining(lifestyle, 0);
        int next = LifestylePointsRemaining(lifestyle, info.Free ? 0 : info.Lp);
        if (next < 0 && next < now)
            return false;
        foreach (string name in info.ForbiddenLifestyle)
        {
            if (LifestyleHasQuality(lifestyle, name, string.Empty))
                return false;
        }
        foreach (string name in info.ForbiddenCharacter)
        {
            if (CharacterHasQuality(character, name))
                return false;
        }
        foreach (LifestyleQualityRule rule in info.Required)
        {
            if (!LifestyleRuleMet(character, lifestyle, rule))
                return false;
        }
        return true;
    }

    private static bool LifestyleFits(CharacterNode lifestyle, string allowed)
    {
        if (allowed.Length == 0)
            return true;
        string name = lifestyle.Field("baselifestyle");
        if (name.Length == 0)
            name = lifestyle.Field("name");
        foreach (string part in allowed.Split(','))
        {
            if (part.Trim() == name)
                return true;
        }
        return false;
    }

    private static bool LifestyleHasQuality(CharacterNode lifestyle, string name, string id)
    {
        foreach (CharacterNode quality in lifestyle.Children("lifestylequalities", "lifestylequality"))
        {
            if (id.Length > 0 && quality.Field("sourceid") == id)
                return true;
            if (quality.Field("name") == name)
                return true;
        }
        return false;
    }

    private static bool CharacterHasQuality(CharacterFile character, string name)
    {
        foreach (CharacterNode quality in character.Qualities)
        {
            if (quality.Field("name") == name)
                return true;
        }
        return false;
    }

    private static bool LifestyleRuleMet(CharacterFile character, CharacterNode lifestyle, LifestyleQualityRule rule)
    {
        bool characterMatch = rule.CharacterNames.Count == 0;
        bool lifestyleMatch = rule.LifestyleNames.Count == 0;
        if (rule.All)
        {
            foreach (string name in rule.CharacterNames)
            {
                if (!CharacterHasQuality(character, name))
                    return false;
            }
            foreach (string name in rule.LifestyleNames)
            {
                if (!LifestyleHasQuality(lifestyle, name, string.Empty))
                    return false;
            }
            return true;
        }
        if (rule.CharacterNames.Count > 0)
        {
            characterMatch = false;
            foreach (string name in rule.CharacterNames)
            {
                if (CharacterHasQuality(character, name))
                {
                    characterMatch = true;
                    break;
                }
            }
        }
        if (rule.LifestyleNames.Count > 0)
        {
            lifestyleMatch = false;
            foreach (string name in rule.LifestyleNames)
            {
                if (LifestyleHasQuality(lifestyle, name, string.Empty))
                {
                    lifestyleMatch = true;
                    break;
                }
            }
        }
        if (rule.CharacterNames.Count > 0 && rule.LifestyleNames.Count > 0)
            return characterMatch || lifestyleMatch;
        return characterMatch && lifestyleMatch;
    }

    private static string LifestyleQualityLabel(CharacterNode quality)
    {
        string extra = quality.Field("extra");
        string name = quality.Field("name");
        return extra.Length == 0 ? name : name + " (" + extra + ")";
    }

    private Control LifestyleQualityLine(CharacterFile character, CharacterNode lifestyle, CharacterNode quality, ListBox list, Action refresh)
    {
        string label = LifestyleQualityLabel(quality);
        if (LifestyleQualityFree(quality) || !LifestyleQualityManaged(quality))
            return new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(16, 2, 0, 0) };
        Grid row = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,72"), Margin = new Thickness(16, 2, 0, 0) };
        AddCell(row, new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 0);
        Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
        CharacterNode capturedLifestyle = lifestyle;
        CharacterNode captured = quality;
        remove.Click += (_, __) =>
        {
            decimal before = LifestylePricedMonthly(character, capturedLifestyle);
            if (captured.Element.Parent != null)
                captured.Element.Remove();
            decimal after = LifestylePricedMonthly(character, capturedLifestyle);
            SpendNuyen(character, (before - after) * LifestyleMonths(capturedLifestyle), refresh);
            BindPurchases(list, character, PurchaseKind.Lifestyle);
        };
        AddCell(row, remove, 1);
        return row;
    }

    private async System.Threading.Tasks.Task PickLifestyleQuality(CharacterFile character, CharacterNode lifestyle, ListBox list, Action refresh)
    {
        LoadPurchases();
        List<LifestyleQualityInfo> matches = new List<LifestyleQualityInfo>();
        foreach (LifestyleQualityInfo info in _lifestyleQualities)
        {
            if (LifestyleQualityAllowed(character, lifestyle, info))
                matches.Add(info);
        }
        matches.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
        List<CatalogItem> choices = new List<CatalogItem>();
        foreach (LifestyleQualityInfo info in matches)
            choices.Add(new CatalogItem { Id = info.Id, Name = info.Name });
        if (choices.Count == 0)
        {
            await VehicleNotice("No qualities fit this lifestyle.", "Lifestyle");
            return;
        }
        CatalogItem selected = await AskCatalog("Lifestyle Quality", choices);
        if (selected == null)
            return;
        LifestyleQualityInfo chosen = null;
        foreach (LifestyleQualityInfo info in matches)
        {
            if (info.Id == selected.Id && info.Name == selected.Name)
            {
                chosen = info;
                break;
            }
        }
        if (chosen == null)
            return;
        string extra = string.Empty;
        if (chosen.NeedsExtra)
        {
            extra = await AskText("Lifestyle Quality", chosen.Name);
            if (extra == null)
                return;
        }
        decimal before = LifestylePricedMonthly(character, lifestyle);
        CharacterNode added = character.AddLifestyleQuality(lifestyle, chosen.Id, chosen.Name, chosen.Category, extra, chosen.Cost, chosen.Multiplier, chosen.BaseMultiplier, chosen.Lp, chosen.Free, chosen.Source, chosen.Page);
        if (added == null)
            return;
        decimal after = LifestylePricedMonthly(character, lifestyle);
        SpendNuyen(character, (before - after) * LifestyleMonths(lifestyle), refresh);
        BindPurchases(list, character, PurchaseKind.Lifestyle);
    }

    private void ShowPurchases(CharacterFile character, Action refresh, PurchaseKind kind)
    {
        string listName = kind == PurchaseKind.Armor ? "ArmorList" : kind == PurchaseKind.Weapon ? "WeaponList" : kind == PurchaseKind.Drug ? "DrugList" : kind == PurchaseKind.Lifestyle ? "LifestyleList" : "VehicleList";
        string buttonName = kind == PurchaseKind.Armor ? "AddArmor" : kind == PurchaseKind.Weapon ? "AddWeapon" : kind == PurchaseKind.Drug ? "AddDrug" : kind == PurchaseKind.Lifestyle ? "AddLifestyle" : "AddVehicle";
        string title = kind == PurchaseKind.Armor ? "Armor" : kind == PurchaseKind.Weapon ? "Weapon" : kind == PurchaseKind.Drug ? "Drug" : kind == PurchaseKind.Lifestyle ? "Lifestyle" : "Vehicle";
        LoadPurchases();
        ListBox list = this.FindControl<ListBox>(listName);
        list.ItemTemplate = new FuncDataTemplate<PurchaseRow>((item, _) =>
        {
            if (item == null)
                return new Panel();
            if (item.Header)
                return new TextBlock { Text = item.Text, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 8, 0, 2) };
            bool drug = kind == PurchaseKind.Drug;
            bool weapon = kind == PurchaseKind.Weapon;
            bool armor = kind == PurchaseKind.Armor;
            bool vehicle = kind == PurchaseKind.Vehicle;
            bool lifestyle = kind == PurchaseKind.Lifestyle;
            CharacterNode captured = item.Item;
            bool accessoryButton = weapon && WeaponAllowsAccessories(captured);
            string columns = "*,72";
            if (drug)
                columns = "*,160,72";
            else if (lifestyle)
                columns = "*,Auto,Auto,72";
            else if (accessoryButton || armor || vehicle)
                columns = "*,Auto,72";
            Grid grid = new Grid { ColumnDefinitions = ColumnDefinitions.Parse(columns) };
            StackPanel text = new StackPanel();
            TextBlock title = new TextBlock { Text = PurchaseText(character, kind, item.Item), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(title);
            if (weapon)
            {
                foreach (CharacterNode accessory in captured.Children("accessories", "accessory"))
                    text.Children.Add(AccessoryLine(character, captured, accessory, list, refresh, PurchaseKind.Weapon));
                string underbarrel = UnderbarrelText(captured);
                if (underbarrel.Length > 0)
                    text.Children.Add(new TextBlock { Text = underbarrel, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            }
            else if (armor)
            {
                foreach (CharacterNode mod in captured.Children("armormods", "armormod"))
                    text.Children.Add(ArmorModLine(character, captured, mod, list, refresh));
                string gear = ArmorGearText(captured);
                if (gear.Length > 0)
                    text.Children.Add(new TextBlock { Text = gear, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            }
            else if (vehicle)
            {
                foreach (CharacterNode mod in captured.Children("mods", "mod"))
                    text.Children.Add(VehicleModLine(character, captured, mod, list, refresh));
                foreach (CharacterNode mount in captured.Children("weaponmounts", "weaponmount"))
                    text.Children.Add(WeaponMountLine(character, captured, mount, list, refresh));
                foreach (CharacterNode gear in captured.Children("gears", "gear"))
                    text.Children.Add(VehicleGearLine(character, gear, list, refresh));
                string extra = VehicleExtraText(captured);
                if (extra.Length > 0)
                    text.Children.Add(new TextBlock { Text = extra, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            }
            else if (lifestyle)
            {
                if (LifestyleIsAdvanced(captured))
                    text.Children.Add(LifestyleAspectControls(character, captured, title, refresh));
                foreach (CharacterNode quality in captured.Children("lifestylequalities", "lifestylequality"))
                    text.Children.Add(LifestyleQualityLine(character, captured, quality, list, refresh));
            }
            else
            {
                string children = PurchaseChildren(kind, item.Item);
                if (children.Length > 0)
                    text.Children.Add(new TextBlock { Text = children, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            }
            AddCell(grid, text, 0);
            int removeColumn = 1;
            if (drug)
            {
                int stored = (int)DecimalOf(captured.Field("quantity"));
                if (stored < 1)
                    stored = 1;
                TextBlock count = new TextBlock { Text = stored.ToString(), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
                NumericUpDown quantity = new NumericUpDown
                {
                    Minimum = 1,
                    Maximum = Math.Max(10000, stored),
                    Value = stored,
                    Increment = 1,
                    FormatString = "0",
                    MinWidth = 88,
                    VerticalAlignment = VerticalAlignment.Center
                };
                quantity.ValueChanged += (_, __) =>
                {
                    if (!quantity.Value.HasValue)
                        return;
                    int next = (int)quantity.Value.Value;
                    count.Text = next.ToString();
                    int current = (int)DecimalOf(captured.Field("quantity"));
                    if (current < 1)
                        current = 1;
                    if (next == current)
                        return;
                    decimal each = CyberwareFormula(captured.Field("cost"), 0) * DrugGradeCost(captured.Field("grade"));
                    captured.SetField("quantity", next.ToString());
                    SpendNuyen(character, each * (current - next), refresh);
                };
                AddCell(grid, RatingReadout(count, quantity), 1);
                removeColumn = 2;
            }
            else if (accessoryButton)
            {
                Button addAccessory = new Button { Content = "Accessory", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
                addAccessory.Click += async (_, __) => await PickWeaponAccessory(character, captured, list, refresh, PurchaseKind.Weapon);
                AddCell(grid, addAccessory, 1);
                removeColumn = 2;
            }
            else if (armor)
            {
                Button addMod = new Button { Content = "Mod", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
                addMod.Click += async (_, __) => await PickArmorMod(character, captured, list, refresh);
                AddCell(grid, addMod, 1);
                removeColumn = 2;
            }
            else if (vehicle)
            {
                Button addVehicleMod = new Button { Content = "Mod", VerticalAlignment = VerticalAlignment.Center };
                addVehicleMod.Click += async (_, __) => await PickVehicleMod(character, captured, list, refresh);
                Button addMount = new Button { Content = "Mount", VerticalAlignment = VerticalAlignment.Center };
                addMount.Click += async (_, __) => await PickWeaponMount(character, captured, list, refresh);
                Button addGear = new Button { Content = "Gear", VerticalAlignment = VerticalAlignment.Center };
                addGear.Click += async (_, __) => await PickVehicleGear(character, captured, list, refresh);
                StackPanel mountButtons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 8, 0) };
                mountButtons.Children.Add(addVehicleMod);
                mountButtons.Children.Add(addMount);
                mountButtons.Children.Add(addGear);
                AddCell(grid, mountButtons, 1);
                removeColumn = 2;
            }
            else if (lifestyle)
            {
                AddCell(grid, LifestyleRoommateControls(character, captured, title, refresh), 1);
                Button addQuality = new Button { Content = "Quality", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
                addQuality.Click += async (_, __) => await PickLifestyleQuality(character, captured, list, refresh);
                AddCell(grid, addQuality, 2);
                removeColumn = 3;
            }
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            remove.Click += (_, __) =>
            {
                decimal nuyen = kind == PurchaseKind.Lifestyle ? LifestylePricedMonthly(character, captured) * LifestyleMonths(captured) : PurchasePrice(kind, captured);
                if (kind == PurchaseKind.Weapon)
                    nuyen += WeaponAccessoryRefund(captured);
                if (kind == PurchaseKind.Armor)
                    nuyen += ArmorModRefund(captured);
                if (kind == PurchaseKind.Vehicle)
                {
                    nuyen += VehicleModRefund(captured);
                    nuyen += WeaponMountRefund(captured);
                    nuyen += VehicleGearRefund(captured);
                }
                if (captured.Element.Parent != null)
                    captured.Element.Remove();
                SpendNuyen(character, nuyen, refresh);
                BindPurchases(list, character, kind);
            };
            AddCell(grid, remove, removeColumn);
            return grid;
        });
        BindPurchases(list, character, kind);
        this.FindControl<Button>(buttonName).Click += async (_, __) =>
        {
            LoadPurchases();
            List<PurchaseItem> catalog = PurchaseCatalog(kind);
            List<string> categories = PurchaseCategories(kind);
            PurchaseChoice choice = await AskPurchase(title, catalog, categories, kind == PurchaseKind.Armor || kind == PurchaseKind.Weapon || kind == PurchaseKind.Vehicle, kind == PurchaseKind.Drug || kind == PurchaseKind.Lifestyle, kind == PurchaseKind.Lifestyle ? "Months" : "Quantity", kind == PurchaseKind.Drug);
            if (choice == null)
                return;
            PurchaseItem selected = choice.Item;
            CharacterNode added = null;
            if (kind == PurchaseKind.Armor)
            {
                added = character.AddArmor(selected.Id, selected.Name, selected.Category, selected.Armor, selected.ArmorCapacity, selected.Avail, choice.Cost, choice.Rating, selected.MaxRating, choice.Extra, selected.Source, selected.Page);
                if (added != null)
                {
                    if (selected.ForceModCategory.Length > 0)
                        added.SetField("forcemodcategory", selected.ForceModCategory);
                    if (selected.AddModCategory.Length > 0)
                        added.SetField("addmodcategory", selected.AddModCategory);
                }
            }
            else if (kind == PurchaseKind.Weapon)
            {
                added = character.AddWeapon(selected.Id, selected.Name, selected.Category, selected.Type, selected.Damage, selected.Ap, selected.Mode, selected.Ammo, selected.Accuracy, selected.Reach, selected.Avail, choice.Cost, choice.Rating, selected.MaxRating, choice.Extra, selected.Source, selected.Page);
                if (added != null)
                {
                    added.SetField("weaponslots", selected.Slots);
                    added.SetField("doubledcostweaponslots", selected.DoubleSlots);
                    added.SetField("allowaccessory", selected.AllowAccessory ? "True" : "False");
                }
            }
            else if (kind == PurchaseKind.Drug)
            {
                string threshold = selected.Threshold;
                if (choice.GradeThreshold != 0)
                    threshold = PointText(DecimalOf(selected.Threshold) + choice.GradeThreshold);
                added = character.AddDrug(selected.Id, selected.Name, selected.Category, choice.Quantity, choice.Cost, choice.Grade, selected.MaxRating, threshold, selected.Addiction, selected.Vectors, selected.Avail, selected.Source, selected.Page);
            }
            else if (kind == PurchaseKind.Lifestyle)
            {
                added = character.AddLifestyle(selected.Id, selected.Name, choice.Cost, (int)choice.Quantity, selected.Dice, selected.Lp, selected.Multiplier, selected.Source, selected.Page);
                if (added != null)
                    AddLifestyleFreeGrids(character, added, selected.Id);
            }
            else
            {
                added = character.AddVehicle(selected.Id, selected.Name, selected.Category, selected.Handling, selected.Accel, selected.Speed, selected.Pilot, selected.Body, selected.Armor, selected.Sensor, selected.Seats, selected.Avail, choice.Cost, selected.Source, selected.Page);
                if (added != null)
                {
                    if (selected.ModSlots.Length > 0)
                        added.SetField("modslots", selected.ModSlots);
                    if (selected.PowertrainModSlots.Length > 0)
                        added.SetField("powertrainmodslots", selected.PowertrainModSlots);
                    if (selected.ProtectionModSlots.Length > 0)
                        added.SetField("protectionmodslots", selected.ProtectionModSlots);
                    if (selected.WeaponModSlots.Length > 0)
                        added.SetField("weaponmodslots", selected.WeaponModSlots);
                    if (selected.BodyModSlots.Length > 0)
                        added.SetField("bodymodslots", selected.BodyModSlots);
                    if (selected.ElectromagneticModSlots.Length > 0)
                        added.SetField("electromagneticmodslots", selected.ElectromagneticModSlots);
                    if (selected.CosmeticModSlots.Length > 0)
                        added.SetField("cosmeticmodslots", selected.CosmeticModSlots);
                }
            }
            if (added == null)
                return;
            SpendNuyen(character, -PurchasePrice(kind, added), refresh);
            BindPurchases(list, character, kind);
        };
        if (kind == PurchaseKind.Lifestyle)
            this.FindControl<Button>("AddAdvancedLifestyle").Click += async (_, __) => await AddAdvancedLifestyle(character, list, refresh);
    }

    private async System.Threading.Tasks.Task AddAdvancedLifestyle(CharacterFile character, ListBox list, Action refresh)
    {
        LoadPurchases();
        List<PurchaseItem> catalog = PurchaseCatalog(PurchaseKind.Lifestyle);
        PurchaseChoice choice = await AskPurchase("Lifestyle", catalog, PurchaseCategories(PurchaseKind.Lifestyle), false, true, "Months", false);
        if (choice == null)
            return;
        PurchaseItem selected = choice.Item;
        CharacterNode added = character.AddLifestyle(selected.Id, selected.Name, choice.Cost, (int)choice.Quantity, selected.Dice, selected.Lp, selected.Multiplier, selected.Source, selected.Page);
        if (added == null)
            return;
        added.SetField("type", "Advanced");
        LifestyleBand band = LifestyleBandFor(selected.Name);
        added.SetField("area", "0");
        added.SetField("comforts", "0");
        added.SetField("security", "0");
        added.SetField("basearea", band.AreaMinimum.ToString(System.Globalization.CultureInfo.InvariantCulture));
        added.SetField("basecomforts", band.ComfortMinimum.ToString(System.Globalization.CultureInfo.InvariantCulture));
        added.SetField("basesecurity", band.SecurityMinimum.ToString(System.Globalization.CultureInfo.InvariantCulture));
        added.SetField("maxarea", band.AreaLimit.ToString(System.Globalization.CultureInfo.InvariantCulture));
        added.SetField("maxcomforts", band.ComfortLimit.ToString(System.Globalization.CultureInfo.InvariantCulture));
        added.SetField("maxsecurity", band.SecurityLimit.ToString(System.Globalization.CultureInfo.InvariantCulture));
        added.SetField("costforarea", PointText(band.AreaCost));
        added.SetField("costforcomforts", PointText(band.ComfortCost));
        added.SetField("costforsecurity", PointText(band.SecurityCost));
        AddLifestyleFreeGrids(character, added, selected.Id);
        SpendNuyen(character, -PurchasePrice(PurchaseKind.Lifestyle, added), refresh);
        BindPurchases(list, character, PurchaseKind.Lifestyle);
    }

    private static List<PurchaseItem> PurchaseCatalog(PurchaseKind kind)
    {
        if (kind == PurchaseKind.Armor)
            return _armor;
        if (kind == PurchaseKind.Weapon)
            return _weapons;
        if (kind == PurchaseKind.Drug)
            return _drugs;
        if (kind == PurchaseKind.Lifestyle)
            return _lifestyles;
        return _vehicles;
    }

    private static List<string> PurchaseCategories(PurchaseKind kind)
    {
        if (kind == PurchaseKind.Armor)
            return _armorCategories;
        if (kind == PurchaseKind.Weapon)
            return _weaponCategories;
        if (kind == PurchaseKind.Drug)
            return _drugCategories;
        if (kind == PurchaseKind.Vehicle)
            return _vehicleCategories;
        return new List<string>();
    }

    private static void BindPurchases(ListBox list, CharacterFile character, PurchaseKind kind)
    {
        AvaloniaList<PurchaseRow> items = new AvaloniaList<PurchaseRow>();
        List<CharacterNode> remaining = new List<CharacterNode>(kind == PurchaseKind.Armor ? character.Armors : kind == PurchaseKind.Weapon ? character.Weapons : kind == PurchaseKind.Drug ? character.Drugs : kind == PurchaseKind.Lifestyle ? character.Lifestyles : character.Vehicles);
        if (kind == PurchaseKind.Armor || kind == PurchaseKind.Weapon || kind == PurchaseKind.Vehicle)
        {
            AddPurchaseGroup(character, items, remaining, kind, "location", string.Empty, string.Empty);
            List<CharacterNode> locations = new List<CharacterNode>(kind == PurchaseKind.Armor ? character.ArmorLocations : kind == PurchaseKind.Weapon ? character.WeaponLocations : character.VehicleLocations);
            locations.Sort((left, right) => Count(left.Field("sortorder")).CompareTo(Count(right.Field("sortorder"))));
            foreach (CharacterNode location in locations)
                AddPurchaseGroup(character, items, remaining, kind, "location", location.Field("guid"), location.Field("name"));
            while (remaining.Count > 0)
                AddPurchaseGroup(character, items, remaining, kind, "location", remaining[0].Field("location"), "Other");
        }
        else if (kind == PurchaseKind.Drug)
        {
            foreach (string category in _drugCategories)
                AddPurchaseGroup(character, items, remaining, kind, "category", category, category);
            while (remaining.Count > 0)
            {
                string category = remaining[0].Field("category");
                AddPurchaseGroup(character, items, remaining, kind, "category", category, category.Length == 0 ? "Drugs" : category);
            }
        }
        else
            AddPurchaseGroup(character, items, remaining, kind, "name", null, string.Empty);
        list.ItemsSource = items;
    }

    private static void AddPurchaseGroup(CharacterFile character, AvaloniaList<PurchaseRow> items, List<CharacterNode> remaining, PurchaseKind kind, string field, string value, string header)
    {
        List<CharacterNode> matched = new List<CharacterNode>();
        for (int i = remaining.Count - 1; i >= 0; i--)
        {
            if (value != null && remaining[i].Field(field) != value)
                continue;
            matched.Add(remaining[i]);
            remaining.RemoveAt(i);
        }
        if (matched.Count == 0)
            return;
        matched.Sort((left, right) => string.Compare(PurchaseText(character, kind, left), PurchaseText(character, kind, right), StringComparison.CurrentCultureIgnoreCase));
        if (header.Length > 0)
            items.Add(new PurchaseRow { Header = true, Text = header });
        foreach (CharacterNode item in matched)
            items.Add(new PurchaseRow { Item = item });
    }

    private static string PurchaseText(CharacterFile character, PurchaseKind kind, CharacterNode item)
    {
        StringBuilder line = new StringBuilder(item.Field("name"));
        string extra = item.Field("extra");
        if (extra.Length > 0)
        {
            line.Append(" (");
            line.Append(extra);
            line.Append(')');
        }
        if (kind == PurchaseKind.Armor)
        {
            string armor = item.Field("armor");
            if (armor.IndexOf("Rating", StringComparison.Ordinal) >= 0)
                armor = PointText(CyberwareFormula(armor, Count(item.Field("rating"))));
            if (armor.Length > 0)
            {
                line.Append("  ");
                line.Append(armor);
            }
            if (Count(item.Field("rating")) > 0)
            {
                line.Append("  ");
                line.Append(item.Field("rating"));
            }
        }
        else if (kind == PurchaseKind.Weapon)
        {
            AppendDetail(line, item, "damage");
            AppendDetail(line, item, "ap");
            AppendDetail(line, item, "mode");
            string ammo = WeaponAmmoText(item);
            if (ammo.Length > 0)
            {
                line.Append("  ");
                line.Append(ammo);
            }
        }
        else if (kind == PurchaseKind.Drug)
        {
            if (item.Field("grade").Length > 0)
            {
                line.Append("  ");
                line.Append(item.Field("grade"));
            }
        }
        else if (kind == PurchaseKind.Vehicle)
        {
            AppendDetail(line, item, "category");
            AppendLabeled(line, "Handling", VehicleHandling(item));
            AppendLabeled(line, "Speed", item.Field("speed"));
            AppendLabeled(line, "Body", item.Field("body"));
            AppendLabeled(line, "Armor", item.Field("armor"));
        }
        else
        {
            line.Append("  ");
            decimal shown = LifestyleShown(character, item);
            string monthly = LifestyleCostText(character, item);
            line.Append(monthly);
            if (monthly == PointText(shown))
            {
                line.Append("/month  ");
                line.Append(PointText(shown * 12));
                line.Append("/year");
            }
            int months = Count(item.Field("months"));
            if (months <= 0)
                months = 1;
            line.Append("  ");
            line.Append(months);
            line.Append(months == 1 ? " month" : " months");
        }
        return line.ToString();
    }

    private static string VehicleHandling(CharacterNode item)
    {
        string handling = item.Field("handling");
        string offroad = item.Field("offroadhandling");
        if (offroad.Length > 0 && offroad != "0" && handling.IndexOf('/') < 0)
            return handling + "/" + offroad;
        return handling;
    }

    private static void AppendLabeled(StringBuilder line, string label, string value)
    {
        if (value.Length == 0)
            return;
        line.Append("  ");
        line.Append(label);
        line.Append(' ');
        line.Append(value);
    }

    private static void AppendDetail(StringBuilder line, CharacterNode item, string field)
    {
        string value = item.Field(field);
        if (value.Length == 0)
            return;
        line.Append("  ");
        line.Append(value);
    }

    private static string PurchaseChildren(PurchaseKind kind, CharacterNode item)
    {
        StringBuilder text = new StringBuilder();
        if (kind == PurchaseKind.Armor)
        {
            foreach (CharacterNode mod in item.Children("armormods", "armormod"))
                AppendChild(text, mod.Field("name"));
            foreach (CharacterNode gear in item.Children("gears", "gear"))
                AppendChild(text, GearText(gear));
        }
        else if (kind == PurchaseKind.Weapon)
        {
            foreach (CharacterNode accessory in item.Children("accessories", "accessory"))
                AppendChild(text, accessory.Field("name"));
            foreach (CharacterNode underbarrel in item.Children("underbarrel", "weapon"))
                AppendChild(text, underbarrel.Field("name"));
        }
        else if (kind == PurchaseKind.Vehicle)
        {
            foreach (CharacterNode mod in item.Children("mods", "mod"))
                AppendChild(text, mod.Field("name"));
            foreach (CharacterNode gear in item.Children("gears", "gear"))
                AppendChild(text, GearText(gear));
            foreach (CharacterNode weapon in item.Children("weapons", "weapon"))
                AppendChild(text, weapon.Field("name"));
        }
        return text.ToString();
    }

    private static void AppendChild(StringBuilder text, string line)
    {
        if (line.Length == 0)
            return;
        if (text.Length > 0)
            text.Append('\n');
        text.Append("    ");
        text.Append(line);
    }

    private static decimal PurchasePrice(PurchaseKind kind, CharacterNode item)
    {
        if (kind == PurchaseKind.Drug)
        {
            decimal quantity = DecimalOf(item.Field("quantity"));
            if (quantity == 0)
                quantity = 1;
            return CyberwareFormula(item.Field("cost"), 0) * quantity * DrugGradeCost(item.Field("grade"));
        }
        if (kind == PurchaseKind.Lifestyle)
        {
            int months = Count(item.Field("months"));
            if (months <= 0)
                months = 1;
            return DecimalOf(item.Field("cost")) * months;
        }
        return CyberwareFormula(item.Field("cost"), Count(item.Field("rating")));
    }

    private static string LifestyleCostText(CharacterFile character, CharacterNode lifestyle)
    {
        string cost = lifestyle.Field("cost");
        decimal monthly = DecimalOf(cost);
        if (cost.Length > 0 && monthly == 0 && cost.Trim() != "0")
            return cost;
        return PointText(LifestyleShown(character, lifestyle));
    }

    private static int LifestyleMonths(CharacterNode lifestyle)
    {
        int months = Count(lifestyle.Field("months"));
        return months <= 0 ? 1 : months;
    }

    private static decimal LifestyleShown(CharacterFile character, CharacterNode lifestyle)
    {
        decimal monthly = LifestyleMonthlyBase(lifestyle);
        if (lifestyle.Field("trustfund") != "True")
            monthly *= 1 + LifestyleMetatypePercent(character, lifestyle) / 100;
        decimal raw = DecimalOf(lifestyle.Field("cost"));
        decimal multiplier = 1;
        decimal baseMultiplier = 1;
        decimal flat = 0;
        foreach (CharacterNode quality in lifestyle.Children("lifestylequalities", "lifestylequality"))
        {
            if (!LifestyleQualityPriced(quality) || !LifestyleQualityLater(quality))
                continue;
            decimal part = DecimalOf(quality.Field("multiplier"));
            if (part != 0)
                multiplier *= 1 + part / 100;
            decimal basePart = DecimalOf(quality.Field("basemultiplier"));
            if (basePart != 0)
                baseMultiplier *= 1 + basePart / 100;
            flat += CyberwareFormula(quality.Field("cost"), 0);
        }
        if (multiplier != 1)
            monthly *= multiplier;
        monthly += flat;
        if (baseMultiplier != 1)
            monthly += raw * (baseMultiplier - 1);
        if (monthly < 0)
            monthly = 0;
        monthly += LifestyleContractCost(lifestyle);
        return monthly;
    }

    private static decimal LifestyleContractCost(CharacterNode lifestyle)
    {
        decimal total = 0;
        foreach (CharacterNode quality in lifestyle.Children("lifestylequalities", "lifestylequality"))
        {
            if (!LifestyleQualityPriced(quality) || !LifestyleQualityContract(quality))
                continue;
            total += CyberwareFormula(quality.Field("cost").Replace(" div ", " / ", StringComparison.OrdinalIgnoreCase), 0);
        }
        string increment = lifestyle.Field("increment");
        if (string.Equals(increment, "Week", StringComparison.OrdinalIgnoreCase))
            total /= 4.34812m;
        else if (string.Equals(increment, "Day", StringComparison.OrdinalIgnoreCase))
            total /= 4.34812m * 7;
        return total;
    }

    private static decimal LifestyleServiceExtra(CharacterFile character, CharacterNode lifestyle)
    {
        decimal pre = LifestyleMonthlyBase(lifestyle);
        decimal factor = lifestyle.Field("trustfund") == "True" ? 1 : 1 + LifestyleMetatypePercent(character, lifestyle) / 100;
        return LifestyleShown(character, lifestyle) - pre * factor;
    }

    private static decimal LifestylePricedMonthly(CharacterFile character, CharacterNode lifestyle)
    {
        return LifestyleMonthlyBase(lifestyle) + LifestyleServiceExtra(character, lifestyle);
    }

    private static decimal LifestyleMonthlyBase(CharacterNode lifestyle)
    {
        decimal raw = DecimalOf(lifestyle.Field("cost"));
        decimal baseMultiplier = 1;
        decimal assetMultiplier = 1;
        decimal assetFlat = 0;
        decimal otherMultiplier = 1;
        decimal otherFlat = 0;
        foreach (CharacterNode quality in lifestyle.Children("lifestylequalities", "lifestylequality"))
        {
            if (!LifestyleQualityPriced(quality) || LifestyleQualityLater(quality) || LifestyleQualityContract(quality))
                continue;
            decimal basePart = DecimalOf(quality.Field("basemultiplier"));
            if (basePart != 0)
                baseMultiplier *= 1 + basePart / 100;
            if (LifestyleQualityAsset(quality))
            {
                decimal part = DecimalOf(quality.Field("multiplier"));
                if (part != 0)
                    assetMultiplier *= 1 + part / 100;
                assetFlat += CyberwareFormula(quality.Field("cost"), 0);
            }
            else
            {
                decimal part = DecimalOf(quality.Field("multiplier"));
                if (part != 0)
                    otherMultiplier *= 1 + part / 100;
                otherFlat += CyberwareFormula(quality.Field("cost"), 0);
            }
        }
        decimal monthly = raw * baseMultiplier;
        int area = Count(lifestyle.Field("area"));
        int comforts = Count(lifestyle.Field("comforts"));
        int security = Count(lifestyle.Field("security"));
        int aspectPoints = area + comforts + security;
        if (aspectPoints != 0)
            monthly *= 1 + 0.1m * aspectPoints;
        monthly += area * LifestyleAspectRate(lifestyle, "area") + comforts * LifestyleAspectRate(lifestyle, "comforts") + security * LifestyleAspectRate(lifestyle, "security");
        monthly = monthly * assetMultiplier + assetFlat;
        monthly = monthly * otherMultiplier + otherFlat;
        int roommates = LifestyleRoommateCount(lifestyle);
        if (roommates > 0)
            monthly *= 1 + 0.1m * roommates;
        if (monthly < 0)
            monthly = 0;
        if (LifestyleSplitsCost(lifestyle))
            monthly /= roommates + 1;
        return monthly;
    }

    private static int LifestyleRoommateCount(CharacterNode lifestyle)
    {
        if (lifestyle.Field("trustfund") == "True")
            return 0;
        int roommates = Count(lifestyle.Field("roommates"));
        return roommates < 0 ? 0 : roommates;
    }

    private static bool LifestyleSplitsCost(CharacterNode lifestyle)
    {
        if (LifestyleRoommateCount(lifestyle) <= 0 || lifestyle.Element == null)
            return false;
        XElement split = lifestyle.Element.Element("splitcostwithroommates");
        if (split != null)
            return split.Value == "True";
        XElement primary = lifestyle.Element.Element("primarytenant");
        if (primary != null)
            return primary.Value != "True";
        return true;
    }

    private sealed class LifestyleBand
    {
        public int AreaMinimum;
        public int AreaLimit;
        public int ComfortMinimum;
        public int ComfortLimit;
        public int SecurityMinimum;
        public int SecurityLimit;
        public decimal AreaCost;
        public decimal ComfortCost;
        public decimal SecurityCost;
    }

    private static void LoadLifestyleBands(XElement root)
    {
        if (_lifestyleBands == null)
            _lifestyleBands = new Dictionary<string, LifestyleBand>(System.StringComparer.OrdinalIgnoreCase);
        ReadLifestyleBand(root, "neighborhoods", "neighborhood", 0);
        ReadLifestyleBand(root, "comforts", "comfort", 1);
        ReadLifestyleBand(root, "securities", "security", 2);
        XElement lifestyles = root.Element("lifestyles");
        if (lifestyles == null)
            return;
        foreach (XElement node in lifestyles.Elements("lifestyle"))
        {
            string name = node.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            LifestyleBand band = LifestyleBandFor(name);
            if (node.Element("costforarea") != null)
                band.AreaCost = DecimalOf(node.Element("costforarea").Value);
            if (node.Element("costforcomforts") != null)
                band.ComfortCost = DecimalOf(node.Element("costforcomforts").Value);
            if (node.Element("costforsecurity") != null)
                band.SecurityCost = DecimalOf(node.Element("costforsecurity").Value);
        }
    }

    private static void ReadLifestyleBand(XElement root, string containerName, string itemName, int kind)
    {
        XElement container = root.Element(containerName);
        if (container == null)
            return;
        foreach (XElement node in container.Elements(itemName))
        {
            string name = node.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            LifestyleBand band = LifestyleBandFor(name);
            int minimum = Count(node.Element("minimum")?.Value);
            int limit = Count(node.Element("limit")?.Value);
            if (kind == 0)
            {
                band.AreaMinimum = minimum;
                band.AreaLimit = limit;
            }
            else if (kind == 1)
            {
                band.ComfortMinimum = minimum;
                band.ComfortLimit = limit;
            }
            else
            {
                band.SecurityMinimum = minimum;
                band.SecurityLimit = limit;
            }
        }
    }

    private static LifestyleBand LifestyleBandFor(string name)
    {
        if (name == "Middle")
            name = "Medium";
        if (_lifestyleBands == null)
            _lifestyleBands = new Dictionary<string, LifestyleBand>(System.StringComparer.OrdinalIgnoreCase);
        if (!_lifestyleBands.TryGetValue(name ?? string.Empty, out LifestyleBand band))
        {
            band = new LifestyleBand();
            _lifestyleBands[name ?? string.Empty] = band;
        }
        return band;
    }

    private static string LifestyleBaseName(CharacterNode lifestyle)
    {
        string name = lifestyle.Field("baselifestyle");
        if (name.Length == 0)
            name = lifestyle.Field("name");
        return name == "Middle" ? "Medium" : name;
    }

    private static bool LifestyleIsAdvanced(CharacterNode lifestyle)
    {
        string type = lifestyle.Field("type");
        return type.Length > 0 && type != "Standard";
    }

    private static int LifestyleAspectCap(CharacterNode lifestyle, string kind)
    {
        string maxName = kind == "area" ? "maxarea" : kind == "comforts" ? "maxcomforts" : "maxsecurity";
        string baseName = kind == "area" ? "basearea" : kind == "comforts" ? "basecomforts" : "basesecurity";
        XElement maxElement = lifestyle.Element == null ? null : lifestyle.Element.Element(maxName);
        XElement baseElement = lifestyle.Element == null ? null : lifestyle.Element.Element(baseName);
        int maximum;
        int minimum;
        if (maxElement != null && baseElement != null)
        {
            maximum = Count(maxElement.Value);
            minimum = Count(baseElement.Value);
        }
        else
        {
            LifestyleBand band = LifestyleBandFor(LifestyleBaseName(lifestyle));
            if (kind == "area")
            {
                maximum = band.AreaLimit;
                minimum = band.AreaMinimum;
            }
            else if (kind == "comforts")
            {
                maximum = band.ComfortLimit;
                minimum = band.ComfortMinimum;
            }
            else
            {
                maximum = band.SecurityLimit;
                minimum = band.SecurityMinimum;
            }
        }
        int room = maximum - minimum;
        return room < 0 ? 0 : room;
    }

    private static decimal LifestyleAspectRate(CharacterNode lifestyle, string kind)
    {
        string primary = kind == "area" ? "costforarea" : kind == "comforts" ? "costforcomforts" : "costforsecurity";
        XElement element = lifestyle.Element == null ? null : lifestyle.Element.Element(primary);
        if (element == null && kind == "area" && lifestyle.Element != null)
            element = lifestyle.Element.Element("costforearea");
        if (element != null)
            return DecimalOf(element.Value);
        LifestyleBand band = LifestyleBandFor(LifestyleBaseName(lifestyle));
        if (kind == "area")
            return band.AreaCost;
        if (kind == "comforts")
            return band.ComfortCost;
        return band.SecurityCost;
    }

    private Control LifestyleAspectControls(CharacterFile character, CharacterNode lifestyle, TextBlock title, Action refresh)
    {
        StackPanel block = new StackPanel { Spacing = 4, Margin = new Thickness(0, 4, 0, 0) };
        block.Children.Add(LifestyleAspectSpinner(character, lifestyle, title, refresh, "Area", "area"));
        block.Children.Add(LifestyleAspectSpinner(character, lifestyle, title, refresh, "Comforts", "comforts"));
        block.Children.Add(LifestyleAspectSpinner(character, lifestyle, title, refresh, "Security", "security"));
        return block;
    }

    private Control LifestyleAspectSpinner(CharacterFile character, CharacterNode lifestyle, TextBlock title, Action refresh, string label, string field)
    {
        int stored = Count(lifestyle.Field(field));
        if (stored < 0)
            stored = 0;
        int cap = LifestyleAspectCap(lifestyle, field);
        TextBlock count = new TextBlock { Text = stored.ToString(), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
        NumericUpDown spinner = new NumericUpDown
        {
            Minimum = 0,
            Maximum = Math.Max(cap, stored),
            Value = stored,
            Increment = 1,
            FormatString = "0",
            MinWidth = 88,
            VerticalAlignment = VerticalAlignment.Center
        };
        bool updating = false;
        spinner.ValueChanged += (_, __) =>
        {
            if (updating || !spinner.Value.HasValue)
                return;
            int next = (int)spinner.Value.Value;
            if (next < 0)
                next = 0;
            int current = Count(lifestyle.Field(field));
            if (current < 0)
                current = 0;
            if (next == current)
                return;
            if (next > current && (next > cap || LifestylePointsRemaining(lifestyle, 0) - (next - current) < 0))
            {
                updating = true;
                spinner.Value = current;
                count.Text = current.ToString();
                updating = false;
                return;
            }
            decimal before = LifestylePricedMonthly(character, lifestyle);
            lifestyle.SetField(field, next.ToString(System.Globalization.CultureInfo.InvariantCulture));
            count.Text = next.ToString();
            decimal after = LifestylePricedMonthly(character, lifestyle);
            SpendNuyen(character, (before - after) * LifestyleMonths(lifestyle), refresh);
            title.Text = PurchaseText(character, PurchaseKind.Lifestyle, lifestyle);
        };
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, MinWidth = 72 });
        line.Children.Add(count);
        line.Children.Add(spinner);
        return line;
    }

    private Control LifestyleRoommateControls(CharacterFile character, CharacterNode lifestyle, TextBlock title, Action refresh)
    {
        bool trust = lifestyle.Field("trustfund") == "True";
        int stored = trust ? 0 : Count(lifestyle.Field("roommates"));
        if (stored < 0)
            stored = 0;
        TextBlock count = new TextBlock { Text = stored.ToString(), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 24 };
        NumericUpDown roommates = new NumericUpDown
        {
            Minimum = 0,
            Maximum = Math.Max(100, stored),
            Value = stored,
            Increment = 1,
            FormatString = "0",
            MinWidth = 88,
            IsEnabled = !trust,
            VerticalAlignment = VerticalAlignment.Center
        };
        CheckBox split = new CheckBox
        {
            Content = "Split",
            IsChecked = !trust && LifestyleSplitsCost(lifestyle),
            IsEnabled = !trust && stored > 0,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };
        bool updating = false;
        roommates.ValueChanged += (_, __) =>
        {
            if (trust || updating || !roommates.Value.HasValue)
                return;
            int next = (int)roommates.Value.Value;
            if (next < 0)
                next = 0;
            int current = Count(lifestyle.Field("roommates"));
            if (next == current)
                return;
            decimal before = LifestylePricedMonthly(character, lifestyle);
            lifestyle.SetField("roommates", next.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (next == 0)
            {
                lifestyle.SetField("splitcostwithroommates", "False");
                updating = true;
                split.IsChecked = false;
                split.IsEnabled = false;
                updating = false;
            }
            else
            {
                if (lifestyle.Element.Element("splitcostwithroommates") == null)
                    lifestyle.SetField("splitcostwithroommates", split.IsChecked == true ? "True" : "False");
                split.IsEnabled = true;
            }
            count.Text = next.ToString();
            decimal after = LifestylePricedMonthly(character, lifestyle);
            SpendNuyen(character, (before - after) * LifestyleMonths(lifestyle), refresh);
            title.Text = PurchaseText(character, kind: PurchaseKind.Lifestyle, lifestyle);
        };
        split.IsCheckedChanged += (_, __) =>
        {
            if (trust || updating)
                return;
            bool on = split.IsChecked == true;
            if (on == LifestyleSplitsCost(lifestyle))
                return;
            if (on && Count(lifestyle.Field("roommates")) <= 0)
            {
                updating = true;
                split.IsChecked = false;
                updating = false;
                return;
            }
            decimal before = LifestylePricedMonthly(character, lifestyle);
            lifestyle.SetField("splitcostwithroommates", on ? "True" : "False");
            decimal after = LifestylePricedMonthly(character, lifestyle);
            SpendNuyen(character, (before - after) * LifestyleMonths(lifestyle), refresh);
            title.Text = PurchaseText(character, PurchaseKind.Lifestyle, lifestyle);
        };
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 0, 8, 0) };
        line.Children.Add(new TextBlock { Text = "Roommates", VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(count);
        line.Children.Add(roommates);
        line.Children.Add(split);
        return line;
    }

    private static bool LifestyleQualityPriced(CharacterNode quality)
    {
        if (quality.Field("free") == "True" || quality.Field("lifestylequalitysource") == "BuiltIn")
            return false;
        return LifestyleQualityManaged(quality);
    }

    private static bool LifestyleQualityManaged(CharacterNode quality)
    {
        string category = quality.Field("category");
        return category == "Positive" || category == "Negative" || category == "Contracts" || category.StartsWith("Entertainment", StringComparison.Ordinal);
    }

    private static bool LifestyleQualityContract(CharacterNode quality)
    {
        return quality.Field("category") == "Contracts";
    }

    private static bool LifestyleQualityAsset(CharacterNode quality)
    {
        return quality.Field("category").IndexOf("Asset", StringComparison.Ordinal) >= 0;
    }

    private static bool LifestyleQualityLater(CharacterNode quality)
    {
        string category = quality.Field("category");
        return category.StartsWith("Entertainment", StringComparison.Ordinal) && category.IndexOf("Asset", StringComparison.Ordinal) < 0;
    }

    private static bool LifestyleQualityFree(CharacterNode quality)
    {
        return quality.Field("free") == "True" || quality.Field("lifestylequalitysource") == "BuiltIn";
    }

    private static int LifestylePointCost(CharacterNode quality)
    {
        if (quality.Field("free") == "True" || quality.Field("uselpcost") == "False")
            return 0;
        return Count(quality.Field("lp"));
    }

    private static int LifestylePointsRemaining(CharacterNode lifestyle, int extra)
    {
        int pool = Count(lifestyle.Field("lp"));
        int spent = 0;
        int returned = 0;
        foreach (CharacterNode quality in lifestyle.Children("lifestylequalities", "lifestylequality"))
        {
            int lp = LifestylePointCost(quality);
            if (lp > 0)
                spent += lp;
            else if (lp < 0)
                returned -= lp;
        }
        if (extra > 0)
            spent += extra;
        else if (extra < 0)
            returned -= extra;
        int bonus = LifestyleRoommateCount(lifestyle) + returned;
        int cap = pool * 2;
        if (bonus > cap)
            bonus = cap;
        return pool + bonus - spent - Count(lifestyle.Field("area")) - Count(lifestyle.Field("comforts")) - Count(lifestyle.Field("security"));
    }

    private static decimal DrugGradeCost(string name)
    {
        LoadPurchases();
        if (name.Length == 0)
            return 1;
        foreach (DrugGradeInfo grade in _drugGrades)
        {
            if (grade.Name == name)
                return grade.Cost <= 0 ? 1 : grade.Cost;
        }
        return 1;
    }

    private async Task<PurchaseChoice> AskPurchase(string title, List<PurchaseItem> items, List<string> categories, bool rating, bool quantity, string quantityTitle, bool grade)
    {
        List<PurchaseItem> pool = items;
        if (categories.Count > 1)
        {
            List<CatalogItem> categoryChoices = new List<CatalogItem>();
            foreach (string category in categories)
            {
                bool any = false;
                foreach (PurchaseItem item in items)
                {
                    if (item.Category == category)
                    {
                        any = true;
                        break;
                    }
                }
                if (any)
                    categoryChoices.Add(new CatalogItem { Name = category });
            }
            CatalogItem categoryChoice = await AskCatalog("Category", categoryChoices);
            if (categoryChoice == null)
                return null;
            pool = new List<PurchaseItem>();
            foreach (PurchaseItem item in items)
            {
                if (item.Category == categoryChoice.Name)
                    pool.Add(item);
            }
        }
        List<CatalogItem> choices = new List<CatalogItem>();
        foreach (PurchaseItem item in pool)
            choices.Add(new CatalogItem { Id = item.Id, Name = item.Name, Source = item.Source, Page = item.Page });
        choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
        CatalogItem chosen = await AskCatalog(title, choices);
        if (chosen == null)
            return null;
        PurchaseItem selected = null;
        foreach (PurchaseItem item in pool)
        {
            if (selected != null)
                continue;
            if (item.Id.Length > 0 ? item.Id == chosen.Id : item.Name == chosen.Name)
            {
                selected = item;
                break;
            }
        }
        if (selected == null)
            return null;
        PurchaseChoice result = new PurchaseChoice { Item = selected, Cost = selected.Cost };
        int maxRating = Count(selected.MaxRating);
        if (rating && maxRating > 0)
        {
            int minRating = Count(selected.MinRating);
            if (minRating <= 0)
                minRating = 1;
            decimal? picked = await AskNumber("Rating", selected.Name, minRating, maxRating, minRating, true);
            if (!picked.HasValue)
                return null;
            result.Rating = (int)picked.Value;
        }
        if (selected.NeedsExtra)
        {
            string extra = await AskText(title, selected.Name);
            if (extra == null)
                return null;
            result.Extra = extra;
        }
        if (result.Cost.StartsWith("Variable(", StringComparison.Ordinal) && result.Cost.EndsWith(")"))
        {
            string span = result.Cost.Substring("Variable(".Length, result.Cost.Length - "Variable(".Length - 1);
            int hyphen = span.IndexOf('-');
            decimal minimum = 0;
            decimal maximum = 1000000;
            if (hyphen >= 0)
            {
                minimum = DecimalOf(span.Substring(0, hyphen));
                maximum = DecimalOf(span.Substring(hyphen + 1));
            }
            else
                minimum = DecimalOf(span);
            if (maximum > 1000000)
                maximum = 1000000;
            decimal? picked = await AskNumber("Cost", selected.Name, minimum, maximum, minimum, false);
            if (!picked.HasValue)
                return null;
            result.Cost = PointText(picked.Value);
        }
        if (grade)
        {
            List<CatalogItem> grades = new List<CatalogItem>();
            foreach (DrugGradeInfo drugGrade in _drugGrades)
                grades.Add(new CatalogItem { Name = drugGrade.Name });
            CatalogItem gradeChoice = await AskCatalog("Grade", grades);
            if (gradeChoice == null)
                return null;
            result.Grade = gradeChoice.Name;
            foreach (DrugGradeInfo drugGrade in _drugGrades)
            {
                if (drugGrade.Name == gradeChoice.Name)
                    result.GradeThreshold = drugGrade.Threshold;
            }
        }
        if (quantity)
        {
            decimal? picked = await AskNumber(quantityTitle, selected.Name, 1, quantityTitle == "Months" ? 120 : 10000, 1, true);
            if (!picked.HasValue)
                return null;
            result.Quantity = picked.Value;
        }
        return result;
    }

    private static void LoadPurchases()
    {
        if (_armor != null)
            return;
        _armor = new List<PurchaseItem>();
        _weapons = new List<PurchaseItem>();
        _drugs = new List<PurchaseItem>();
        _lifestyles = new List<PurchaseItem>();
        _vehicles = new List<PurchaseItem>();
        _armorCategories = new List<string>();
        _weaponCategories = new List<string>();
        _drugCategories = new List<string>();
        _vehicleCategories = new List<string>();
        _drugGrades = new List<DrugGradeInfo>();
        _accessories = new List<WeaponAccessoryInfo>();
        _armorMods = new List<ArmorModInfo>();
        _vehicleMods = new List<VehicleModInfo>();
        _weaponMounts = new List<WeaponMountPart>();
        _weaponMountMods = new List<WeaponMountModInfo>();
        _lifestyleQualities = new List<LifestyleQualityInfo>();
        _lifestyleFreeGrids = new Dictionary<string, List<LifestyleFreeGrid>>();
        _lifestyleBands = new Dictionary<string, LifestyleBand>(System.StringComparer.OrdinalIgnoreCase);
        LoadPurchaseFile("armor.xml", "armors", "armor", _armor, _armorCategories, true, false);
        LoadPurchaseFile("weapons.xml", "weapons", "weapon", _weapons, _weaponCategories, true, true);
        LoadPurchaseFile("drugs.xml", "drugs", "drug", _drugs, _drugCategories, false, false);
        LoadPurchaseFile("lifestyles.xml", "lifestyles", "lifestyle", _lifestyles, null, false, false);
        LoadPurchaseFile("vehicles.xml", "vehicles", "vehicle", _vehicles, _vehicleCategories, true, false);
    }

    private static void LoadPurchaseFile(string file, string containerName, string itemName, List<PurchaseItem> items, List<string> categories, bool useCategories, bool weapon)
    {
        string path = DataFilePath(file);
        if (path.Length == 0)
            return;
        XElement root = XDocument.Load(path).Root;
        if (root == null)
            return;
        if (weapon)
            LoadWeaponAccessories(root);
        if (file == "armor.xml")
            LoadArmorMods(root);
        if (file == "vehicles.xml")
        {
            LoadVehicleMods(root);
            LoadWeaponMounts(root);
            LoadWeaponMountMods(root);
        }
        if (file == "lifestyles.xml")
        {
            LoadLifestyleQualities(root);
            LoadLifestyleBands(root);
        }
        if (file == "drugs.xml")
        {
            XElement grades = root.Element("grades");
            if (grades != null)
            {
                foreach (XElement grade in grades.Elements("grade"))
                {
                    string name = grade.Element("name")?.Value ?? string.Empty;
                    if (name.Length == 0)
                        continue;
                    _drugGrades.Add(new DrugGradeInfo
                    {
                        Name = name,
                        Cost = DecimalOf(grade.Element("cost")?.Value),
                        Threshold = DecimalOf(grade.Element("addictionthreshold")?.Value)
                    });
                }
            }
        }
        if (useCategories && categories != null)
        {
            XElement categoryRoot = root.Element("categories");
            if (categoryRoot != null)
            {
                foreach (XElement category in categoryRoot.Elements("category"))
                {
                    if (category.Value.Length > 0)
                        categories.Add(category.Value);
                }
            }
        }
        XElement container = root.Element(containerName);
        if (container == null)
            return;
        foreach (XElement node in container.Elements(itemName))
        {
            if (node.Element("hide") != null)
                continue;
            if (weapon && node.Element("cyberware")?.Value == "True")
                continue;
            string name = node.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            PurchaseItem item = new PurchaseItem
            {
                Id = node.Element("id")?.Value ?? string.Empty,
                Name = name,
                Category = node.Element("category")?.Value ?? string.Empty,
                Cost = node.Element("cost")?.Value ?? "0",
                Source = node.Element("source")?.Value ?? string.Empty,
                Page = node.Element("page")?.Value ?? string.Empty,
                Avail = node.Element("avail")?.Value ?? string.Empty,
                MinRating = node.Element("minrating")?.Value ?? string.Empty,
                MaxRating = node.Element("rating")?.Value ?? string.Empty,
                Armor = node.Element("armor")?.Value ?? string.Empty,
                ArmorCapacity = node.Element("armorcapacity")?.Value ?? string.Empty,
                Type = node.Element("type")?.Value ?? string.Empty,
                Damage = node.Element("damage")?.Value ?? string.Empty,
                Ap = node.Element("ap")?.Value ?? string.Empty,
                Mode = node.Element("mode")?.Value ?? string.Empty,
                Ammo = node.Element("ammo")?.Value ?? string.Empty,
                Accuracy = node.Element("accuracy")?.Value ?? string.Empty,
                Reach = node.Element("reach")?.Value ?? string.Empty,
                Threshold = node.Element("threshold")?.Value ?? string.Empty,
                Addiction = node.Element("addictiontype")?.Value ?? string.Empty,
                Vectors = node.Element("vectors")?.Value ?? string.Empty,
                Dice = node.Element("dice")?.Value ?? string.Empty,
                Lp = node.Element("lp")?.Value ?? string.Empty,
                Multiplier = node.Element("multiplier")?.Value ?? string.Empty,
                Handling = node.Element("handling")?.Value ?? string.Empty,
                Accel = node.Element("accel")?.Value ?? string.Empty,
                Speed = node.Element("speed")?.Value ?? string.Empty,
                Pilot = node.Element("pilot")?.Value ?? string.Empty,
                Body = node.Element("body")?.Value ?? string.Empty,
                Seats = node.Element("seats")?.Value ?? string.Empty,
                Sensor = node.Element("sensor")?.Value ?? string.Empty
            };
            if (weapon)
            {
                item.Slots = MountList(node.Element("accessorymounts"));
                item.DoubleSlots = MountList(node.Element("doubledcostaccessorymounts"));
                item.AllowAccessory = node.Element("allowaccessory")?.Value != "False";
                item.Spec = node.Element("spec")?.Value ?? string.Empty;
                item.Spec2 = node.Element("spec2")?.Value ?? string.Empty;
                item.AmmoCategory = node.Element("ammocategory")?.Value ?? string.Empty;
                item.Conceal = node.Element("conceal")?.Value ?? string.Empty;
                item.UseSkill = node.Element("useskill")?.Value ?? string.Empty;
            }
            if (file == "armor.xml")
            {
                item.ForceModCategory = node.Element("forcemodcategory")?.Value ?? string.Empty;
                item.AddModCategory = node.Element("addmodcategory")?.Value ?? string.Empty;
            }
            if (file == "vehicles.xml")
            {
                item.ModSlots = node.Element("modslots")?.Value ?? string.Empty;
                item.PowertrainModSlots = node.Element("powertrainmodslots")?.Value ?? string.Empty;
                item.ProtectionModSlots = node.Element("protectionmodslots")?.Value ?? string.Empty;
                item.WeaponModSlots = node.Element("weaponmodslots")?.Value ?? string.Empty;
                item.BodyModSlots = node.Element("bodymodslots")?.Value ?? string.Empty;
                item.ElectromagneticModSlots = node.Element("electromagneticmodslots")?.Value ?? string.Empty;
                item.CosmeticModSlots = node.Element("cosmeticmodslots")?.Value ?? string.Empty;
            }
            XElement bonus = node.Element("bonus");
            if (bonus != null)
            {
                foreach (XElement child in bonus.Descendants())
                {
                    if (child.Name.LocalName == "selecttext" || child.Name.LocalName == "selectattribute" || child.Name.LocalName == "selectskill")
                        item.NeedsExtra = true;
                }
            }
            if (categories != null && item.Category.Length > 0 && !categories.Contains(item.Category))
                categories.Add(item.Category);
            items.Add(item);
        }
    }

    private static void LoadWeaponAccessories(XElement root)
    {
        if (_accessories == null)
            _accessories = new List<WeaponAccessoryInfo>();
        XElement accessories = root.Element("accessories");
        if (accessories == null)
            return;
        foreach (XElement node in accessories.Elements("accessory"))
        {
            if (node.Element("hide") != null)
                continue;
            string name = node.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            int max = 0;
            int.TryParse(node.Element("rating")?.Value, out max);
            if (max < 0)
                max = 0;
            _accessories.Add(new WeaponAccessoryInfo
            {
                Id = node.Element("id")?.Value ?? string.Empty,
                Name = name,
                Mount = node.Element("mount")?.Value ?? string.Empty,
                ExtraMount = node.Element("extramount")?.Value ?? string.Empty,
                AddMount = node.Element("addmount")?.Value ?? string.Empty,
                Cost = node.Element("cost")?.Value ?? "0",
                Avail = node.Element("avail")?.Value ?? string.Empty,
                Source = node.Element("source")?.Value ?? string.Empty,
                Page = node.Element("page")?.Value ?? string.Empty,
                Rc = node.Element("rc")?.Value ?? string.Empty,
                Conceal = node.Element("conceal")?.Value ?? string.Empty,
                Accuracy = node.Element("accuracy")?.Value ?? string.Empty,
                AmmoBonus = node.Element("ammobonus")?.Value ?? string.Empty,
                AmmoReplace = node.Element("ammoreplace")?.Value ?? string.Empty,
                ModifyAmmo = node.Element("modifyammocapacity")?.Value ?? string.Empty,
                MaxRating = max,
                Required = node.Element("required"),
                Forbidden = node.Element("forbidden")
            });
        }
    }

    private static string MountList(XElement parent)
    {
        if (parent == null)
            return string.Empty;
        StringBuilder text = new StringBuilder();
        foreach (XElement mount in parent.Elements("mount"))
        {
            string value = mount.Value.Trim();
            if (value.Length == 0)
                continue;
            if (text.Length > 0)
                text.Append('/');
            text.Append(value);
        }
        return text.ToString();
    }

    private static Control AccessoryLine(CharacterFile character, CharacterNode weapon, CharacterNode accessory, ListBox list, Action refresh, PurchaseKind kind)
    {
        bool included = accessory.Field("included") == "True";
        string label = AccessoryLabel(accessory);
        if (included)
            return new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(16, 2, 0, 0) };
        Grid row = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,72"), Margin = new Thickness(16, 2, 0, 0) };
        AddCell(row, new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 0);
        Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
        CharacterNode captured = accessory;
        remove.Click += (_, __) =>
        {
            decimal nuyen = AccessoryPrice(weapon, captured);
            if (captured.Element.Parent != null)
                captured.Element.Remove();
            SpendNuyen(character, nuyen, refresh);
            BindPurchases(list, character, kind);
        };
        AddCell(row, remove, 1);
        return row;
    }

    private static string AccessoryLabel(CharacterNode accessory)
    {
        string name = accessory.Field("name");
        string mount = accessory.Field("mount");
        string extra = accessory.Field("extramount");
        List<string> mounts = new List<string>();
        if (mount.Length > 0 && mount != "None")
            mounts.Add(mount);
        if (extra.Length > 0 && extra != "None" && extra != mount)
            mounts.Add(extra);
        if (mounts.Count > 0)
            name += " (" + string.Join(", ", mounts) + ")";
        int rating = (int)DecimalOf(accessory.Field("rating"));
        if (rating > 0)
            name += " " + rating.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return name;
    }

    private static string UnderbarrelText(CharacterNode weapon)
    {
        StringBuilder text = new StringBuilder();
        foreach (CharacterNode underbarrel in weapon.Children("underbarrel", "weapon"))
            AppendChild(text, underbarrel.Field("name"));
        return text.ToString();
    }

    private async Task PickWeaponAccessory(CharacterFile character, CharacterNode weapon, ListBox list, Action refresh, PurchaseKind kind)
    {
        LoadPurchases();
        if (!WeaponAllowsAccessories(weapon))
            return;
        List<string> free = FreeMounts(weapon);
        List<CatalogItem> choices = new List<CatalogItem>();
        foreach (WeaponAccessoryInfo info in _accessories)
        {
            if (!AccessoryFits(free, info) || !AccessoryAllowed(weapon, info))
                continue;
            choices.Add(new CatalogItem { Id = info.Id, Name = info.Name });
        }
        choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
        if (choices.Count == 0)
        {
            await WeaponNotice("No accessories fit this weapon.");
            return;
        }
        CatalogItem picked = await AskCatalog("Weapon Accessory", choices);
        if (picked == null)
            return;
        WeaponAccessoryInfo selected = null;
        foreach (WeaponAccessoryInfo info in _accessories)
        {
            if (info.Id == picked.Id)
            {
                selected = info;
                break;
            }
        }
        if (selected == null)
            return;
        string mount = string.Empty;
        if (selected.Mount.Length > 0)
        {
            mount = await ChooseMount("Mount", selected.Mount, free);
            if (mount == null)
                return;
            if (mount != "None")
                RemoveMount(free, mount);
        }
        string extra = string.Empty;
        if (selected.ExtraMount.Length > 0)
        {
            extra = await ChooseMount("Extra Mount", selected.ExtraMount, free);
            if (extra == null)
                return;
        }
        int rating = 0;
        if (selected.MaxRating > 0)
        {
            decimal? pickedRating = await AskNumber("Rating", selected.Name, 1, selected.MaxRating, 1, true);
            if (!pickedRating.HasValue)
                return;
            rating = (int)pickedRating.Value;
        }
        string costText = selected.Cost;
        if (costText.StartsWith("Variable(", StringComparison.Ordinal) && costText.EndsWith(")"))
        {
            string span = costText.Substring("Variable(".Length, costText.Length - "Variable(".Length - 1);
            int hyphen = span.IndexOf('-');
            decimal minimum = 0;
            decimal maximum = 1000000;
            if (hyphen >= 0)
            {
                minimum = DecimalOf(span.Substring(0, hyphen));
                maximum = DecimalOf(span.Substring(hyphen + 1));
            }
            else
                minimum = DecimalOf(span);
            if (maximum > 1000000)
                maximum = 1000000;
            decimal? pickedCost = await AskNumber("Cost", selected.Name, minimum, maximum, minimum, false);
            if (!pickedCost.HasValue)
                return;
            costText = PointText(pickedCost.Value);
        }
        CharacterNode added = character.AddWeaponAccessory(weapon, selected.Id, selected.Name, mount, extra, selected.AddMount, selected.Rc, selected.MaxRating.ToString(System.Globalization.CultureInfo.InvariantCulture), rating, selected.Conceal, selected.Avail, costText, selected.Accuracy, selected.Source, selected.Page);
        if (added == null)
            return;
        if (selected.AmmoBonus.Length > 0)
            added.SetField("ammobonus", selected.AmmoBonus);
        if (selected.AmmoReplace.Length > 0)
            added.SetField("ammoreplace", selected.AmmoReplace);
        if (selected.ModifyAmmo.Length > 0)
            added.SetField("modifyammocapacity", selected.ModifyAmmo);
        SpendNuyen(character, -AccessoryPrice(weapon, added), refresh);
        BindPurchases(list, character, kind);
    }

    private async Task<string> ChooseMount(string title, string options, List<string> free)
    {
        List<string> available = new List<string>();
        foreach (string option in SplitMounts(options))
        {
            if (free.Contains(option) && !available.Contains(option))
                available.Add(option);
        }
        if (!available.Contains("None") && free.Contains("None"))
            available.Add("None");
        if (available.Count == 0)
            return null;
        if (available.Count == 1)
            return available[0];
        List<CatalogItem> choices = new List<CatalogItem>();
        foreach (string option in available)
            choices.Add(new CatalogItem { Name = option });
        CatalogItem picked = await AskCatalog(title, choices);
        return picked == null ? null : picked.Name;
    }

    private async Task WeaponNotice(string message)
    {
        Window empty = new Window
        {
            Title = "Weapon Accessory",
            Width = 360,
            Height = 140,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        Button close = new Button { Content = "OK", MinWidth = 72, HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, __) => empty.Close();
        StackPanel notice = new StackPanel { Margin = new Thickness(12), Spacing = 12 };
        notice.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
        notice.Children.Add(close);
        empty.Content = notice;
        await empty.ShowDialog(this);
    }

    private static bool WeaponAllowsAccessories(CharacterNode weapon)
    {
        string flag = weapon.Field("allowaccessory");
        if (flag == "False")
            return false;
        if (flag == "True")
            return true;
        PurchaseItem catalog = WeaponCatalogItem(weapon);
        return catalog == null || catalog.AllowAccessory;
    }

    private static PurchaseItem WeaponCatalogItem(CharacterNode weapon)
    {
        string id = weapon.Field("sourceid");
        if (id.Length == 0 || _weapons == null)
            return null;
        foreach (PurchaseItem item in _weapons)
        {
            if (item.Id == id)
                return item;
        }
        return null;
    }

    private static string WeaponSlotText(CharacterNode weapon)
    {
        string slots = weapon.Field("weaponslots");
        if (slots.Length > 0)
            return slots;
        PurchaseItem catalog = WeaponCatalogItem(weapon);
        if (catalog == null || catalog.Slots.Length == 0)
            return string.Empty;
        weapon.SetField("weaponslots", catalog.Slots);
        if (weapon.Field("doubledcostweaponslots").Length == 0 && catalog.DoubleSlots.Length > 0)
            weapon.SetField("doubledcostweaponslots", catalog.DoubleSlots);
        return catalog.Slots;
    }

    private static string DoubledSlots(CharacterNode weapon)
    {
        string slots = weapon.Field("doubledcostweaponslots");
        if (slots.Length > 0)
            return slots;
        PurchaseItem catalog = WeaponCatalogItem(weapon);
        return catalog == null ? string.Empty : catalog.DoubleSlots;
    }

    private static List<string> FreeMounts(CharacterNode weapon)
    {
        string slots = WeaponSlotText(weapon);
        bool anyAdd = false;
        foreach (CharacterNode accessory in weapon.Children("accessories", "accessory"))
        {
            if (accessory.Field("equipped") == "False")
                continue;
            if (accessory.Field("addmount").Length > 0)
                anyAdd = true;
        }
        if (slots.Length == 0 && !anyAdd)
            return new List<string> { "None" };
        Dictionary<string, int> counts = new Dictionary<string, int>();
        foreach (string mount in SplitMounts(slots))
            AddCount(counts, mount);
        foreach (CharacterNode accessory in weapon.Children("accessories", "accessory"))
        {
            if (accessory.Field("equipped") == "False")
                continue;
            foreach (string mount in SplitMounts(accessory.Field("addmount")))
                AddCount(counts, mount);
            TakeCount(counts, accessory.Field("mount"));
            TakeCount(counts, accessory.Field("extramount"));
        }
        foreach (CharacterNode underbarrel in weapon.Children("underbarrel", "weapon"))
        {
            if (underbarrel.Field("equipped") == "False")
                continue;
            TakeCount(counts, underbarrel.Field("mount"));
            TakeCount(counts, underbarrel.Field("extramount"));
        }
        List<string> free = new List<string>();
        foreach (KeyValuePair<string, int> pair in counts)
        {
            for (int i = 0; i < pair.Value; i++)
                free.Add(pair.Key);
        }
        if (!counts.ContainsKey("Internal"))
            free.Add("Internal");
        if (!counts.ContainsKey("None"))
            free.Add("None");
        return free;
    }

    private static void AddCount(Dictionary<string, int> counts, string mount)
    {
        if (mount.Length == 0)
            return;
        if (counts.TryGetValue(mount, out int count))
            counts[mount] = count + 1;
        else
            counts[mount] = 1;
    }

    private static void TakeCount(Dictionary<string, int> counts, string mount)
    {
        if (mount.Length == 0)
            return;
        if (counts.TryGetValue(mount, out int count) && count > 0)
            counts[mount] = count - 1;
    }

    private static List<string> SplitMounts(string text)
    {
        List<string> mounts = new List<string>();
        if (text == null || text.Length == 0)
            return mounts;
        foreach (string part in text.Split('/'))
        {
            string value = part.Trim();
            if (value.Length > 0)
                mounts.Add(value);
        }
        return mounts;
    }

    private static void RemoveMount(List<string> mounts, string mount)
    {
        for (int i = 0; i < mounts.Count; i++)
        {
            if (mounts[i] == mount)
            {
                mounts.RemoveAt(i);
                return;
            }
        }
    }

    private static bool AccessoryFits(List<string> free, WeaponAccessoryInfo info)
    {
        bool mountOk = info.Mount.Length == 0;
        bool extraOk = info.ExtraMount.Length == 0;
        if (mountOk && extraOk)
            return true;
        List<string> mounts = SplitMounts(info.Mount);
        List<string> extras = SplitMounts(info.ExtraMount);
        List<string> left = new List<string>(free);
        if (!mountOk && !extraOk && !SameMounts(mounts, extras))
        {
            for (int i = left.Count - 1; i >= 0 && (!mountOk || !extraOk); i--)
            {
                string slot = left[i];
                if (!mountOk && mounts.Contains(slot) && !extras.Contains(slot))
                {
                    mountOk = true;
                    left.RemoveAt(i);
                }
                else if (!extraOk && extras.Contains(slot) && !mounts.Contains(slot))
                {
                    extraOk = true;
                    left.RemoveAt(i);
                }
            }
        }
        for (int i = 0; i < left.Count && (!mountOk || !extraOk); i++)
        {
            string slot = left[i];
            if (!mountOk && mounts.Contains(slot))
            {
                mountOk = true;
                left.RemoveAt(i);
                i--;
            }
            else if (!extraOk && extras.Contains(slot))
            {
                extraOk = true;
                left.RemoveAt(i);
                i--;
            }
        }
        return mountOk && extraOk;
    }

    private static bool SameMounts(List<string> left, List<string> right)
    {
        foreach (string mount in left)
        {
            if (!right.Contains(mount))
                return false;
        }
        foreach (string mount in right)
        {
            if (!left.Contains(mount))
                return false;
        }
        return true;
    }

    private static bool AccessoryAllowed(CharacterNode weapon, WeaponAccessoryInfo info)
    {
        if (info.Forbidden != null)
        {
            foreach (XElement child in info.Forbidden.Elements())
            {
                if (RuleMet(weapon, child))
                    return false;
            }
        }
        if (info.Required != null)
        {
            foreach (XElement child in info.Required.Elements())
            {
                if (!RuleMet(weapon, child))
                    return false;
            }
        }
        return true;
    }

    private static bool RuleMet(CharacterNode weapon, XElement node)
    {
        string name = node.Name.LocalName;
        bool met;
        if (name == "OR" || name == "or" || name == "oneof")
        {
            met = false;
            bool any = false;
            foreach (XElement child in node.Elements())
            {
                any = true;
                if (RuleMet(weapon, child))
                {
                    met = true;
                    break;
                }
            }
            if (!any)
                met = true;
        }
        else if (name == "AND" || name == "and" || name == "allof" || name == "required" || name == "forbidden" || name == "weapondetails" || name == "group" || name == "accessorymounts")
        {
            met = true;
            foreach (XElement child in node.Elements())
            {
                if (!RuleMet(weapon, child))
                {
                    met = false;
                    break;
                }
            }
        }
        else if (name == "accessory")
        {
            met = false;
            string expected = node.Value.Trim();
            foreach (CharacterNode owned in weapon.Children("accessories", "accessory"))
            {
                if (owned.Field("name") == expected)
                {
                    met = true;
                    break;
                }
            }
        }
        else if (name == "mount")
        {
            met = false;
            string expected = node.Value.Trim();
            foreach (string slot in SplitMounts(WeaponSlotText(weapon)))
            {
                if (slot == expected)
                {
                    met = true;
                    break;
                }
            }
        }
        else
        {
            string field = WeaponRuleField(weapon, name);
            if (field == null)
                return false;
            string operation = node.Attribute("operation")?.Value ?? "equals";
            string expected = node.Value == null ? string.Empty : node.Value.Trim();
            if (operation == "exists")
                met = field.Length > 0;
            else if (operation == "contains")
                met = field.IndexOf(expected, StringComparison.OrdinalIgnoreCase) >= 0;
            else if (operation == "doesnotcontain")
                met = field.IndexOf(expected, StringComparison.OrdinalIgnoreCase) < 0;
            else if (operation == "lessthanequals" || operation == "greaterthanequals" || operation == "lessthan" || operation == "greaterthan")
            {
                if (field.Length == 0)
                    met = false;
                else if (operation == "lessthanequals")
                    met = DecimalOf(field) <= DecimalOf(expected);
                else if (operation == "greaterthanequals")
                    met = DecimalOf(field) >= DecimalOf(expected);
                else if (operation == "lessthan")
                    met = DecimalOf(field) < DecimalOf(expected);
                else
                    met = DecimalOf(field) > DecimalOf(expected);
            }
            else
                met = string.Equals(field, expected, StringComparison.OrdinalIgnoreCase);
        }
        if (node.Attribute("NOT") != null)
            met = !met;
        return met;
    }

    private static string WeaponRuleField(CharacterNode weapon, string name)
    {
        if (name == "id")
            return weapon.Field("sourceid");
        if (name == "weapontype")
            name = "type";
        if (name != "category" && name != "name" && name != "ammo" && name != "ammocategory" && name != "spec" && name != "spec2" && name != "conceal" && name != "type" && name != "mode" && name != "damage" && name != "useskill" && name != "accuracy" && name != "reach")
            return null;
        string saved = weapon.Field(name);
        if (saved.Length > 0)
            return saved;
        PurchaseItem catalog = WeaponCatalogItem(weapon);
        if (catalog == null)
            return string.Empty;
        if (name == "category")
            return catalog.Category;
        if (name == "name")
            return catalog.Name;
        if (name == "ammo")
            return catalog.Ammo;
        if (name == "ammocategory")
            return catalog.AmmoCategory;
        if (name == "spec")
            return catalog.Spec;
        if (name == "spec2")
            return catalog.Spec2;
        if (name == "conceal")
            return catalog.Conceal;
        if (name == "type")
            return catalog.Type;
        if (name == "mode")
            return catalog.Mode;
        if (name == "damage")
            return catalog.Damage;
        if (name == "useskill")
            return catalog.UseSkill;
        if (name == "accuracy")
            return catalog.Accuracy;
        return catalog.Reach;
    }

    private static decimal WeaponAccessoryRefund(CharacterNode weapon)
    {
        decimal total = 0;
        foreach (CharacterNode accessory in weapon.Children("accessories", "accessory"))
        {
            if (accessory.Field("included") == "True")
                continue;
            total += AccessoryPrice(weapon, accessory);
        }
        return total;
    }

    private static decimal AccessoryPrice(CharacterNode weapon, CharacterNode accessory)
    {
        if (accessory.Field("included") == "True")
            return 0;
        decimal cost = CyberwareFormula(accessory.Field("cost"), (int)DecimalOf(accessory.Field("rating")));
        string mount = accessory.Field("mount");
        string extra = accessory.Field("extramount");
        bool both = mount.Length > 0 && extra.Length > 0;
        bool found = false;
        foreach (string slot in SplitMounts(DoubledSlots(weapon)))
        {
            if (slot != mount && slot != extra)
                continue;
            cost *= 2;
            if (!both || found)
                break;
            found = true;
        }
        return cost;
    }

    private static void LoadVehicleMods(XElement root)
    {
        if (_vehicleMods == null)
            _vehicleMods = new List<VehicleModInfo>();
        XElement mods = root.Element("mods");
        if (mods == null)
            return;
        foreach (XElement node in mods.Elements("mod"))
        {
            if (node.Element("hide") != null)
                continue;
            string name = node.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            _vehicleMods.Add(new VehicleModInfo
            {
                Id = node.Element("id")?.Value ?? string.Empty,
                Name = name,
                Category = node.Element("category")?.Value ?? string.Empty,
                Slots = node.Element("slots")?.Value ?? "0",
                Capacity = node.Element("capacity")?.Value ?? string.Empty,
                Cost = node.Element("cost")?.Value ?? "0",
                Avail = node.Element("avail")?.Value ?? string.Empty,
                Source = node.Element("source")?.Value ?? string.Empty,
                Page = node.Element("page")?.Value ?? string.Empty,
                RatingText = node.Element("rating")?.Value ?? string.Empty,
                MinRating = node.Element("minrating")?.Value ?? string.Empty,
                Limit = node.Element("limit")?.Value ?? string.Empty,
                ConditionMonitor = node.Element("conditionmonitor")?.Value ?? string.Empty,
                Subsystems = JoinElements(node.Element("subsystems"), "subsystem"),
                WeaponMountCategories = node.Element("weaponmountcategories")?.Value ?? string.Empty,
                AmmoBonus = node.Element("ammobonus")?.Value ?? string.Empty,
                AmmoReplace = node.Element("ammoreplace")?.Value ?? string.Empty,
                Downgrade = node.Element("downgrade") != null,
                Required = node.Element("required"),
                Forbidden = node.Element("forbidden")
            });
        }
    }

    private static string JoinElements(XElement parent, string childName)
    {
        if (parent == null)
            return string.Empty;
        StringBuilder text = new StringBuilder();
        foreach (XElement child in parent.Elements(childName))
        {
            if (child.Value.Length == 0)
                continue;
            if (text.Length > 0)
                text.Append(',');
            text.Append(child.Value);
        }
        return text.ToString();
    }

    private static Control VehicleModLine(CharacterFile character, CharacterNode vehicle, CharacterNode mod, ListBox list, Action refresh)
    {
        bool included = mod.Field("included") == "True";
        string label = VehicleModLabel(mod);
        if (included)
            return new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(16, 2, 0, 0) };
        Grid row = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,72"), Margin = new Thickness(16, 2, 0, 0) };
        AddCell(row, new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 0);
        Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
        CharacterNode captured = mod;
        remove.Click += (_, __) =>
        {
            decimal nuyen = VehicleModPrice(vehicle, captured);
            if (captured.Element.Parent != null)
                captured.Element.Remove();
            SpendNuyen(character, nuyen, refresh);
            BindPurchases(list, character, PurchaseKind.Vehicle);
        };
        AddCell(row, remove, 1);
        return row;
    }

    private static string VehicleModLabel(CharacterNode mod)
    {
        string name = mod.Field("name");
        int rating = (int)DecimalOf(mod.Field("rating"));
        if (rating > 0)
            name += " " + rating.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return name;
    }

    private static string VehicleExtraText(CharacterNode vehicle)
    {
        StringBuilder text = new StringBuilder();
        foreach (CharacterNode weapon in vehicle.Children("weapons", "weapon"))
            AppendChild(text, weapon.Field("name"));
        return text.ToString();
    }

    private Control VehicleGearLine(CharacterFile character, CharacterNode gear, ListBox list, Action refresh)
    {
        bool included = gear.Field("included") == "True";
        StackPanel body = new StackPanel { Margin = new Thickness(16, 2, 0, 0) };
        Grid head = new Grid { ColumnDefinitions = ColumnDefinitions.Parse(included ? "*,Auto" : "*,Auto,72") };
        AddCell(head, new TextBlock { Text = GearText(gear), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 0);
        Button plugin = new Button { Content = "Plugin", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        CharacterNode capturedGear = gear;
        plugin.Click += async (_, __) => await PickVehiclePlugin(character, capturedGear, list, refresh);
        AddCell(head, plugin, 1);
        if (!included)
        {
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            CharacterNode captured = gear;
            remove.Click += (_, __) =>
            {
                decimal nuyen = CreationGear(captured);
                RemoveGearWeapons(captured);
                if (captured.Element.Parent != null)
                    captured.Element.Remove();
                SpendNuyen(character, nuyen, refresh);
                BindPurchases(list, character, PurchaseKind.Vehicle);
            };
            AddCell(head, remove, 2);
        }
        body.Children.Add(head);
        foreach (CharacterNode child in gear.Children("children", "gear"))
            body.Children.Add(VehicleGearLine(character, child, list, refresh));
        return body;
    }

    private async Task PickVehicleGear(CharacterFile character, CharacterNode vehicle, ListBox list, Action refresh)
    {
        GearChoice choice = await AskGear();
        if (choice == null)
            return;
        GearInfo selected = choice.Item;
        CharacterNode existing = MatchingAmmo(vehicle, "gears", "gear", selected, choice.Extra, choice.Rating, choice.Cost);
        if (existing != null)
        {
            decimal before = GearNuyen(existing);
            decimal qty = DecimalOf(existing.Field("qty"));
            if (qty == 0)
                qty = 1;
            existing.SetField("qty", PointText(qty + choice.Quantity));
            SpendNuyen(character, before - GearNuyen(existing), refresh);
            BindPurchases(list, character, PurchaseKind.Vehicle);
            return;
        }
        decimal costFor = selected.CostFor <= 0 ? 1 : selected.CostFor;
        CharacterNode added = character.AddVehicleGear(vehicle, selected.Id, selected.Name, selected.Category, choice.Rating, selected.MinRating, selected.MaxRating, choice.Quantity, costFor, choice.Cost, selected.Capacity, selected.ArmorCapacity, selected.Avail, selected.Weight, choice.Extra, selected.Source, selected.Page, selected.AmmoFor);
        if (added == null)
            return;
        AddGearWeapons(character, vehicle, added, selected, choice.Rating);
        SpendNuyen(character, -CreationGear(added), refresh);
        BindPurchases(list, character, PurchaseKind.Vehicle);
    }

    private static CharacterNode MatchingAmmo(CharacterNode parent, string container, string item, GearInfo selected, string extra, int rating, string cost)
    {
        if (selected.Category != "Ammunition" && selected.AmmoFor.Length == 0)
            return null;
        foreach (CharacterNode gear in parent.Children(container, item))
        {
            if (gear.Field("included") == "True")
                continue;
            if (gear.Field("category") != "Ammunition" && gear.Field("ammoforweapontype").Length == 0)
                continue;
            if (gear.Field("sourceid") != selected.Id || gear.Field("extra") != extra || gear.Field("cost") != cost)
                continue;
            if ((int)DecimalOf(gear.Field("rating")) != rating)
                continue;
            return gear;
        }
        return null;
    }

    private async Task PickVehiclePlugin(CharacterFile character, CharacterNode parent, ListBox list, Action refresh)
    {
        LoadGear();
        GearInfo parentInfo = GearCatalog(parent);
        string capacity = GearCapacityText(parent);
        decimal remaining = GearCapacityRoom(parent) - GearCapacityUsed(parent);
        bool bracketsOnly = capacity.IndexOf('[') < 0 || capacity.IndexOf("/[", StringComparison.Ordinal) >= 0;
        List<CatalogItem> choices = new List<CatalogItem>();
        foreach (GearInfo info in _gear)
        {
            if (!PluginCategoryAllowed(parentInfo, info) || !PluginShapeAllowed(bracketsOnly, info))
                continue;
            int sample = Count(info.MinRating);
            if (sample <= 0 && Count(info.MaxRating) > 0)
                sample = 1;
            if (PluginQuantityCap(info, sample, remaining) < 1)
                continue;
            choices.Add(new CatalogItem { Id = info.Id, Name = info.Name, Source = info.Source, Page = info.Page });
        }
        choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
        if (choices.Count == 0)
        {
            await VehicleNotice("No plugins fit this gear.", "Plugin");
            return;
        }
        CatalogItem chosen = await AskCatalog("Plugin", choices);
        if (chosen == null)
            return;
        GearInfo selected = null;
        foreach (GearInfo info in _gear)
        {
            if (info.Id == chosen.Id)
            {
                selected = info;
                break;
            }
        }
        if (selected == null)
            return;
        GearChoice choice = await FinishGearChoice(selected, rating => PluginQuantityCap(selected, rating, remaining));
        if (choice == null)
            return;
        CharacterNode existing = MatchingAmmo(parent, "children", "gear", selected, choice.Extra, choice.Rating, choice.Cost);
        if (existing != null)
        {
            decimal before = GearNuyen(existing);
            decimal qty = DecimalOf(existing.Field("qty"));
            if (qty == 0)
                qty = 1;
            existing.SetField("qty", PointText(qty + choice.Quantity));
            SpendNuyen(character, before - GearNuyen(existing), refresh);
            BindPurchases(list, character, PurchaseKind.Vehicle);
            return;
        }
        decimal costFor = selected.CostFor <= 0 ? 1 : selected.CostFor;
        CharacterNode added = character.AddGearChild(parent, selected.Id, selected.Name, selected.Category, choice.Rating, selected.MinRating, selected.MaxRating, choice.Quantity, costFor, choice.Cost, selected.Capacity, selected.ArmorCapacity, selected.Avail, selected.Weight, choice.Extra, selected.Source, selected.Page, selected.AmmoFor);
        if (added == null)
            return;
        CharacterNode vehicle = GearVehicle(added);
        if (vehicle != null)
            AddGearWeapons(character, vehicle, added, selected, choice.Rating);
        SpendNuyen(character, -CreationGear(added), refresh);
        BindPurchases(list, character, PurchaseKind.Vehicle);
    }

    private static void AddGearWeapons(CharacterFile character, CharacterNode vehicle, CharacterNode gear, GearInfo info, int gearRating)
    {
        if (info.Weapons.Count == 0)
            return;
        LoadPurchases();
        string parentId = gear.Field("guid");
        foreach (GearWeaponGrant grant in info.Weapons)
        {
            PurchaseItem weapon = WeaponByName(grant.Name);
            if (weapon == null)
                continue;
            character.AddVehicleWeapon(vehicle, parentId, weapon.Id, weapon.Name, weapon.Category, weapon.Type, weapon.Damage, weapon.Ap, weapon.Mode, weapon.Ammo, weapon.Accuracy, weapon.Reach, weapon.Avail, GearWeaponRating(grant.Rating, gearRating), weapon.MaxRating, string.Empty, weapon.Source, weapon.Page);
        }
    }

    private static int GearWeaponRating(string text, int gearRating)
    {
        if (text == null || text.Length == 0)
            return 0;
        string rating = gearRating.ToString(System.Globalization.CultureInfo.InvariantCulture);
        text = text.Replace("{Rating}", rating).Replace("Rating", rating);
        return (int)CyberwareFormula(text, gearRating);
    }

    private static PurchaseItem WeaponByName(string name)
    {
        if (_weapons == null)
            return null;
        foreach (PurchaseItem weapon in _weapons)
        {
            if (weapon.Name == name || weapon.Id == name)
                return weapon;
        }
        return null;
    }

    private static void RemoveGearWeapons(CharacterNode gear)
    {
        CharacterNode vehicle = GearVehicle(gear);
        if (vehicle == null)
            return;
        List<string> ids = new List<string>();
        CollectGearIds(gear, ids);
        List<XElement> drop = new List<XElement>();
        foreach (CharacterNode weapon in vehicle.Children("weapons", "weapon"))
        {
            if (ids.Contains(weapon.Field("parentid")) && weapon.Element != null)
                drop.Add(weapon.Element);
        }
        foreach (XElement element in drop)
            element.Remove();
    }

    private static void CollectGearIds(CharacterNode gear, List<string> ids)
    {
        string id = gear.Field("guid");
        if (id.Length > 0 && !ids.Contains(id))
            ids.Add(id);
        foreach (CharacterNode child in gear.Children("children", "gear"))
            CollectGearIds(child, ids);
    }

    private static CharacterNode GearVehicle(CharacterNode gear)
    {
        XElement node = gear.Element;
        while (node != null && node.Name.LocalName != "vehicle")
            node = node.Parent;
        return node == null ? null : new CharacterNode(node);
    }

    private static bool PluginCategoryAllowed(GearInfo parent, GearInfo child)
    {
        if (parent == null || parent.Addons.Length == 0)
            return true;
        foreach (string part in parent.Addons.Split(','))
        {
            if (part == child.Category)
                return true;
        }
        return false;
    }

    private static bool PluginShapeAllowed(bool bracketsOnly, GearInfo child)
    {
        if (!bracketsOnly || child.Category == "Custom")
            return true;
        return child.Capacity.IndexOf('[') >= 0;
    }

    private static decimal PluginQuantityCap(GearInfo info, int rating, decimal remaining)
    {
        decimal each = PluginCapacityCost(info.Capacity, rating);
        if (each <= 0)
            return 10000;
        if (remaining < each)
            return 0;
        return decimal.Floor(remaining / each);
    }

    private static decimal PluginCapacityCost(string capacity, int rating)
    {
        if (capacity == null || capacity.Length == 0)
            return 0;
        int slash = capacity.IndexOf("/[", StringComparison.Ordinal);
        string text = slash >= 0 ? capacity.Substring(slash + 1) : capacity;
        if (!text.StartsWith("[", StringComparison.Ordinal))
            return 0;
        int end = text.LastIndexOf(']');
        if (end <= 1)
            return 0;
        string inner = text.Substring(1, end - 1);
        if (inner == "*")
            return 0;
        return CyberwareFormula(inner, rating);
    }

    private static decimal GearCapacityRoom(CharacterNode gear)
    {
        string capacity = GearCapacityText(gear);
        int rating = (int)DecimalOf(gear.Field("rating"));
        int slash = capacity.IndexOf("/[", StringComparison.Ordinal);
        if (slash < 0 && capacity.IndexOf('[') >= 0)
            return 0;
        string text = slash >= 0 ? capacity.Substring(0, slash) : capacity;
        if (text.StartsWith("[", StringComparison.Ordinal) && text.EndsWith("]", StringComparison.Ordinal) && text.Length >= 2)
            text = text.Substring(1, text.Length - 2);
        return CyberwareFormula(text, rating);
    }

    private static decimal GearCapacityUsed(CharacterNode gear)
    {
        decimal used = 0;
        foreach (CharacterNode child in gear.Children("children", "gear"))
        {
            decimal qty = DecimalOf(child.Field("qty"));
            if (qty == 0)
                qty = 1;
            string capacity = child.Field("capacity");
            if (capacity.Length == 0)
            {
                GearInfo info = GearCatalog(child);
                if (info != null)
                    capacity = info.Capacity;
            }
            used += PluginCapacityCost(capacity, (int)DecimalOf(child.Field("rating"))) * qty;
        }
        return used;
    }

    private static string GearCapacityText(CharacterNode gear)
    {
        if (gear.Element != null && gear.Element.Element("capacity") != null)
            return gear.Field("capacity");
        GearInfo info = GearCatalog(gear);
        return info == null ? string.Empty : info.Capacity;
    }

    private static GearInfo GearCatalog(CharacterNode gear)
    {
        string id = gear.Field("sourceid");
        if (id.Length == 0 || _gear == null)
            return null;
        foreach (GearInfo info in _gear)
        {
            if (info.Id == id)
                return info;
        }
        return null;
    }

    private static void LoadWeaponMounts(XElement root)
    {
        if (_weaponMounts == null)
            _weaponMounts = new List<WeaponMountPart>();
        XElement mounts = root.Element("weaponmounts");
        if (mounts == null)
            return;
        foreach (XElement node in mounts.Elements("weaponmount"))
        {
            if (node.Element("hide") != null)
                continue;
            string name = node.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            XElement required = node.Element("required");
            XElement forbidden = node.Element("forbidden");
            _weaponMounts.Add(new WeaponMountPart
            {
                Id = node.Element("id")?.Value ?? string.Empty,
                Name = name,
                Category = node.Element("category")?.Value ?? string.Empty,
                Slots = node.Element("slots")?.Value ?? "0",
                Cost = node.Element("cost")?.Value ?? "0",
                Avail = node.Element("avail")?.Value ?? string.Empty,
                Source = node.Element("source")?.Value ?? string.Empty,
                Page = node.Element("page")?.Value ?? string.Empty,
                WeaponCategories = node.Element("weaponcategories")?.Value ?? string.Empty,
                WeaponFilter = node.Element("weaponfilter")?.Value ?? string.Empty,
                OptionalDrone = node.Element("optionaldrone") != null,
                RequiredVehicle = required?.Element("vehicledetails"),
                ForbiddenVehicle = forbidden?.Element("vehicledetails"),
                RequiredDetails = required?.Element("weaponmountdetails"),
                ForbiddenDetails = forbidden?.Element("weaponmountdetails")
            });
        }
    }

    private static void LoadWeaponMountMods(XElement root)
    {
        if (_weaponMountMods == null)
            _weaponMountMods = new List<WeaponMountModInfo>();
        XElement mods = root.Element("weaponmountmods");
        if (mods == null)
            return;
        foreach (XElement node in mods.Elements("mod"))
        {
            if (node.Element("hide") != null)
                continue;
            string name = node.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            _weaponMountMods.Add(new WeaponMountModInfo
            {
                Id = node.Element("id")?.Value ?? string.Empty,
                Name = name,
                Category = node.Element("category")?.Value ?? string.Empty,
                Cost = node.Element("cost")?.Value ?? "0",
                Slots = node.Element("slots")?.Value ?? "0",
                Avail = node.Element("avail")?.Value ?? string.Empty,
                Source = node.Element("source")?.Value ?? string.Empty,
                Page = node.Element("page")?.Value ?? string.Empty,
                RatingText = node.Element("rating")?.Value ?? string.Empty,
                AmmoBonus = node.Element("ammobonus")?.Value ?? string.Empty,
                AmmoReplace = node.Element("ammoreplace")?.Value ?? string.Empty,
                AmmoBonusPercent = node.Element("ammobonuspercent")?.Value ?? string.Empty,
                OptionalDrone = node.Element("optionaldrone") != null,
                Required = node.Element("required"),
                Forbidden = node.Element("forbidden")
            });
        }
    }

    private Control WeaponMountLine(CharacterFile character, CharacterNode vehicle, CharacterNode mount, ListBox list, Action refresh)
    {
        bool included = mount.Field("included") == "True";
        StackPanel body = new StackPanel { Margin = new Thickness(16, 2, 0, 0) };
        Grid head = new Grid { ColumnDefinitions = ColumnDefinitions.Parse(included ? "*" : "*,72") };
        AddCell(head, new TextBlock { Text = WeaponMountLabel(mount), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 0);
        if (!included)
        {
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            CharacterNode capturedMount = mount;
            remove.Click += (_, __) =>
            {
                decimal nuyen = WeaponMountPrice(vehicle, capturedMount) + WeaponMountModRefund(vehicle, capturedMount) + MountWeaponRefund(capturedMount);
                if (capturedMount.Element.Parent != null)
                    capturedMount.Element.Remove();
                SpendNuyen(character, nuyen, refresh);
                BindPurchases(list, character, PurchaseKind.Vehicle);
            };
            AddCell(head, remove, 1);
        }
        body.Children.Add(head);
        foreach (CharacterNode mod in mount.Children("mods", "mod"))
            body.Children.Add(WeaponMountModLine(character, vehicle, mount, mod, list, refresh));
        foreach (CharacterNode weapon in mount.Children("weapons", "weapon"))
            body.Children.Add(MountWeaponLine(character, weapon, list, refresh));
        StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 4, 0, 0) };
        CharacterNode captured = mount;
        Button addMod = new Button { Content = "Mod", HorizontalAlignment = HorizontalAlignment.Left };
        addMod.Click += async (_, __) => await PickWeaponMountMod(character, vehicle, captured, list, refresh);
        Button addWeapon = new Button { Content = "Weapon", HorizontalAlignment = HorizontalAlignment.Left };
        addWeapon.Click += async (_, __) => await PickMountWeapon(character, captured, list, refresh);
        actions.Children.Add(addMod);
        actions.Children.Add(addWeapon);
        body.Children.Add(actions);
        return body;
    }

    private static Control WeaponMountModLine(CharacterFile character, CharacterNode vehicle, CharacterNode mount, CharacterNode mod, ListBox list, Action refresh)
    {
        bool included = mod.Field("included") == "True";
        string label = VehicleModLabel(mod);
        if (included)
            return new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(16, 2, 0, 0) };
        Grid row = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,72"), Margin = new Thickness(16, 2, 0, 0) };
        AddCell(row, new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 0);
        Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
        CharacterNode captured = mod;
        remove.Click += (_, __) =>
        {
            decimal nuyen = WeaponMountModPrice(vehicle, mount, captured);
            if (captured.Element.Parent != null)
                captured.Element.Remove();
            SpendNuyen(character, nuyen, refresh);
            BindPurchases(list, character, PurchaseKind.Vehicle);
        };
        AddCell(row, remove, 1);
        return row;
    }

    private Control MountWeaponLine(CharacterFile character, CharacterNode weapon, ListBox list, Action refresh)
    {
        bool included = weapon.Field("included") == "True";
        bool accessories = WeaponAllowsAccessories(weapon);
        StackPanel body = new StackPanel { Margin = new Thickness(16, 2, 0, 0) };
        Grid head = new Grid { ColumnDefinitions = ColumnDefinitions.Parse(included ? accessories ? "*,Auto" : "*" : accessories ? "*,Auto,72" : "*,72") };
        string weaponLabel = weapon.Field("name");
        string ammo = WeaponAmmoText(weapon);
        if (ammo.Length > 0)
            weaponLabel += "  " + ammo;
        AddCell(head, new TextBlock { Text = weaponLabel, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 0);
        int column = 1;
        if (accessories)
        {
            Button addAccessory = new Button { Content = "Accessory", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            CharacterNode capturedWeapon = weapon;
            addAccessory.Click += async (_, __) => await PickWeaponAccessory(character, capturedWeapon, list, refresh, PurchaseKind.Vehicle);
            AddCell(head, addAccessory, column);
            column++;
        }
        if (!included)
        {
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            CharacterNode captured = weapon;
            remove.Click += (_, __) =>
            {
                decimal nuyen = PurchasePrice(PurchaseKind.Weapon, captured) + WeaponAccessoryRefund(captured);
                if (captured.Element.Parent != null)
                    captured.Element.Remove();
                SpendNuyen(character, nuyen, refresh);
                BindPurchases(list, character, PurchaseKind.Vehicle);
            };
            AddCell(head, remove, column);
        }
        body.Children.Add(head);
        foreach (CharacterNode accessory in weapon.Children("accessories", "accessory"))
            body.Children.Add(AccessoryLine(character, weapon, accessory, list, refresh, PurchaseKind.Vehicle));
        return body;
    }

    private async Task PickMountWeapon(CharacterFile character, CharacterNode mount, ListBox list, Action refresh)
    {
        LoadPurchases();
        WeaponMountPart catalog = MountCatalog(mount);
        string categories = mount.Field("weaponmountcategories");
        if (categories.Length == 0 && catalog != null)
            categories = catalog.WeaponCategories;
        string filter = mount.Field("weaponfilter");
        if (filter.Length == 0 && catalog != null)
            filter = catalog.WeaponFilter;
        List<PurchaseItem> weapons = new List<PurchaseItem>();
        List<string> shown = new List<string>();
        foreach (PurchaseItem weapon in _weapons)
        {
            if (!MountCategoryAllows(categories, weapon.Category) || !MountWeaponFilter(weapon, filter))
                continue;
            weapons.Add(weapon);
            if (weapon.Category.Length > 0 && !shown.Contains(weapon.Category))
                shown.Add(weapon.Category);
        }
        if (weapons.Count == 0)
        {
            await VehicleNotice("No weapons fit this mount.", "Weapon");
            return;
        }
        PurchaseChoice choice = await AskPurchase("Weapon", weapons, shown, true, false, "Quantity", false);
        if (choice == null)
            return;
        PurchaseItem selected = choice.Item;
        CharacterNode added = character.AddMountedWeapon(mount, selected.Id, selected.Name, selected.Category, selected.Type, selected.Damage, selected.Ap, selected.Mode, selected.Ammo, selected.Accuracy, selected.Reach, selected.Avail, choice.Cost, choice.Rating, selected.MaxRating, choice.Extra, selected.Source, selected.Page);
        if (added == null)
            return;
        added.SetField("weaponslots", selected.Slots);
        added.SetField("doubledcostweaponslots", selected.DoubleSlots);
        added.SetField("allowaccessory", selected.AllowAccessory ? "True" : "False");
        SpendNuyen(character, -PurchasePrice(PurchaseKind.Weapon, added), refresh);
        BindPurchases(list, character, PurchaseKind.Vehicle);
    }

    private static WeaponMountPart MountCatalog(CharacterNode mount)
    {
        string id = mount.Field("sourceid");
        if (id.Length == 0 || _weaponMounts == null)
            return null;
        foreach (WeaponMountPart part in _weaponMounts)
        {
            if (part.Id == id)
                return part;
        }
        return null;
    }

    private static bool MountCategoryAllows(string list, string category)
    {
        if (list == null || list.Length == 0 || category == null || category.Length == 0)
            return false;
        foreach (string part in list.Split(','))
        {
            if (part.Trim() == category)
                return true;
        }
        return false;
    }

    private static bool MountWeaponFilter(PurchaseItem weapon, string filter)
    {
        if (filter == null || filter.Trim().Length == 0)
            return true;
        int index = 0;
        bool value = MountFilterOr(filter, weapon, ref index);
        MountFilterSkip(filter, ref index);
        return index >= filter.Length && value;
    }

    private static bool MountFilterOr(string text, PurchaseItem weapon, ref int index)
    {
        bool value = MountFilterAnd(text, weapon, ref index);
        while (MountFilterWord(text, ref index, "or"))
            value = value || MountFilterAnd(text, weapon, ref index);
        return value;
    }

    private static bool MountFilterAnd(string text, PurchaseItem weapon, ref int index)
    {
        bool value = MountFilterPrimary(text, weapon, ref index);
        while (MountFilterWord(text, ref index, "and"))
            value = value && MountFilterPrimary(text, weapon, ref index);
        return value;
    }

    private static bool MountFilterPrimary(string text, PurchaseItem weapon, ref int index)
    {
        MountFilterSkip(text, ref index);
        if (index < text.Length && text[index] == '(')
        {
            index++;
            bool value = MountFilterOr(text, weapon, ref index);
            MountFilterSkip(text, ref index);
            if (index < text.Length && text[index] == ')')
                index++;
            return value;
        }
        return MountFilterCompare(text, weapon, ref index);
    }

    private static bool MountFilterCompare(string text, PurchaseItem weapon, ref int index)
    {
        MountFilterSkip(text, ref index);
        int start = index;
        while (index < text.Length && char.IsLetter(text[index]))
            index++;
        string field = text.Substring(start, index - start);
        MountFilterSkip(text, ref index);
        bool notEqual = false;
        if (index + 1 < text.Length && text[index] == '!' && text[index + 1] == '=')
        {
            notEqual = true;
            index += 2;
        }
        else if (index < text.Length && text[index] == '=')
            index++;
        else
        {
            index = text.Length;
            return false;
        }
        MountFilterSkip(text, ref index);
        string expected = string.Empty;
        if (index < text.Length && text[index] == '"')
        {
            index++;
            int quote = text.IndexOf('"', index);
            if (quote < 0)
                quote = text.Length;
            expected = text.Substring(index, quote - index);
            index = quote < text.Length ? quote + 1 : quote;
        }
        else
        {
            start = index;
            while (index < text.Length && !char.IsWhiteSpace(text[index]) && text[index] != ')')
                index++;
            expected = text.Substring(start, index - start);
        }
        string actual = field == "type" ? weapon.Type : field == "reach" ? weapon.Reach : string.Empty;
        bool same = actual == expected;
        return notEqual ? !same : same;
    }

    private static bool MountFilterWord(string text, ref int index, string word)
    {
        MountFilterSkip(text, ref index);
        if (index + word.Length > text.Length)
            return false;
        if (string.Compare(text, index, word, 0, word.Length, StringComparison.Ordinal) != 0)
            return false;
        int after = index + word.Length;
        if (after < text.Length && char.IsLetter(text[after]))
            return false;
        index = after;
        return true;
    }

    private static void MountFilterSkip(string text, ref int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
            index++;
    }

    private static decimal MountWeaponRefund(CharacterNode mount)
    {
        decimal total = 0;
        foreach (CharacterNode weapon in mount.Children("weapons", "weapon"))
        {
            if (weapon.Field("included") != "True")
                total += PurchasePrice(PurchaseKind.Weapon, weapon);
            total += WeaponAccessoryRefund(weapon);
        }
        return total;
    }

    private static string WeaponMountLabel(CharacterNode mount)
    {
        StringBuilder text = new StringBuilder(mount.Field("name"));
        foreach (CharacterNode option in mount.Children("weaponmountoptions", "weaponmountoption"))
        {
            string name = option.Field("name");
            if (name.Length == 0)
                continue;
            text.Append(text.Length == mount.Field("name").Length ? "  " : ", ");
            text.Append(name);
        }
        return text.ToString();
    }

    private async Task PickWeaponMount(CharacterFile character, CharacterNode vehicle, ListBox list, Action refresh)
    {
        LoadPurchases();
        bool drone = vehicle.Field("category").IndexOf("Drone", StringComparison.OrdinalIgnoreCase) >= 0;
        int remaining = VehicleSlotsRemaining(vehicle, "Weapons");
        List<WeaponMountPart> sizes = new List<WeaponMountPart>();
        foreach (WeaponMountPart size in _weaponMounts)
        {
            if (size.Category != "Size" || !WeaponMountSizeAllowed(vehicle, drone, size))
                continue;
            if (!WeaponMountComboFits(vehicle, drone, size, null, null, null, remaining))
                continue;
            sizes.Add(size);
        }
        sizes.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
        if (sizes.Count == 0)
        {
            await VehicleNotice("No mounts fit this vehicle.", "Weapon Mount");
            return;
        }
        Window dialog = new Window
        {
            Title = "Weapon Mount",
            Width = 420,
            Height = 280,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        ComboBox sizeBox = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        ComboBox visibilityBox = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        ComboBox flexibilityBox = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        ComboBox controlBox = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        List<WeaponMountPart> visibilities = new List<WeaponMountPart>();
        List<WeaponMountPart> flexibilities = new List<WeaponMountPart>();
        List<WeaponMountPart> controls = new List<WeaponMountPart>();
        bool filling = false;
        void Fill(ComboBox box, List<WeaponMountPart> target, List<WeaponMountPart> source)
        {
            target.Clear();
            target.AddRange(source);
            List<string> names = new List<string>();
            foreach (WeaponMountPart part in target)
                names.Add(part.Name);
            box.ItemsSource = names;
            if (names.Count > 0)
                box.SelectedIndex = 0;
        }
        void RefreshOptions()
        {
            if (sizeBox.SelectedIndex < 0 || sizeBox.SelectedIndex >= sizes.Count)
                return;
            WeaponMountPart size = sizes[sizeBox.SelectedIndex];
            filling = true;
            Fill(visibilityBox, visibilities, WeaponMountOptions(vehicle, drone, size, "Visibility", null, null, null, remaining));
            Fill(flexibilityBox, flexibilities, WeaponMountOptions(vehicle, drone, size, "Flexibility", visibilityBox.SelectedIndex < 0 || visibilities.Count == 0 ? null : visibilities[visibilityBox.SelectedIndex], null, null, remaining));
            WeaponMountPart visibility = visibilityBox.SelectedIndex < 0 || visibilityBox.SelectedIndex >= visibilities.Count ? null : visibilities[visibilityBox.SelectedIndex];
            WeaponMountPart flexibility = flexibilityBox.SelectedIndex < 0 || flexibilityBox.SelectedIndex >= flexibilities.Count ? null : flexibilities[flexibilityBox.SelectedIndex];
            Fill(controlBox, controls, WeaponMountOptions(vehicle, drone, size, "Control", visibility, flexibility, null, remaining));
            filling = false;
        }
        sizeBox.ItemsSource = sizes.ConvertAll(part => part.Name);
        sizeBox.SelectedIndex = 0;
        sizeBox.SelectionChanged += (_, __) =>
        {
            if (!filling)
                RefreshOptions();
        };
        visibilityBox.SelectionChanged += (_, __) =>
        {
            if (filling || sizeBox.SelectedIndex < 0)
                return;
            filling = true;
            WeaponMountPart size = sizes[sizeBox.SelectedIndex];
            WeaponMountPart visibility = visibilityBox.SelectedIndex < 0 || visibilityBox.SelectedIndex >= visibilities.Count ? null : visibilities[visibilityBox.SelectedIndex];
            Fill(flexibilityBox, flexibilities, WeaponMountOptions(vehicle, drone, size, "Flexibility", visibility, null, null, remaining));
            WeaponMountPart flexibility = flexibilityBox.SelectedIndex < 0 || flexibilityBox.SelectedIndex >= flexibilities.Count ? null : flexibilities[flexibilityBox.SelectedIndex];
            Fill(controlBox, controls, WeaponMountOptions(vehicle, drone, size, "Control", visibility, flexibility, null, remaining));
            filling = false;
        };
        flexibilityBox.SelectionChanged += (_, __) =>
        {
            if (filling || sizeBox.SelectedIndex < 0)
                return;
            filling = true;
            WeaponMountPart size = sizes[sizeBox.SelectedIndex];
            WeaponMountPart visibility = visibilityBox.SelectedIndex < 0 || visibilityBox.SelectedIndex >= visibilities.Count ? null : visibilities[visibilityBox.SelectedIndex];
            WeaponMountPart flexibility = flexibilityBox.SelectedIndex < 0 || flexibilityBox.SelectedIndex >= flexibilities.Count ? null : flexibilities[flexibilityBox.SelectedIndex];
            Fill(controlBox, controls, WeaponMountOptions(vehicle, drone, size, "Control", visibility, flexibility, null, remaining));
            filling = false;
        };
        RefreshOptions();
        Button add = new Button { Content = "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        Grid form = new Grid { RowDefinitions = RowDefinitions.Parse("Auto,Auto,Auto,Auto"), ColumnDefinitions = ColumnDefinitions.Parse("Auto,*"), Margin = new Thickness(12) };
        AddMountField(form, 0, "Size", sizeBox);
        AddMountField(form, 1, "Visibility", visibilityBox);
        AddMountField(form, 2, "Flexibility", flexibilityBox);
        AddMountField(form, 3, "Control", controlBox);
        DockPanel panel = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(buttons, Dock.Bottom);
        buttons.Margin = new Thickness(0, 12, 0, 0);
        panel.Children.Add(buttons);
        panel.Children.Add(form);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted)
            return;
        if (sizeBox.SelectedIndex < 0 || visibilityBox.SelectedIndex < 0 || flexibilityBox.SelectedIndex < 0 || controlBox.SelectedIndex < 0)
            return;
        WeaponMountPart chosenSize = sizes[sizeBox.SelectedIndex];
        WeaponMountPart chosenVisibility = visibilities[visibilityBox.SelectedIndex];
        WeaponMountPart chosenFlexibility = flexibilities[flexibilityBox.SelectedIndex];
        WeaponMountPart chosenControl = controls[controlBox.SelectedIndex];
        if (WeaponMountSlots(vehicle, chosenSize, chosenVisibility, chosenFlexibility, chosenControl) > remaining)
            return;
        CharacterNode added = character.AddWeaponMount(vehicle, chosenSize.Id, chosenSize.Name, chosenSize.Slots, chosenSize.Avail, chosenSize.Cost, chosenSize.Source, chosenSize.Page, chosenSize.WeaponCategories, chosenVisibility.Id, chosenVisibility.Name, chosenVisibility.Slots, chosenVisibility.Avail, chosenVisibility.Cost, chosenFlexibility.Id, chosenFlexibility.Name, chosenFlexibility.Slots, chosenFlexibility.Avail, chosenFlexibility.Cost, chosenControl.Id, chosenControl.Name, chosenControl.Slots, chosenControl.Avail, chosenControl.Cost);
        if (added == null)
            return;
        if (chosenSize.WeaponFilter.Length > 0)
            added.SetField("weaponfilter", chosenSize.WeaponFilter);
        SpendNuyen(character, -WeaponMountPrice(vehicle, added), refresh);
        BindPurchases(list, character, PurchaseKind.Vehicle);
    }

    private static void AddMountField(Grid form, int row, string label, Control field)
    {
        TextBlock caption = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 8) };
        field.Margin = new Thickness(0, 0, 0, 8);
        Grid.SetRow(caption, row);
        Grid.SetColumn(caption, 0);
        Grid.SetRow(field, row);
        Grid.SetColumn(field, 1);
        form.Children.Add(caption);
        form.Children.Add(field);
    }

    private static List<WeaponMountPart> WeaponMountOptions(CharacterNode vehicle, bool drone, WeaponMountPart size, string category, WeaponMountPart visibility, WeaponMountPart flexibility, WeaponMountPart control, int remaining)
    {
        List<WeaponMountPart> options = new List<WeaponMountPart>();
        foreach (WeaponMountPart part in _weaponMounts)
        {
            if (part.Category != category || !WeaponMountOptionAllowed(vehicle, drone, size, part))
                continue;
            WeaponMountPart nextVisibility = category == "Visibility" ? part : visibility;
            WeaponMountPart nextFlexibility = category == "Flexibility" ? part : flexibility;
            WeaponMountPart nextControl = category == "Control" ? part : control;
            if (!WeaponMountComboFits(vehicle, drone, size, nextVisibility, nextFlexibility, nextControl, remaining))
                continue;
            options.Add(part);
        }
        options.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
        return options;
    }

    private static bool WeaponMountComboFits(CharacterNode vehicle, bool drone, WeaponMountPart size, WeaponMountPart visibility, WeaponMountPart flexibility, WeaponMountPart control, int remaining)
    {
        List<WeaponMountPart> visibilities = visibility == null ? WeaponMountCategory(vehicle, drone, size, "Visibility") : new List<WeaponMountPart> { visibility };
        List<WeaponMountPart> flexibilities = flexibility == null ? WeaponMountCategory(vehicle, drone, size, "Flexibility") : new List<WeaponMountPart> { flexibility };
        List<WeaponMountPart> controls = control == null ? WeaponMountCategory(vehicle, drone, size, "Control") : new List<WeaponMountPart> { control };
        if (visibilities.Count == 0 || flexibilities.Count == 0 || controls.Count == 0)
            return false;
        foreach (WeaponMountPart vis in visibilities)
        {
            foreach (WeaponMountPart flex in flexibilities)
            {
                foreach (WeaponMountPart held in controls)
                {
                    if (WeaponMountSlots(vehicle, size, vis, flex, held) <= remaining)
                        return true;
                }
            }
        }
        return false;
    }

    private static List<WeaponMountPart> WeaponMountCategory(CharacterNode vehicle, bool drone, WeaponMountPart size, string category)
    {
        List<WeaponMountPart> options = new List<WeaponMountPart>();
        foreach (WeaponMountPart part in _weaponMounts)
        {
            if (part.Category == category && WeaponMountOptionAllowed(vehicle, drone, size, part))
                options.Add(part);
        }
        return options;
    }

    private static int WeaponMountSlots(CharacterNode vehicle, WeaponMountPart size, WeaponMountPart visibility, WeaponMountPart flexibility, WeaponMountPart control)
    {
        return WeaponMountPartSlots(vehicle, size) + WeaponMountPartSlots(vehicle, visibility) + WeaponMountPartSlots(vehicle, flexibility) + WeaponMountPartSlots(vehicle, control);
    }

    private static int WeaponMountPartSlots(CharacterNode vehicle, WeaponMountPart part)
    {
        if (part == null)
            return 0;
        return VehicleModSlotCost(part.Slots, 0, vehicle);
    }

    private static bool WeaponMountSizeAllowed(CharacterNode vehicle, bool drone, WeaponMountPart size)
    {
        if (!drone && size.OptionalDrone)
            return false;
        if (size.ForbiddenVehicle != null && size.ForbiddenVehicle.HasElements && VehicleRuleMet(vehicle, size.ForbiddenVehicle))
            return false;
        if (size.RequiredVehicle != null && size.RequiredVehicle.HasElements && !VehicleRuleMet(vehicle, size.RequiredVehicle))
            return false;
        return true;
    }

    private static bool WeaponMountOptionAllowed(CharacterNode vehicle, bool drone, WeaponMountPart size, WeaponMountPart option)
    {
        if (!WeaponMountSizeAllowed(vehicle, drone, option))
            return false;
        string tag = option.Category.ToLowerInvariant();
        if (size.RequiredDetails != null)
            return MountDetailAllows(size.RequiredDetails, tag, option.Name);
        return !MountDetailForbids(size.ForbiddenDetails, tag, option.Name);
    }

    private static bool MountDetailForbids(XElement details, string tag, string name)
    {
        if (details == null)
            return false;
        foreach (XElement child in details.Elements(tag))
        {
            if (child.Value == name)
                return true;
        }
        return false;
    }

    private static bool MountDetailAllows(XElement details, string tag, string name)
    {
        foreach (XElement child in details.Elements(tag))
        {
            if (child.Value == name)
                return true;
        }
        return false;
    }

    private static decimal WeaponMountRefund(CharacterNode vehicle)
    {
        decimal total = 0;
        foreach (CharacterNode mount in vehicle.Children("weaponmounts", "weaponmount"))
        {
            if (mount.Field("included") != "True")
                total += WeaponMountPrice(vehicle, mount);
            total += WeaponMountModRefund(vehicle, mount);
            total += MountWeaponRefund(mount);
        }
        return total;
    }

    private static decimal WeaponMountPrice(CharacterNode vehicle, CharacterNode mount)
    {
        if (mount.Field("included") == "True")
            return 0;
        decimal cost = VehicleFormula(mount.Field("cost"), 0, vehicle);
        foreach (CharacterNode option in mount.Children("weaponmountoptions", "weaponmountoption"))
            cost += VehicleFormula(option.Field("cost"), 0, vehicle);
        if (mount.Field("discountedcost") == "True")
            cost *= 0.9m;
        return cost;
    }

    private static int WeaponMountSlotUse(CharacterNode vehicle, CharacterNode mount)
    {
        if (mount.Field("equipped") == "False")
            return 0;
        int total = 0;
        if (mount.Field("included") != "True")
        {
            total += VehicleModSlotCost(mount.Field("slots"), 0, vehicle);
            foreach (CharacterNode option in mount.Children("weaponmountoptions", "weaponmountoption"))
                total += VehicleModSlotCost(option.Field("slots"), 0, vehicle);
        }
        foreach (CharacterNode mod in mount.Children("mods", "mod"))
        {
            if (mod.Field("included") == "True")
                continue;
            total += VehicleModSlotCost(mod.Field("slots"), (int)DecimalOf(mod.Field("rating")), vehicle);
        }
        return total;
    }

    private static int MountParentSlots(CharacterNode vehicle, CharacterNode mount)
    {
        int total = VehicleModSlotCost(mount.Field("slots"), 0, vehicle);
        foreach (CharacterNode option in mount.Children("weaponmountoptions", "weaponmountoption"))
            total += VehicleModSlotCost(option.Field("slots"), 0, vehicle);
        foreach (CharacterNode mod in mount.Children("mods", "mod"))
        {
            if (mod.Field("included") == "True")
                continue;
            total += VehicleModSlotCost(mod.Field("slots"), (int)DecimalOf(mod.Field("rating")), vehicle);
        }
        return total;
    }

    private static decimal WeaponMountModPrice(CharacterNode vehicle, CharacterNode mount, CharacterNode mod)
    {
        if (mod.Field("included") == "True")
            return 0;
        string slots = MountParentSlots(vehicle, mount).ToString(System.Globalization.CultureInfo.InvariantCulture);
        string parent = PointText(VehicleFormula(mount.Field("cost"), 0, vehicle));
        string cost = mod.Field("cost");
        cost = cost.Replace("{Parent Slots}", slots).Replace("Parent Slots", slots);
        cost = cost.Replace("{Parent Cost}", parent).Replace("Parent Cost", parent);
        decimal price = VehicleFormula(cost, (int)DecimalOf(mod.Field("rating")), vehicle);
        if (mod.Field("discountedcost") == "True")
            price *= 0.9m;
        return price;
    }

    private static decimal WeaponMountModRefund(CharacterNode vehicle, CharacterNode mount)
    {
        decimal total = 0;
        foreach (CharacterNode mod in mount.Children("mods", "mod"))
        {
            if (mod.Field("included") == "True")
                continue;
            total += WeaponMountModPrice(vehicle, mount, mod);
        }
        return total;
    }

    private async Task PickWeaponMountMod(CharacterFile character, CharacterNode vehicle, CharacterNode mount, ListBox list, Action refresh)
    {
        LoadPurchases();
        bool drone = vehicle.Field("category").IndexOf("Drone", StringComparison.OrdinalIgnoreCase) >= 0;
        int remaining = VehicleSlotsRemaining(vehicle, "Weapons");
        List<CatalogItem> choices = new List<CatalogItem>();
        foreach (WeaponMountModInfo info in _weaponMountMods)
        {
            if (!WeaponMountModAllowed(vehicle, drone, info))
                continue;
            if (VehicleModSlotCost(info.Slots, 0, vehicle) > remaining)
                continue;
            choices.Add(new CatalogItem { Id = info.Id, Name = info.Name });
        }
        choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
        if (choices.Count == 0)
        {
            await VehicleNotice("No mods fit this mount.", "Weapon Mount Mod");
            return;
        }
        CatalogItem picked = await AskCatalog("Weapon Mount Mod", choices);
        if (picked == null)
            return;
        WeaponMountModInfo selected = null;
        foreach (WeaponMountModInfo info in _weaponMountMods)
        {
            if (info.Id == picked.Id)
            {
                selected = info;
                break;
            }
        }
        if (selected == null)
            return;
        int rating = 0;
        int max = 0;
        int.TryParse(selected.RatingText, out max);
        if (max > 1)
        {
            decimal? pickedRating = await AskNumber("Rating", selected.Name, 1, max, 1, true);
            if (!pickedRating.HasValue)
                return;
            rating = (int)pickedRating.Value;
            if (VehicleModSlotCost(selected.Slots, rating, vehicle) > remaining)
                return;
        }
        string costText = selected.Cost;
        if (costText.StartsWith("Variable(", StringComparison.Ordinal) && costText.EndsWith(")"))
        {
            string span = costText.Substring("Variable(".Length, costText.Length - "Variable(".Length - 1);
            int hyphen = span.IndexOf('-');
            decimal minimum = 0;
            decimal maximum = 1000000;
            if (hyphen >= 0)
            {
                minimum = DecimalOf(span.Substring(0, hyphen));
                maximum = DecimalOf(span.Substring(hyphen + 1));
            }
            else
                minimum = DecimalOf(span);
            if (maximum > 1000000)
                maximum = 1000000;
            decimal? pickedCost = await AskNumber("Cost", selected.Name, minimum, maximum, minimum, false);
            if (!pickedCost.HasValue)
                return;
            costText = PointText(pickedCost.Value);
        }
        CharacterNode added = character.AddWeaponMountMod(mount, selected.Id, selected.Name, selected.Category, selected.Slots, rating, selected.Avail, costText, selected.Source, selected.Page, selected.AmmoBonus, selected.AmmoReplace, selected.AmmoBonusPercent);
        if (added == null)
            return;
        SpendNuyen(character, -WeaponMountModPrice(vehicle, mount, added), refresh);
        BindPurchases(list, character, PurchaseKind.Vehicle);
    }

    private static bool WeaponMountModAllowed(CharacterNode vehicle, bool drone, WeaponMountModInfo info)
    {
        if (!drone && info.OptionalDrone)
            return false;
        if (info.Forbidden != null && info.Forbidden.HasElements && VehicleRuleMet(vehicle, info.Forbidden))
            return false;
        if (info.Required == null)
            return true;
        foreach (XElement child in info.Required.Elements())
        {
            if (!VehicleRuleMet(vehicle, child))
                return false;
        }
        return true;
    }

    private static string WeaponAmmoText(CharacterNode weapon)
    {
        if (weapon == null || weapon.Element == null)
            return string.Empty;
        string source = weapon.Field("ammo");
        if (source.Length == 0)
            return string.Empty;
        List<string> tokens = SplitAmmo(source);
        decimal percent = 0;
        decimal flat = 0;
        decimal factor = 1;
        List<CharacterNode> accessories = new List<CharacterNode>();
        foreach (CharacterNode accessory in weapon.Children("accessories", "accessory"))
        {
            if (accessory.Field("equipped") == "False")
                continue;
            accessories.Add(accessory);
            string replace = AccessoryAmmoValue(accessory, "ammoreplace");
            if (replace.Length > 0)
                tokens = SplitAmmo(replace);
            percent += CyberwareFormula(AccessoryAmmoValue(accessory, "ammobonus"), (int)DecimalOf(accessory.Field("rating")));
        }
        CharacterNode mount = WeaponParentMount(weapon);
        if (mount != null)
        {
            foreach (CharacterNode mod in mount.Children("mods", "mod"))
            {
                if (mod.Field("equipped") == "False")
                    continue;
                string replace = mod.Field("ammoreplace");
                if (replace.Length > 0)
                    tokens = SplitAmmo(replace);
                decimal bonusPercent = DecimalOf(mod.Field("ammobonuspercent"));
                if (bonusPercent != 0)
                    factor *= bonusPercent / 100;
                flat += DecimalOf(mod.Field("ammobonus"));
            }
        }
        StringBuilder text = new StringBuilder();
        foreach (string token in tokens)
        {
            if (text.Length > 0)
                text.Append(' ');
            text.Append(AmmoToken(token, source, accessories, percent, flat, factor));
        }
        return text.ToString();
    }

    private static string AmmoToken(string token, string weaponAmmo, List<CharacterNode> accessories, decimal percent, decimal flat, decimal factor)
    {
        int paren = token.IndexOf('(');
        if (paren < 0)
            return token;
        string number = token.Substring(0, paren);
        string suffix = token.Substring(paren);
        string prepend = string.Empty;
        int mul = number.IndexOf('x');
        int times = number.IndexOf('×');
        if (times >= 0 && (mul < 0 || times < mul))
            mul = times;
        if (mul >= 0)
        {
            prepend = number.Substring(0, mul + 1);
            number = number.Substring(mul + 1);
        }
        string expr = number;
        foreach (CharacterNode accessory in accessories)
        {
            string modify = AccessoryAmmoValue(accessory, "modifyammocapacity");
            if (modify.Length == 0)
                continue;
            expr = BalanceParens("(" + expr + modify.Replace(" div ", " / ") + ")");
        }
        expr = expr.Replace("Weapon", AmmoCapacityNumber(weaponAmmo));
        decimal ammo = CyberwareFormula(expr, 0) + flat;
        if (percent != 0)
            ammo += ammo * percent / 100;
        if (factor != 1)
            ammo *= factor;
        return prepend + VehicleWhole(ammo).ToString(System.Globalization.CultureInfo.InvariantCulture) + suffix;
    }

    private static string BalanceParens(string text)
    {
        int open = 0;
        int close = 0;
        foreach (char c in text)
        {
            if (c == '(')
                open++;
            else if (c == ')')
                close++;
        }
        if (open > close)
            return text + new string(')', open - close);
        if (close > open)
            return new string('(', close - open) + text;
        return text;
    }

    private static List<string> SplitAmmo(string ammo)
    {
        List<string> tokens = new List<string>();
        foreach (string part in ammo.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            tokens.Add(part);
        return tokens;
    }

    private static string AmmoCapacityNumber(string ammo)
    {
        int mul = ammo.IndexOf('x');
        int times = ammo.IndexOf('×');
        if (times >= 0 && (mul < 0 || times < mul))
            mul = times;
        if (mul >= 0)
        {
            bool digits = true;
            for (int i = 0; i < mul; i++)
            {
                if (!char.IsDigit(ammo[i]))
                {
                    digits = false;
                    break;
                }
            }
            if (digits)
                ammo = ammo.Substring(mul + 1);
            int last = ammo.LastIndexOf('x');
            int lastTimes = ammo.LastIndexOf('×');
            if (lastTimes > last)
                last = lastTimes;
            if (last >= 0)
            {
                digits = true;
                for (int i = ammo.Length - 1; i > last; i--)
                {
                    if (!char.IsDigit(ammo[i]))
                    {
                        digits = false;
                        break;
                    }
                }
                if (digits)
                    ammo = ammo.Substring(0, last);
            }
        }
        int paren = ammo.IndexOf('(');
        if (paren >= 0)
            ammo = ammo.Substring(0, paren);
        return ammo.Trim();
    }

    private static CharacterNode WeaponParentMount(CharacterNode weapon)
    {
        XElement parent = weapon.Element.Parent;
        if (parent == null || parent.Parent == null || parent.Parent.Name.LocalName != "weaponmount")
            return null;
        return new CharacterNode(parent.Parent);
    }

    private static string AccessoryAmmoValue(CharacterNode accessory, string name)
    {
        if (accessory.Element != null && accessory.Element.Element(name) != null)
            return accessory.Field(name);
        WeaponAccessoryInfo info = AccessoryCatalog(accessory);
        if (info == null)
            return string.Empty;
        if (name == "ammobonus")
            return info.AmmoBonus;
        if (name == "ammoreplace")
            return info.AmmoReplace;
        if (name == "modifyammocapacity")
            return info.ModifyAmmo;
        return string.Empty;
    }

    private static WeaponAccessoryInfo AccessoryCatalog(CharacterNode accessory)
    {
        string id = accessory.Field("sourceid");
        if (id.Length == 0 || _accessories == null)
            return null;
        foreach (WeaponAccessoryInfo info in _accessories)
        {
            if (info.Id == id)
                return info;
        }
        return null;
    }

    private async Task PickVehicleMod(CharacterFile character, CharacterNode vehicle, ListBox list, Action refresh)
    {
        LoadPurchases();
        List<CatalogItem> choices = new List<CatalogItem>();
        foreach (VehicleModInfo info in _vehicleMods)
        {
            if (!VehicleModAllowed(vehicle, info))
                continue;
            if (VehicleModMaxFit(info, vehicle) < 0)
                continue;
            choices.Add(new CatalogItem { Id = info.Id, Name = info.Name });
        }
        choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
        if (choices.Count == 0)
        {
            await VehicleNotice("No mods fit this vehicle.");
            return;
        }
        CatalogItem picked = await AskCatalog("Vehicle Mod", choices);
        if (picked == null)
            return;
        VehicleModInfo selected = null;
        foreach (VehicleModInfo info in _vehicleMods)
        {
            if (info.Id == picked.Id)
            {
                selected = info;
                break;
            }
        }
        if (selected == null)
            return;
        int max = VehicleModMaxRating(selected, vehicle);
        int rating = max <= 1 ? Math.Max(0, max) : 0;
        if (VehicleModHours(selected))
        {
            int min = VehicleModMinRating(selected, vehicle);
            int remaining = VehicleSlotsRemaining(vehicle, selected.Category);
            if (VehicleModSlotCost(selected.Slots, min, vehicle) > remaining)
                return;
            decimal? pickedHours = await AskNumber("Rating", selected.Name, min, max, min, true);
            if (!pickedHours.HasValue)
                return;
            rating = (int)pickedHours.Value;
        }
        else if (max > 1)
        {
            int first = -1;
            int last = -1;
            int remaining = VehicleSlotsRemaining(vehicle, selected.Category);
            int min = VehicleModMinRating(selected, vehicle);
            for (int candidate = min; candidate <= max; candidate++)
            {
                if (VehicleModSlotCost(selected.Slots, candidate, vehicle) > remaining)
                    continue;
                if (first < 0)
                    first = candidate;
                last = candidate;
            }
            if (first < 1)
                return;
            decimal? pickedRating = await AskNumber("Rating", selected.Name, first, last, first, true);
            if (!pickedRating.HasValue)
                return;
            rating = (int)pickedRating.Value;
            if (VehicleModSlotCost(selected.Slots, rating, vehicle) > remaining)
                return;
        }
        string costText = selected.Cost;
        if (costText.StartsWith("Variable(", StringComparison.Ordinal) && costText.EndsWith(")"))
        {
            string span = costText.Substring("Variable(".Length, costText.Length - "Variable(".Length - 1);
            int hyphen = span.IndexOf('-');
            decimal minimum = 0;
            decimal maximum = 1000000;
            if (hyphen >= 0)
            {
                minimum = DecimalOf(span.Substring(0, hyphen));
                maximum = DecimalOf(span.Substring(hyphen + 1));
            }
            else
                minimum = DecimalOf(span);
            if (maximum > 1000000)
                maximum = 1000000;
            decimal? pickedCost = await AskNumber("Cost", selected.Name, minimum, maximum, minimum, false);
            if (!pickedCost.HasValue)
                return;
            costText = PointText(pickedCost.Value);
        }
        CharacterNode added = character.AddVehicleMod(vehicle, selected.Id, selected.Name, selected.Category, selected.Slots, selected.Capacity, selected.RatingText, rating, selected.Avail, costText, selected.Source, selected.Page, selected.Downgrade, selected.Limit, selected.ConditionMonitor, selected.Subsystems, selected.WeaponMountCategories, selected.AmmoBonus, selected.AmmoReplace);
        if (added == null)
            return;
        SpendNuyen(character, -VehicleModPrice(vehicle, added), refresh);
        BindPurchases(list, character, PurchaseKind.Vehicle);
    }

    private async Task VehicleNotice(string message, string title = "Vehicle Mod")
    {
        Window empty = new Window
        {
            Title = title,
            Width = 360,
            Height = 140,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        Button close = new Button { Content = "OK", MinWidth = 72, HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, __) => empty.Close();
        StackPanel notice = new StackPanel { Margin = new Thickness(12), Spacing = 12 };
        notice.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
        notice.Children.Add(close);
        empty.Content = notice;
        await empty.ShowDialog(this);
    }

    private static int VehicleModMaxFit(VehicleModInfo info, CharacterNode vehicle)
    {
        int max = VehicleModMaxRating(info, vehicle);
        int remaining = VehicleSlotsRemaining(vehicle, info.Category);
        if (VehicleModHours(info))
            return VehicleModSlotCost(info.Slots, VehicleModMinRating(info, vehicle), vehicle) <= remaining ? max : -1;
        if (max <= 1)
        {
            int rating = max <= 0 ? 0 : max;
            int min = VehicleModMinRating(info, vehicle);
            if (max > 0 && min > max)
                return -1;
            return VehicleModSlotCost(info.Slots, rating, vehicle) <= remaining ? rating : -1;
        }
        int best = -1;
        int start = VehicleModMinRating(info, vehicle);
        for (int rating = start; rating <= max; rating++)
        {
            if (VehicleModSlotCost(info.Slots, rating, vehicle) <= remaining)
                best = rating;
        }
        return best;
    }

    private static bool VehicleModHours(VehicleModInfo info)
    {
        return info.Id == "2a5c41d1-b398-4743-bc3c-6cfc93d399dc";
    }

    private static int VehicleModMaxRating(VehicleModInfo info, CharacterNode vehicle)
    {
        string text = info.RatingText == null ? string.Empty : info.RatingText.Trim();
        if (text.Length == 0 || text == "0")
            return 0;
        if (text.Equals("qty", StringComparison.OrdinalIgnoreCase))
            return 50;
        if (text.Equals("body", StringComparison.OrdinalIgnoreCase))
            return Math.Max(0, VehicleWhole(VehicleStat(vehicle, "body")));
        if (text.Equals("seats", StringComparison.OrdinalIgnoreCase))
            return Math.Max(0, VehicleWhole(VehicleStat(vehicle, "seats")));
        int max;
        if (int.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out max))
            return max < 0 ? 0 : max;
        return Math.Max(0, VehicleWhole(VehicleFormula(text, 0, vehicle)));
    }

    private static int VehicleModMinRating(VehicleModInfo info, CharacterNode vehicle)
    {
        if (info.MinRating == null || info.MinRating.Length == 0)
            return 1;
        int min = VehicleWhole(VehicleFormula(info.MinRating, 0, vehicle));
        return min < 1 ? 1 : min;
    }

    private static int VehicleModSlotCost(string formula, int rating, CharacterNode vehicle)
    {
        return VehicleWhole(VehicleFormula(formula, rating, vehicle));
    }

    private static int VehicleWhole(decimal value)
    {
        return (int)decimal.Round(value, 0, MidpointRounding.AwayFromZero);
    }

    private static int VehicleSlotsRemaining(CharacterNode vehicle, string category)
    {
        if (vehicle.Field("category").IndexOf("Drone", StringComparison.OrdinalIgnoreCase) >= 0)
            return DroneSlotsRemaining(vehicle);
        return CategorySlotsRemaining(vehicle, category);
    }

    private static int DroneSlotsRemaining(CharacterNode vehicle)
    {
        int capacity = vehicle.Field("modslots").Length == 0 ? VehicleWhole(VehicleStat(vehicle, "body")) : VehicleWhole(DecimalOf(vehicle.Field("modslots")));
        int downgrades = 0;
        int used = 0;
        foreach (CharacterNode mod in vehicle.Children("mods", "mod"))
        {
            if (mod.Field("included") == "True" || mod.Field("equipped") == "False")
                continue;
            int slots = VehicleModSlotCost(mod.Field("slots"), (int)DecimalOf(mod.Field("rating")), vehicle);
            bool downgrade = mod.Element.Element("downgrade") != null;
            if (slots < 0)
            {
                if (downgrade)
                {
                    downgrades++;
                    if (downgrades == 1)
                        capacity += -slots;
                }
                else
                    capacity += -slots;
            }
            if (!downgrade)
                used += slots;
        }
        foreach (CharacterNode mount in vehicle.Children("weaponmounts", "weaponmount"))
        {
            used += WeaponMountSlotUse(vehicle, mount);
        }
        return capacity - used;
    }

    private static int CategorySlotsRemaining(CharacterNode vehicle, string category)
    {
        int total = VehicleWhole(VehicleStat(vehicle, "body")) + VehicleWhole(DecimalOf(vehicle.Field(CategorySlotField(category))));
        int used = 0;
        foreach (CharacterNode mod in vehicle.Children("mods", "mod"))
        {
            if (mod.Field("included") == "True" || mod.Field("equipped") == "False")
                continue;
            if (!string.Equals(mod.Field("category"), category ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                continue;
            used += VehicleModSlotCost(mod.Field("slots"), (int)DecimalOf(mod.Field("rating")), vehicle);
        }
        if (string.Equals(category, "Weapons", StringComparison.OrdinalIgnoreCase))
        {
            foreach (CharacterNode mount in vehicle.Children("weaponmounts", "weaponmount"))
            {
                used += WeaponMountSlotUse(vehicle, mount);
            }
        }
        return total - used;
    }

    private static string CategorySlotField(string category)
    {
        if (string.Equals(category, "Powertrain", StringComparison.OrdinalIgnoreCase))
            return "powertrainmodslots";
        if (string.Equals(category, "Protection", StringComparison.OrdinalIgnoreCase))
            return "protectionmodslots";
        if (string.Equals(category, "Weapons", StringComparison.OrdinalIgnoreCase))
            return "weaponmodslots";
        if (string.Equals(category, "Body", StringComparison.OrdinalIgnoreCase))
            return "bodymodslots";
        if (string.Equals(category, "Electromagnetic", StringComparison.OrdinalIgnoreCase))
            return "electromagneticmodslots";
        if (string.Equals(category, "Cosmetic", StringComparison.OrdinalIgnoreCase))
            return "cosmeticmodslots";
        return string.Empty;
    }

    private static decimal VehicleModRefund(CharacterNode vehicle)
    {
        decimal total = 0;
        foreach (CharacterNode mod in vehicle.Children("mods", "mod"))
        {
            if (mod.Field("included") == "True")
                continue;
            total += VehicleModPrice(vehicle, mod);
        }
        return total;
    }

    private static decimal VehicleGearRefund(CharacterNode vehicle)
    {
        decimal total = 0;
        foreach (CharacterNode gear in vehicle.Children("gears", "gear"))
            total += CreationGear(gear);
        return total;
    }

    private static decimal VehicleModPrice(CharacterNode vehicle, CharacterNode mod)
    {
        if (mod.Field("included") == "True")
            return 0;
        decimal cost = VehicleFormula(mod.Field("cost"), (int)DecimalOf(mod.Field("rating")), vehicle);
        if (mod.Field("discountedcost") == "True")
            cost *= 0.9m;
        return cost;
    }

    private static decimal VehicleFormula(string formula, int rating, CharacterNode vehicle)
    {
        if (string.IsNullOrWhiteSpace(formula))
            return 0;
        string text = formula;
        text = ReplaceStat(text, "Vehicle Cost", VehicleStat(vehicle, "cost"));
        text = ReplaceStat(text, "Acceleration", VehicleStat(vehicle, "accel"));
        text = ReplaceStat(text, "Handling", VehicleStat(vehicle, "handling"));
        text = ReplaceStat(text, "Sensor", VehicleStat(vehicle, "sensor"));
        text = ReplaceStat(text, "Seats", VehicleStat(vehicle, "seats"));
        text = ReplaceStat(text, "Pilot", VehicleStat(vehicle, "pilot"));
        text = ReplaceStat(text, "Speed", VehicleStat(vehicle, "speed"));
        text = ReplaceStat(text, "Armor", VehicleStat(vehicle, "armor"));
        text = ReplaceStat(text, "Body", VehicleStat(vehicle, "body"));
        text = ReplaceNumberCalls(text);
        return CyberwareFormula(text.Trim(), rating);
    }

    private static string ReplaceStat(string text, string name, decimal value)
    {
        return text.Replace(name, value.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private static decimal VehicleStat(CharacterNode vehicle, string name)
    {
        string field = name == "cost" ? vehicle.Field("cost") : vehicle.Field(name);
        int slash = field.IndexOf('/');
        if (slash > 0)
            field = field.Substring(0, slash);
        return DecimalOf(field.Trim());
    }

    private static string ReplaceNumberCalls(string text)
    {
        while (true)
        {
            int at = text.IndexOf("number(", StringComparison.Ordinal);
            if (at < 0)
                return text;
            int start = at + "number(".Length;
            int end = text.IndexOf(')', start);
            if (end < 0)
                return text;
            string result = NumberTrue(text.Substring(start, end - start)) ? "1" : "0";
            text = text.Substring(0, at) + result + text.Substring(end + 1);
        }
    }

    private static bool NumberTrue(string inner)
    {
        string[] ops = { ">=", "<=", ">", "<", "=" };
        foreach (string op in ops)
        {
            int at = inner.IndexOf(op, StringComparison.Ordinal);
            if (at < 0)
                continue;
            decimal left = CyberwareFormula(inner.Substring(0, at).Trim(), 0);
            decimal right = CyberwareFormula(inner.Substring(at + op.Length).Trim(), 0);
            if (op == ">=")
                return left >= right;
            if (op == "<=")
                return left <= right;
            if (op == ">")
                return left > right;
            if (op == "<")
                return left < right;
            return left == right;
        }
        return CyberwareFormula(inner, 0) != 0;
    }

    private static bool VehicleModAllowed(CharacterNode vehicle, VehicleModInfo info)
    {
        if (info.Forbidden != null && info.Forbidden.HasElements && VehicleRuleMet(vehicle, info.Forbidden))
            return false;
        if (info.Required == null)
            return true;
        foreach (XElement child in info.Required.Elements())
        {
            if (!VehicleRuleMet(vehicle, child))
                return false;
        }
        return true;
    }

    private static bool VehicleRuleMet(CharacterNode vehicle, XElement node)
    {
        string name = node.Name.LocalName;
        bool met;
        if (name == "OR" || name == "or" || name == "oneof")
        {
            met = false;
            bool any = false;
            foreach (XElement child in node.Elements())
            {
                any = true;
                if (VehicleRuleMet(vehicle, child))
                {
                    met = true;
                    break;
                }
            }
            if (!any)
                met = true;
        }
        else if (name == "AND" || name == "and" || name == "allof" || name == "required" || name == "forbidden" || name == "vehicledetails")
        {
            met = true;
            foreach (XElement child in node.Elements())
            {
                if (!VehicleRuleMet(vehicle, child))
                {
                    met = false;
                    break;
                }
            }
        }
        else if (name == "vehiclemod")
        {
            met = false;
            string expected = node.Value == null ? string.Empty : node.Value.Trim();
            foreach (CharacterNode owned in vehicle.Children("mods", "mod"))
            {
                if (owned.Field("name") == expected)
                {
                    met = true;
                    break;
                }
            }
        }
        else
        {
            string field = VehicleRuleField(vehicle, name);
            if (field == null)
                return false;
            string operation = node.Attribute("operation")?.Value ?? "equals";
            string expected = node.Value == null ? string.Empty : node.Value.Trim();
            if (operation == "exists")
                met = field.Length > 0;
            else if (operation == "contains")
                met = field.IndexOf(expected, StringComparison.OrdinalIgnoreCase) >= 0;
            else if (operation == "doesnotcontain")
                met = field.IndexOf(expected, StringComparison.OrdinalIgnoreCase) < 0;
            else if (operation == "lessthanequals" || operation == "greaterthanequals" || operation == "lessthan" || operation == "greaterthan")
            {
                if (field.Length == 0)
                    met = false;
                else if (operation == "lessthanequals")
                    met = DecimalOf(field) <= DecimalOf(expected);
                else if (operation == "greaterthanequals")
                    met = DecimalOf(field) >= DecimalOf(expected);
                else if (operation == "lessthan")
                    met = DecimalOf(field) < DecimalOf(expected);
                else
                    met = DecimalOf(field) > DecimalOf(expected);
            }
            else
                met = string.Equals(field, expected, StringComparison.OrdinalIgnoreCase);
        }
        if (node.Attribute("NOT") != null)
            met = !met;
        return met;
    }

    private static string VehicleRuleField(CharacterNode vehicle, string name)
    {
        if (name == "category" || name == "name")
            return vehicle.Field(name);
        if (name == "body" || name == "seats" || name == "handling" || name == "accel" || name == "speed" || name == "pilot" || name == "armor" || name == "sensor" || name == "cost")
        {
            string field = vehicle.Field(name);
            int slash = field.IndexOf('/');
            if (slash > 0)
                field = field.Substring(0, slash).Trim();
            return field;
        }
        return null;
    }

    private static void LoadArmorMods(XElement root)
    {
        if (_armorMods == null)
            _armorMods = new List<ArmorModInfo>();
        XElement mods = root.Element("mods");
        if (mods == null)
            return;
        foreach (XElement node in mods.Elements("mod"))
        {
            if (node.Element("hide") != null)
                continue;
            string name = node.Element("name")?.Value ?? string.Empty;
            if (name.Length == 0)
                continue;
            int max = 0;
            int.TryParse(node.Element("maxrating")?.Value, out max);
            if (max < 0)
                max = 0;
            _armorMods.Add(new ArmorModInfo
            {
                Id = node.Element("id")?.Value ?? string.Empty,
                Name = name,
                Category = node.Element("category")?.Value ?? string.Empty,
                Armor = node.Element("armor")?.Value ?? string.Empty,
                Capacity = node.Element("armorcapacity")?.Value ?? string.Empty,
                Cost = node.Element("cost")?.Value ?? "0",
                Avail = node.Element("avail")?.Value ?? string.Empty,
                Source = node.Element("source")?.Value ?? string.Empty,
                Page = node.Element("page")?.Value ?? string.Empty,
                MaxRating = max,
                Required = node.Element("required")
            });
        }
    }

    private static Control ArmorModLine(CharacterFile character, CharacterNode armor, CharacterNode mod, ListBox list, Action refresh)
    {
        bool included = mod.Field("included") == "True";
        string label = ArmorModLabel(mod);
        if (included)
            return new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(16, 2, 0, 0) };
        Grid row = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,72"), Margin = new Thickness(16, 2, 0, 0) };
        AddCell(row, new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 0);
        Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
        CharacterNode captured = mod;
        remove.Click += (_, __) =>
        {
            decimal nuyen = ArmorModPrice(armor, captured);
            if (captured.Element.Parent != null)
                captured.Element.Remove();
            SpendNuyen(character, nuyen, refresh);
            BindPurchases(list, character, PurchaseKind.Armor);
        };
        AddCell(row, remove, 1);
        return row;
    }

    private static string ArmorModLabel(CharacterNode mod)
    {
        string name = mod.Field("name");
        int rating = (int)DecimalOf(mod.Field("rating"));
        if (rating > 0)
            name += " " + rating.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return name;
    }

    private static string ArmorGearText(CharacterNode armor)
    {
        StringBuilder text = new StringBuilder();
        foreach (CharacterNode gear in armor.Children("gears", "gear"))
            AppendChild(text, GearText(gear));
        return text.ToString();
    }

    private async Task PickArmorMod(CharacterFile character, CharacterNode armor, ListBox list, Action refresh)
    {
        LoadPurchases();
        decimal baseCapacity = ArmorBaseCapacity(armor);
        decimal remaining = ArmorCapacityRemaining(armor);
        List<CatalogItem> choices = new List<CatalogItem>();
        foreach (ArmorModInfo info in _armorMods)
        {
            if (!ArmorModAllowed(armor, info))
                continue;
            if (!ArmorModFits(info, baseCapacity, remaining))
                continue;
            choices.Add(new CatalogItem { Id = info.Id, Name = info.Name });
        }
        choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
        if (choices.Count == 0)
        {
            await ArmorNotice("No mods fit this armor.");
            return;
        }
        CatalogItem picked = await AskCatalog("Armor Mod", choices);
        if (picked == null)
            return;
        ArmorModInfo selected = null;
        foreach (ArmorModInfo info in _armorMods)
        {
            if (info.Id == picked.Id)
            {
                selected = info;
                break;
            }
        }
        if (selected == null)
            return;
        int rating = 0;
        int maxFit = ArmorModMaxFit(selected, baseCapacity, remaining);
        if (selected.MaxRating > 1)
        {
            if (maxFit < 1)
                return;
            decimal? pickedRating = await AskNumber("Rating", selected.Name, 1, maxFit, 1, true);
            if (!pickedRating.HasValue)
                return;
            rating = (int)pickedRating.Value;
        }
        string costText = ArmorModCostText(armor, selected.Cost);
        if (costText.StartsWith("Variable(", StringComparison.Ordinal) && costText.EndsWith(")"))
        {
            string span = costText.Substring("Variable(".Length, costText.Length - "Variable(".Length - 1);
            int hyphen = span.IndexOf('-');
            decimal minimum = 0;
            decimal maximum = 1000000;
            if (hyphen >= 0)
            {
                minimum = DecimalOf(span.Substring(0, hyphen));
                maximum = DecimalOf(span.Substring(hyphen + 1));
            }
            else
                minimum = DecimalOf(span);
            if (maximum > 1000000)
                maximum = 1000000;
            decimal? pickedCost = await AskNumber("Cost", selected.Name, minimum, maximum, minimum, false);
            if (!pickedCost.HasValue)
                return;
            costText = PointText(pickedCost.Value);
        }
        CharacterNode added = character.AddArmorMod(armor, selected.Id, selected.Name, selected.Category, selected.Armor, selected.Capacity, selected.MaxRating.ToString(System.Globalization.CultureInfo.InvariantCulture), rating, selected.Avail, costText, selected.Source, selected.Page);
        if (added == null)
            return;
        SpendNuyen(character, -ArmorModPrice(armor, added), refresh);
        BindPurchases(list, character, PurchaseKind.Armor);
    }

    private async Task ArmorNotice(string message)
    {
        Window empty = new Window
        {
            Title = "Armor Mod",
            Width = 360,
            Height = 140,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        Button close = new Button { Content = "OK", MinWidth = 72, HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (_, __) => empty.Close();
        StackPanel notice = new StackPanel { Margin = new Thickness(12), Spacing = 12 };
        notice.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
        notice.Children.Add(close);
        empty.Content = notice;
        await empty.ShowDialog(this);
    }

    private static PurchaseItem ArmorCatalogItem(CharacterNode armor)
    {
        string id = armor.Field("sourceid");
        if (id.Length == 0 || _armor == null)
            return null;
        foreach (PurchaseItem item in _armor)
        {
            if (item.Id == id)
                return item;
        }
        return null;
    }

    private static decimal ArmorBaseCapacity(CharacterNode armor)
    {
        string text = armor.Field("armorcapacity");
        if (text.Length == 0)
        {
            PurchaseItem catalog = ArmorCatalogItem(armor);
            text = catalog == null ? string.Empty : catalog.ArmorCapacity;
        }
        return CyberwareFormula(text, (int)DecimalOf(armor.Field("rating")));
    }

    private static decimal ArmorCapacityRemaining(CharacterNode armor)
    {
        decimal baseCapacity = ArmorBaseCapacity(armor);
        decimal extra = 0;
        decimal used = 0;
        foreach (CharacterNode mod in armor.Children("armormods", "armormod"))
        {
            decimal cost = ArmorModCapacityCost(mod.Field("armorcapacity"), (int)DecimalOf(mod.Field("rating")), baseCapacity);
            if (cost < 0)
                extra += -cost;
            else if (mod.Field("included") != "True")
                used += cost;
        }
        return baseCapacity + extra - used;
    }

    private static bool ArmorModFits(ArmorModInfo info, decimal baseCapacity, decimal remaining)
    {
        return ArmorModMaxFit(info, baseCapacity, remaining) >= 0;
    }

    private static int ArmorModMaxFit(ArmorModInfo info, decimal baseCapacity, decimal remaining)
    {
        if (info.MaxRating <= 1)
            return ArmorModCapacityCost(info.Capacity, info.Capacity.IndexOf("Rating", StringComparison.Ordinal) >= 0 ? 1 : 0, baseCapacity) <= remaining ? 0 : -1;
        int best = -1;
        for (int rating = 1; rating <= info.MaxRating; rating++)
        {
            if (ArmorModCapacityCost(info.Capacity, rating, baseCapacity) <= remaining)
                best = rating;
        }
        return best;
    }

    private static decimal ArmorModCapacityCost(string formula, int rating, decimal armorCapacity)
    {
        if (string.IsNullOrWhiteSpace(formula))
            return 0;
        string text = formula.Trim();
        if (text.StartsWith("[", StringComparison.Ordinal) && text.EndsWith("]", StringComparison.Ordinal) && text.IndexOf('[', 1) < 0)
            text = text.Substring(1, text.Length - 2);
        text = text.Replace("Capacity", PointText(armorCapacity));
        text = ReplaceModulo(text);
        int fixedAt = text.IndexOf("FixedValues(", StringComparison.Ordinal);
        if (fixedAt >= 0)
        {
            int start = fixedAt + "FixedValues(".Length;
            int end = text.IndexOf(')', start);
            if (end > start)
            {
                string[] parts = text.Substring(start, end - start).Split(',');
                int index = rating - 1;
                if (index < 0)
                    index = 0;
                if (index >= parts.Length)
                    index = parts.Length - 1;
                text = text.Substring(0, fixedAt) + parts[index].Trim().Trim('[', ']') + text.Substring(end + 1);
            }
        }
        return CyberwareFormula(text, rating);
    }

    private static string ReplaceModulo(string text)
    {
        int at = text.IndexOf(" mod ", StringComparison.Ordinal);
        while (at >= 0)
        {
            int left = at - 1;
            while (left >= 0 && (char.IsDigit(text[left]) || text[left] == '.'))
                left--;
            int right = at + 5;
            int end = right;
            while (end < text.Length && (char.IsDigit(text[end]) || text[end] == '.'))
                end++;
            if (left + 1 >= at || end <= right)
                break;
            decimal dividend = DecimalOf(text.Substring(left + 1, at - left - 1));
            decimal divisor = DecimalOf(text.Substring(right, end - right));
            decimal result = divisor == 0 ? 0 : dividend % divisor;
            text = text.Substring(0, left + 1) + PointText(result) + text.Substring(end);
            at = text.IndexOf(" mod ", StringComparison.Ordinal);
        }
        return text;
    }

    private static string ArmorModCostText(CharacterNode armor, string cost)
    {
        if (cost == null)
            return "0";
        string armorCost = PointText(CyberwareFormula(armor.Field("cost"), (int)DecimalOf(armor.Field("rating"))));
        string armorRating = armor.Field("armor");
        if (armorRating.Length == 0)
            armorRating = "0";
        string text = cost.Replace("Armor Cost", armorCost).Replace("Armor Rating", armorRating);
        return text;
    }

    private static bool ArmorModAllowed(CharacterNode armor, ArmorModInfo info)
    {
        if (!ArmorModCategoryFits(armor, info))
            return false;
        if (info.Required == null)
            return true;
        foreach (XElement child in info.Required.Elements())
        {
            if (!ArmorRuleMet(armor, child))
                return false;
        }
        return true;
    }

    private static bool ArmorModCategoryFits(CharacterNode armor, ArmorModInfo info)
    {
        PurchaseItem catalog = ArmorCatalogItem(armor);
        string force = armor.Field("forcemodcategory");
        if (force.Length == 0 && catalog != null)
            force = catalog.ForceModCategory;
        if (force.Length > 0)
            return CategoryListHas(force, info.Category);
        if (info.Category.Length == 0 || info.Category == "General")
            return true;
        if (info.Category == armor.Field("category") || info.Category == armor.Field("name"))
            return true;
        string add = armor.Field("addmodcategory");
        if (add.Length == 0 && catalog != null)
            add = catalog.AddModCategory;
        return CategoryListHas(add, info.Category);
    }

    private static bool CategoryListHas(string list, string value)
    {
        if (list == null || list.Length == 0 || value.Length == 0)
            return false;
        foreach (string part in list.Split(','))
        {
            if (part.Trim() == value)
                return true;
        }
        return false;
    }

    private static bool ArmorRuleMet(CharacterNode armor, XElement node)
    {
        string name = node.Name.LocalName;
        if (name == "oneof" || name == "OR" || name == "or")
        {
            bool any = false;
            foreach (XElement child in node.Elements())
            {
                any = true;
                if (ArmorRuleMet(armor, child))
                    return true;
            }
            return !any;
        }
        if (name == "parentdetails" || name == "AND" || name == "and" || name == "allof")
        {
            foreach (XElement child in node.Elements())
            {
                if (!ArmorRuleMet(armor, child))
                    return false;
            }
            return true;
        }
        if (name == "armormod")
        {
            string expected = node.Value.Trim();
            foreach (CharacterNode mod in armor.Children("armormods", "armormod"))
            {
                if (mod.Field("name") == expected)
                    return true;
            }
            return false;
        }
        if (name == "name")
            return string.Equals(armor.Field("name"), node.Value.Trim(), StringComparison.OrdinalIgnoreCase);
        if (name == "category")
            return string.Equals(armor.Field("category"), node.Value.Trim(), StringComparison.OrdinalIgnoreCase);
        return false;
    }

    private static decimal ArmorModRefund(CharacterNode armor)
    {
        decimal total = 0;
        foreach (CharacterNode mod in armor.Children("armormods", "armormod"))
        {
            if (mod.Field("included") == "True")
                continue;
            total += ArmorModPrice(armor, mod);
        }
        return total;
    }

    private static decimal ArmorModPrice(CharacterNode armor, CharacterNode mod)
    {
        if (mod.Field("included") == "True")
            return 0;
        string cost = ArmorModCostText(armor, mod.Field("cost"));
        return CyberwareFormula(cost, (int)DecimalOf(mod.Field("rating")));
    }

    private static void AddGear(List<string> lines, CharacterNode gear, string indent)
    {
        lines.Add(indent + Join(gear, "category", "qty", "rating"));
        foreach (CharacterNode child in gear.Children("children", "gear"))
            AddGear(lines, child, indent + "    ");
    }

    private static void AddWeapon(List<string> lines, CharacterNode weapon, string indent)
    {
        lines.Add(indent + Join(weapon, "category", "damage", "ap", "mode", "ammo"));
        foreach (CharacterNode accessory in weapon.Children("accessories", "accessory"))
            lines.Add(indent + "    " + accessory.Field("name"));
        foreach (CharacterNode underbarrel in weapon.Children("underbarrel", "weapon"))
            AddWeapon(lines, underbarrel, indent + "    ");
    }

    private static void AddArmor(List<string> lines, CharacterNode armor, string indent)
    {
        lines.Add(indent + Join(armor, "category", "armor"));
        foreach (CharacterNode mod in armor.Children("armormods", "armormod"))
            lines.Add(indent + "    " + mod.Field("name"));
        foreach (CharacterNode gear in armor.Children("gears", "gear"))
            AddGear(lines, gear, indent + "    ");
    }

    private static void AddVehicle(List<string> lines, CharacterNode vehicle, string indent)
    {
        lines.Add(indent + Join(vehicle, "category"));
        foreach (CharacterNode mod in vehicle.Children("mods", "mod"))
            lines.Add(indent + "    " + mod.Field("name"));
        foreach (CharacterNode gear in vehicle.Children("gears", "gear"))
            AddGear(lines, gear, indent + "    ");
        foreach (CharacterNode weapon in vehicle.Children("weapons", "weapon"))
            AddWeapon(lines, weapon, indent + "    ");
    }

    private sealed class CyberwareInfo
    {
        public string Id = string.Empty;
        public string Name = string.Empty;
        public string Category = string.Empty;
        public string Ess = string.Empty;
        public string Capacity = string.Empty;
        public string Avail = string.Empty;
        public string Cost = string.Empty;
        public string Weight = string.Empty;
        public string Source = string.Empty;
        public string Page = string.Empty;
        public string Mounts = string.Empty;
        public string Plugs = string.Empty;
        public string Blocks = string.Empty;
        public string Forced = string.Empty;
        public string MinRating = string.Empty;
        public string MaxRating = string.Empty;
        public string RatingLabel = string.Empty;
        public string Subsystems = string.Empty;
        public string ForceGrade = string.Empty;
        public string DeviceRating = string.Empty;
        public bool AddToParentEss;
        public bool AddToParentCapacity;
        public bool Geneware;
        public bool NeedsExtra;
        public bool Bioware;
        public bool RequiresParent;
        public bool AllowsGear;
        public string GearCategories = string.Empty;
        public string GearNames = string.Empty;
        public List<string> BannedGrades = new List<string>();
    }

    private sealed class CyberwareGrade
    {
        public string Name = string.Empty;
        public decimal Ess = 1;
        public decimal Cost = 1;
    }

    private sealed class CyberwareRow
    {
        public bool Header;
        public string Text = string.Empty;
        public CharacterNode Ware;
    }

    private static List<CyberwareInfo> _cyberware;
    private static List<CyberwareGrade> _cyberwareGrades;
    private static List<CyberwareGrade> _biowareGrades;
    private static List<string> _cyberwareCategories;
    private static List<string> _biowareCategories;

    private void ShowCyberwares(CharacterFile character, Action refresh)
    {
        ListBox list = this.FindControl<ListBox>("CyberwareList");
        list.ItemTemplate = new FuncDataTemplate<CyberwareRow>((item, _) =>
        {
            if (item == null)
                return new Panel();
            if (item.Header)
                return new TextBlock { Text = item.Text, FontWeight = FontWeight.Bold, Margin = new Thickness(0, 8, 0, 2) };
            return CyberwareLine(character, item.Ware, list, refresh);
        });
        BindCyberwares(list, character);
        this.FindControl<Button>("AddCyberware").Click += async (_, __) => await AddWare(character, list, refresh, false);
        this.FindControl<Button>("AddBioware").Click += async (_, __) => await AddWare(character, list, refresh, true);
    }

    private async Task AddWare(CharacterFile character, ListBox list, Action refresh, bool bioware)
    {
        LoadCyberware();
        string title = bioware ? "Bioware" : "Cyberware";
        List<CatalogItem> categories = new List<CatalogItem>();
        foreach (string category in bioware ? _biowareCategories : _cyberwareCategories)
        {
            if (!CyberwareCategoryAvailable(character, category, bioware))
                continue;
            categories.Add(new CatalogItem { Name = category });
        }
        CatalogItem categoryChoice = await AskCatalog("Category", categories);
        if (categoryChoice == null)
            return;
        List<CatalogItem> choices = new List<CatalogItem>();
        foreach (CyberwareInfo info in _cyberware)
        {
            if (info.RequiresParent || info.Bioware != bioware || info.Category != categoryChoice.Name)
                continue;
            if (GradesFor(character, info).Count == 0)
                continue;
            choices.Add(new CatalogItem { Id = info.Id, Name = info.Name, Source = info.Source, Page = info.Page });
        }
        choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
        CatalogItem chosen = await AskCatalog(title, choices);
        if (chosen == null)
            return;
        CyberwareInfo selected = null;
        foreach (CyberwareInfo info in _cyberware)
        {
            if (info.Bioware == bioware && (info.Id == chosen.Id || info.Name == chosen.Name))
            {
                selected = info;
                break;
            }
        }
        if (selected == null)
            return;
        List<CatalogItem> gradeChoices = new List<CatalogItem>();
        foreach (CyberwareGrade grade in GradesFor(character, selected))
            gradeChoices.Add(new CatalogItem { Name = grade.Name });
        CatalogItem gradeChoice = await AskCatalog("Grade", gradeChoices);
        if (gradeChoice == null)
            return;
        int rating = 0;
        int maxRating = Count(selected.MaxRating);
        if (maxRating > 0)
        {
            int minRating = Count(selected.MinRating);
            if (minRating <= 0)
                minRating = 1;
            decimal? picked = await AskNumber(selected.RatingLabel.Length == 0 ? "Rating" : selected.RatingLabel, selected.Name, minRating, maxRating, minRating, true);
            if (!picked.HasValue)
                return;
            rating = (int)picked.Value;
        }
        string extra = string.Empty;
        if (selected.NeedsExtra)
        {
            extra = await AskText(title, selected.Name);
            if (extra == null)
                return;
        }
        string cost = selected.Cost;
        if (cost.StartsWith("Variable(", StringComparison.Ordinal) && cost.EndsWith(")"))
        {
            string span = cost.Substring("Variable(".Length, cost.Length - "Variable(".Length - 1);
            int hyphen = span.IndexOf('-');
            decimal minimum = 0;
            decimal maximum = 1000000;
            if (hyphen >= 0)
            {
                minimum = DecimalOf(span.Substring(0, hyphen));
                maximum = DecimalOf(span.Substring(hyphen + 1));
            }
            else
                minimum = DecimalOf(span);
            if (maximum > 1000000)
                maximum = 1000000;
            decimal? picked = await AskNumber("Cost", selected.Name, minimum, maximum, minimum, false);
            if (!picked.HasValue)
                return;
            cost = PointText(picked.Value);
        }
        if (character.AddCyberware(selected.Id, selected.Name, selected.Category, selected.Ess, selected.Capacity, selected.Avail, cost, selected.Weight, selected.Source, selected.Page, selected.Mounts, selected.Plugs, selected.Blocks, selected.Forced, rating, selected.MinRating, selected.MaxRating, selected.RatingLabel, selected.Subsystems, gradeChoice.Name, extra, selected.ForceGrade, selected.AddToParentEss, selected.AddToParentCapacity, selected.Geneware, selected.DeviceRating, bioware ? "Bioware" : "Cyberware") == null)
            return;
        CharacterNode added = null;
        foreach (CharacterNode ware in character.Cyberwares)
            added = ware;
        if (added != null)
        {
            SpendNuyen(character, -CyberwareNuyen(added), null);
            AdjustEssence(character, -CyberwareEssence(added));
        }
        if (refresh != null)
            refresh();
        BindCyberwares(list, character);
    }

    private Control CyberwareLine(CharacterFile character, CharacterNode ware, ListBox list, Action refresh)
    {
        bool removable = ware.Field("forced").Length == 0;
        StackPanel body = new StackPanel { Margin = new Thickness(ware.Element != null && ware.Element.Parent != null && ware.Element.Parent.Name.LocalName == "children" ? 16 : 0, 2, 0, 0) };
        Grid head = new Grid { ColumnDefinitions = ColumnDefinitions.Parse(removable ? "*,Auto,72" : "*,Auto") };
        AddCell(head, new TextBlock { Text = CyberwareText(ware), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 0);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 8, 0) };
        CharacterNode capturedWare = ware;
        if (WareAllowsGear(ware))
        {
            Button gearButton = new Button { Content = "Gear", VerticalAlignment = VerticalAlignment.Center };
            gearButton.Click += async (_, __) => await PickCyberwareGear(character, capturedWare, list, refresh);
            buttons.Children.Add(gearButton);
        }
        Button plugin = new Button { Content = "Plugin", VerticalAlignment = VerticalAlignment.Center };
        plugin.Click += async (_, __) => await PickCyberwarePlugin(character, capturedWare, list, refresh);
        buttons.Children.Add(plugin);
        AddCell(head, buttons, 1);
        if (removable)
        {
            Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
            CharacterNode captured = ware;
            remove.Click += (_, __) =>
            {
                decimal nuyen = CyberwareNuyen(captured);
                decimal essence = CyberwareEssence(captured);
                if (captured.Element.Parent != null)
                    captured.Element.Remove();
                SpendNuyen(character, nuyen, null);
                AdjustEssence(character, essence);
                if (refresh != null)
                    refresh();
                BindCyberwares(list, character);
            };
            AddCell(head, remove, 2);
        }
        body.Children.Add(head);
        foreach (CharacterNode child in ware.Children("children", "cyberware"))
            body.Children.Add(CyberwareLine(character, child, list, refresh));
        foreach (CharacterNode gear in ware.Children("gears", "gear"))
            body.Children.Add(WareGearLine(character, gear, list, refresh));
        return body;
    }

    private static Control WareGearLine(CharacterFile character, CharacterNode gear, ListBox list, Action refresh)
    {
        bool included = gear.Field("included") == "True";
        string nested = GearChildren(gear, "    ");
        StackPanel body = new StackPanel { Margin = new Thickness(16, 2, 0, 0) };
        if (included)
        {
            body.Children.Add(new TextBlock { Text = GearText(gear), TextWrapping = TextWrapping.Wrap });
            if (nested.Length > 0)
                body.Children.Add(new TextBlock { Text = nested, TextWrapping = TextWrapping.Wrap });
            return body;
        }
        Grid row = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,72") };
        StackPanel text = new StackPanel();
        text.Children.Add(new TextBlock { Text = GearText(gear), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        if (nested.Length > 0)
            text.Children.Add(new TextBlock { Text = nested, TextWrapping = TextWrapping.Wrap });
        AddCell(row, text, 0);
        Button remove = new Button { Content = "Remove", VerticalAlignment = VerticalAlignment.Center };
        CharacterNode captured = gear;
        remove.Click += (_, __) =>
        {
            decimal nuyen = CreationGear(captured);
            if (captured.Element.Parent != null)
                captured.Element.Remove();
            SpendNuyen(character, nuyen, null);
            if (refresh != null)
                refresh();
            BindCyberwares(list, character);
        };
        AddCell(row, remove, 1);
        body.Children.Add(row);
        return body;
    }

    private static bool WareAllowsGear(CharacterNode ware)
    {
        LoadCyberware();
        CyberwareInfo info = WareCatalog(ware);
        return info != null && info.AllowsGear;
    }

    private static CyberwareInfo WareCatalog(CharacterNode ware)
    {
        string id = ware.Field("sourceid");
        if (id.Length == 0 || _cyberware == null)
            return null;
        bool bioware = ware.Field("improvementsource") == "Bioware";
        foreach (CyberwareInfo info in _cyberware)
        {
            if (info.Id == id && info.Bioware == bioware)
                return info;
        }
        return null;
    }

    private async Task PickCyberwareGear(CharacterFile character, CharacterNode ware, ListBox list, Action refresh)
    {
        LoadGear();
        LoadCyberware();
        CyberwareInfo parent = WareCatalog(ware);
        if (parent == null || !parent.AllowsGear)
            return;
        string capacity = ware.Field("capacity");
        bool bracketsOnly = capacity.IndexOf('[') < 0 || capacity.IndexOf("/[", StringComparison.Ordinal) >= 0;
        decimal remaining = WareCapacityRoom(ware) - WareCapacityUsed(ware);
        List<string> categories = new List<string>();
        foreach (GearInfo info in _gear)
        {
            if (!WareGearListed(parent, info) || !WareGearShape(bracketsOnly, info))
                continue;
            int sample = Count(info.MinRating);
            if (sample <= 0 && Count(info.MaxRating) > 0)
                sample = 1;
            if (WareGearQuantityCap(info, sample, remaining) < 1)
                continue;
            if (info.Category.Length > 0 && !categories.Contains(info.Category))
                categories.Add(info.Category);
        }
        if (categories.Count == 0)
        {
            await VehicleNotice("No gear fits this piece.", "Gear");
            return;
        }
        List<CatalogItem> categoryChoices = new List<CatalogItem>();
        foreach (string category in categories)
            categoryChoices.Add(new CatalogItem { Name = category });
        CatalogItem categoryChoice = await AskCatalog("Category", categoryChoices);
        if (categoryChoice == null)
            return;
        List<CatalogItem> choices = new List<CatalogItem>();
        foreach (GearInfo info in _gear)
        {
            if (info.Category != categoryChoice.Name || !WareGearListed(parent, info) || !WareGearShape(bracketsOnly, info))
                continue;
            int sample = Count(info.MinRating);
            if (sample <= 0 && Count(info.MaxRating) > 0)
                sample = 1;
            if (WareGearQuantityCap(info, sample, remaining) < 1)
                continue;
            choices.Add(new CatalogItem { Id = info.Id, Name = info.Name, Source = info.Source, Page = info.Page });
        }
        choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
        CatalogItem chosen = await AskCatalog("Gear", choices);
        if (chosen == null)
            return;
        GearInfo selected = null;
        foreach (GearInfo info in _gear)
        {
            if (info.Id == chosen.Id)
            {
                selected = info;
                break;
            }
        }
        if (selected == null)
            return;
        GearChoice choice = await FinishGearChoice(selected, rating => WareGearQuantityCap(selected, rating, remaining));
        if (choice == null)
            return;
        CharacterNode existing = MatchingAmmo(ware, "gears", "gear", selected, choice.Extra, choice.Rating, choice.Cost);
        if (existing != null)
        {
            decimal before = GearNuyen(existing);
            decimal qty = DecimalOf(existing.Field("qty"));
            if (qty == 0)
                qty = 1;
            existing.SetField("qty", PointText(qty + choice.Quantity));
            SpendNuyen(character, before - GearNuyen(existing), null);
            if (refresh != null)
                refresh();
            BindCyberwares(list, character);
            return;
        }
        decimal costFor = selected.CostFor <= 0 ? 1 : selected.CostFor;
        CharacterNode added = character.AddGearChild(ware, selected.Id, selected.Name, selected.Category, choice.Rating, selected.MinRating, selected.MaxRating, choice.Quantity, costFor, choice.Cost, selected.Capacity, selected.ArmorCapacity, selected.Avail, selected.Weight, choice.Extra, selected.Source, selected.Page, selected.AmmoFor, "gears");
        if (added == null)
            return;
        SpendNuyen(character, -CreationGear(added), null);
        if (refresh != null)
            refresh();
        BindCyberwares(list, character);
    }

    private static bool WareGearListed(CyberwareInfo parent, GearInfo gear)
    {
        bool categories = parent.GearCategories.Length > 0;
        bool names = parent.GearNames.Length > 0;
        if (!categories && !names)
            return false;
        if (categories && !ListHas(parent.GearCategories, gear.Category))
            return false;
        if (names && !ListHas(parent.GearNames, gear.Name))
            return false;
        return true;
    }

    private static bool ListHas(string list, string value)
    {
        if (list == null || value == null || value.Length == 0)
            return false;
        foreach (string part in list.Split(','))
        {
            if (part == value)
                return true;
        }
        return false;
    }

    private static bool WareGearShape(bool bracketsOnly, GearInfo gear)
    {
        if (!bracketsOnly || gear.Category == "Custom")
            return true;
        return gear.Capacity.IndexOf('[') >= 0;
    }

    private static decimal WareGearQuantityCap(GearInfo gear, int rating, decimal remaining)
    {
        decimal each = WareCapacityCost(gear.Capacity, rating);
        if (each <= 0)
            return 10000;
        if (remaining < each)
            return 0;
        return decimal.Floor(remaining / each);
    }

    private async Task PickCyberwarePlugin(CharacterFile character, CharacterNode parent, ListBox list, Action refresh)
    {
        LoadCyberware();
        bool bioware = parent.Field("improvementsource") == "Bioware";
        string title = bioware ? "Bioware" : "Cyberware";
        decimal remaining = WareCapacityRoom(parent) - WareCapacityUsed(parent);
        List<string> categories = new List<string>();
        foreach (CyberwareInfo info in _cyberware)
        {
            if (!CyberwarePluginAllowed(parent, info, bioware, remaining))
                continue;
            if (info.Category.Length > 0 && !categories.Contains(info.Category))
                categories.Add(info.Category);
        }
        if (categories.Count == 0)
        {
            await VehicleNotice("No plugins fit this piece.", title);
            return;
        }
        List<CatalogItem> categoryChoices = new List<CatalogItem>();
        foreach (string category in categories)
            categoryChoices.Add(new CatalogItem { Name = category });
        CatalogItem categoryChoice = await AskCatalog("Category", categoryChoices);
        if (categoryChoice == null)
            return;
        List<CatalogItem> choices = new List<CatalogItem>();
        foreach (CyberwareInfo info in _cyberware)
        {
            if (info.Category != categoryChoice.Name || !CyberwarePluginAllowed(parent, info, bioware, remaining))
                continue;
            choices.Add(new CatalogItem { Id = info.Id, Name = info.Name, Source = info.Source, Page = info.Page });
        }
        choices.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
        CatalogItem chosen = await AskCatalog(title, choices);
        if (chosen == null)
            return;
        CyberwareInfo selected = null;
        foreach (CyberwareInfo info in _cyberware)
        {
            if (info.Bioware == bioware && info.Id == chosen.Id)
            {
                selected = info;
                break;
            }
        }
        if (selected == null)
            return;
        string grade = CyberwarePluginGrade(parent, selected);
        int rating = 0;
        int maxRating = Count(selected.MaxRating);
        if (maxRating > 0)
        {
            int minRating = Count(selected.MinRating);
            if (minRating <= 0)
                minRating = 1;
            decimal? picked = await AskNumber(selected.RatingLabel.Length == 0 ? "Rating" : selected.RatingLabel, selected.Name, minRating, maxRating, minRating, true);
            if (!picked.HasValue)
                return;
            rating = (int)picked.Value;
            if (WareCapacityCost(selected.Capacity, rating) > WareCapacityRoom(parent) - WareCapacityUsed(parent))
                return;
        }
        string extra = string.Empty;
        if (selected.NeedsExtra)
        {
            extra = await AskText(title, selected.Name);
            if (extra == null)
                return;
        }
        string cost = selected.Cost;
        if (cost.StartsWith("Variable(", StringComparison.Ordinal) && cost.EndsWith(")"))
        {
            string span = cost.Substring("Variable(".Length, cost.Length - "Variable(".Length - 1);
            int hyphen = span.IndexOf('-');
            decimal minimum = 0;
            decimal maximum = 1000000;
            if (hyphen >= 0)
            {
                minimum = DecimalOf(span.Substring(0, hyphen));
                maximum = DecimalOf(span.Substring(hyphen + 1));
            }
            else
                minimum = DecimalOf(span);
            if (maximum > 1000000)
                maximum = 1000000;
            decimal? picked = await AskNumber("Cost", selected.Name, minimum, maximum, minimum, false);
            if (!picked.HasValue)
                return;
            cost = PointText(picked.Value);
        }
        CharacterNode added = character.AddCyberwareChild(parent, selected.Id, selected.Name, selected.Category, selected.Ess, selected.Capacity, selected.Avail, cost, selected.Weight, selected.Source, selected.Page, selected.Mounts, selected.Plugs, selected.Blocks, selected.Forced, rating, selected.MinRating, selected.MaxRating, selected.RatingLabel, selected.Subsystems, grade, extra, selected.ForceGrade, selected.AddToParentEss, selected.AddToParentCapacity, selected.Geneware, selected.DeviceRating, bioware ? "Bioware" : "Cyberware");
        if (added == null)
            return;
        SpendNuyen(character, -CyberwareNuyen(added), null);
        AdjustEssence(character, -CyberwareEssence(added));
        if (refresh != null)
            refresh();
        BindCyberwares(list, character);
    }

    private static bool CyberwarePluginAllowed(CharacterNode parent, CyberwareInfo info, bool bioware, decimal remaining)
    {
        if (info.Bioware != bioware || info.Plugs.Length > 0)
            return false;
        if (!info.RequiresParent && info.Capacity.IndexOf('[') < 0)
            return false;
        if (!CyberwarePluginGradeAllowed(info, CyberwarePluginGrade(parent, info)))
            return false;
        int sample = Count(info.MinRating);
        if (sample <= 0 && Count(info.MaxRating) > 0)
            sample = 1;
        return WareCapacityCost(info.Capacity, sample) <= remaining;
    }

    private static string CyberwarePluginGrade(CharacterNode parent, CyberwareInfo info)
    {
        if (info.ForceGrade == "None")
            return "None";
        if (info.ForceGrade.Length > 0)
            return info.ForceGrade;
        return parent.Field("grade");
    }

    private static bool CyberwarePluginGradeAllowed(CyberwareInfo info, string grade)
    {
        if (grade.Length == 0 || info.BannedGrades.Contains(grade))
            return false;
        List<CyberwareGrade> grades = info.Bioware ? _biowareGrades : _cyberwareGrades;
        foreach (CyberwareGrade known in grades)
        {
            if (known.Name == grade)
                return true;
        }
        return false;
    }

    private static decimal WareCapacityRoom(CharacterNode ware)
    {
        string capacity = ware.Field("capacity");
        int rating = Count(ware.Field("rating"));
        int slash = capacity.IndexOf("/[", StringComparison.Ordinal);
        if (slash < 0 && capacity.IndexOf('[') >= 0)
            return 0;
        string text = slash >= 0 ? capacity.Substring(0, slash) : capacity;
        return CyberwareFormula(text, rating);
    }

    private static decimal WareCapacityUsed(CharacterNode ware)
    {
        decimal used = 0;
        foreach (CharacterNode child in ware.Children("children", "cyberware"))
            used += WareCapacityCost(child.Field("capacity"), Count(child.Field("rating")));
        foreach (CharacterNode gear in ware.Children("gears", "gear"))
        {
            if (gear.Field("included") == "True")
                continue;
            decimal qty = DecimalOf(gear.Field("qty"));
            if (qty == 0)
                qty = 1;
            string capacity = gear.Field("capacity");
            if (capacity.Length == 0)
            {
                GearInfo info = GearCatalog(gear);
                if (info != null)
                    capacity = info.Capacity;
            }
            used += WareCapacityCost(capacity, Count(gear.Field("rating"))) * qty;
        }
        return used;
    }

    private static decimal WareCapacityCost(string capacity, int rating)
    {
        if (capacity == null || capacity.Length == 0 || capacity.IndexOf("[*]", StringComparison.Ordinal) >= 0)
            return 0;
        int slash = capacity.IndexOf("/[", StringComparison.Ordinal);
        string text = slash >= 0 ? capacity.Substring(slash + 2) : capacity;
        if (slash < 0)
        {
            if (!text.StartsWith("[", StringComparison.Ordinal))
                return 0;
            text = text.Substring(1);
        }
        int end = text.LastIndexOf(']');
        if (end >= 0)
            text = text.Substring(0, end);
        if (text == "*")
            return 0;
        return CyberwareFormula(text, rating);
    }

    private static void BindCyberwares(ListBox list, CharacterFile character)
    {
        LoadCyberware();
        AvaloniaList<CyberwareRow> items = new AvaloniaList<CyberwareRow>();
        List<CharacterNode> remaining = new List<CharacterNode>(character.Cyberwares);
        foreach (string category in _cyberwareCategories)
            AddCyberwareGroup(items, remaining, category);
        foreach (string category in _biowareCategories)
            AddCyberwareGroup(items, remaining, category);
        while (remaining.Count > 0)
        {
            string category = remaining[0].Field("category");
            AddCyberwareGroup(items, remaining, category.Length == 0 ? "Other" : category);
        }
        list.ItemsSource = items;
    }

    private static void AddCyberwareGroup(AvaloniaList<CyberwareRow> items, List<CharacterNode> remaining, string category)
    {
        List<CharacterNode> matched = new List<CharacterNode>();
        for (int i = remaining.Count - 1; i >= 0; i--)
        {
            if (remaining[i].Field("category") != category)
                continue;
            matched.Add(remaining[i]);
            remaining.RemoveAt(i);
        }
        if (matched.Count == 0)
            return;
        matched.Sort((left, right) => string.Compare(CyberwareText(left), CyberwareText(right), StringComparison.CurrentCultureIgnoreCase));
        items.Add(new CyberwareRow { Header = true, Text = category });
        foreach (CharacterNode ware in matched)
            items.Add(new CyberwareRow { Ware = ware });
    }

    private static bool CyberwareCategoryAvailable(CharacterFile character, string category, bool bioware)
    {
        foreach (CyberwareInfo info in _cyberware)
        {
            if (!info.RequiresParent && info.Bioware == bioware && info.Category == category && GradesFor(character, info).Count > 0)
                return true;
        }
        return false;
    }

    private static string CyberwareText(CharacterNode ware)
    {
        StringBuilder line = new StringBuilder(ware.Field("name"));
        string extra = ware.Field("extra");
        if (extra.Length > 0)
        {
            line.Append(" (");
            line.Append(extra);
            line.Append(')');
        }
        string grade = ware.Field("grade");
        if (grade.Length > 0)
        {
            line.Append("  ");
            line.Append(grade);
        }
        if (Count(ware.Field("rating")) > 0)
        {
            line.Append("  ");
            line.Append(ware.Field("rating"));
        }
        bool nested = ware.Element.Parent != null && ware.Element.Parent.Name.LocalName == "children";
        if (!nested || ware.Field("addtoparentess") == "True")
        {
            line.Append("  ");
            line.Append(PointText(CyberwareEssence(ware)));
        }
        return line.ToString();
    }

    private static string CyberwareChildren(CharacterNode ware, string indent)
    {
        StringBuilder text = new StringBuilder();
        foreach (CharacterNode child in ware.Children("children", "cyberware"))
        {
            if (text.Length > 0)
                text.Append('\n');
            text.Append(indent);
            text.Append(CyberwareText(child));
            string nested = CyberwareChildren(child, indent + "    ");
            if (nested.Length > 0)
            {
                text.Append('\n');
                text.Append(nested);
            }
        }
        foreach (CharacterNode gear in ware.Children("gears", "gear"))
        {
            if (text.Length > 0)
                text.Append('\n');
            text.Append(indent);
            text.Append(gear.Field("name"));
        }
        return text.ToString();
    }

    private static decimal CyberwareNuyen(CharacterNode ware)
    {
        CyberwareGrade grade = FindGrade(ware);
        decimal cost = CyberwareFormula(ware.Field("cost"), Count(ware.Field("rating")));
        if (grade != null)
            cost *= grade.Cost;
        foreach (CharacterNode child in ware.Children("children", "cyberware"))
        {
            if (child.Field("capacity") == "[*]")
                continue;
            cost += CyberwareNuyen(child);
        }
        foreach (CharacterNode gear in ware.Children("gears", "gear"))
            cost += CreationGear(gear);
        return cost;
    }

    private static decimal CyberwareEssence(CharacterNode ware)
    {
        if (ware.Field("parentid").Length > 0 && ware.Field("addtoparentess") != "True")
            return 0;
        CyberwareGrade grade = FindGrade(ware);
        decimal essence = CyberwareFormula(ware.Field("ess"), Count(ware.Field("rating")));
        if (grade != null)
            essence *= grade.Ess;
        essence = decimal.Round(essence, 2, MidpointRounding.AwayFromZero);
        foreach (CharacterNode child in ware.Children("children", "cyberware"))
        {
            if (child.Field("addtoparentess") == "True")
                essence += CyberwareEssence(child);
        }
        return essence;
    }

    private static CyberwareGrade FindGrade(CharacterNode ware)
    {
        LoadCyberware();
        string name = ware.Field("grade");
        List<CyberwareGrade> grades = ware.Field("improvementsource") == "Bioware" ? _biowareGrades : _cyberwareGrades;
        foreach (CyberwareGrade grade in grades)
        {
            if (grade.Name == name)
                return grade;
        }
        return null;
    }

    private static void AdjustEssence(CharacterFile character, decimal delta)
    {
        if (delta == 0)
            return;
        decimal current = DecimalOf(character.TotalEssence);
        if (character.TotalEssence.Length == 0)
        {
            foreach (CharacterNode attribute in character.Attributes)
            {
                if (attribute.Field("name") != "ESS")
                    continue;
                current = DecimalOf(attribute.Field("metatypemax"));
                break;
            }
        }
        character.SetField("totaless", (current + delta).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
    }

    private static List<CyberwareGrade> GradesFor(CharacterFile character, CyberwareInfo info)
    {
        LoadCyberware();
        List<CyberwareGrade> source = info.Bioware ? _biowareGrades : _cyberwareGrades;
        bool adapsin = !info.Bioware && HasWare(character, "Adapsin");
        bool burnout = false;
        foreach (CharacterNode quality in character.Qualities)
        {
            if (quality.Field("name") == "The Burnout's Way")
                burnout = true;
        }
        List<CyberwareGrade> grades = new List<CyberwareGrade>();
        foreach (CyberwareGrade grade in source)
        {
            if (info.ForceGrade == "None")
            {
                if (grade.Name == "None")
                    grades.Add(grade);
                continue;
            }
            if (grade.Name == "None")
                continue;
            if (info.ForceGrade.Length > 0 && grade.Name != info.ForceGrade && (info.Bioware || grade.Name != info.ForceGrade + " (Adapsin)"))
                continue;
            if (info.BannedGrades.Contains(grade.Name))
                continue;
            bool isAdapsin = grade.Name.IndexOf("(Adapsin)", StringComparison.Ordinal) >= 0;
            bool isBurnout = grade.Name.IndexOf("Burnout's Way", StringComparison.Ordinal) >= 0;
            if (info.Bioware)
            {
                if (isAdapsin)
                    continue;
            }
            else if (adapsin)
            {
                if (!isAdapsin && GradeReplaced(grade.Name, "(Adapsin)", source))
                    continue;
            }
            else if (isAdapsin)
                continue;
            if (burnout)
            {
                if (!isBurnout && GradeReplaced(grade.Name, "Burnout's Way", source))
                    continue;
            }
            else if (isBurnout)
                continue;
            if (!character.Created && GradeBanned(grade.Name))
                continue;
            grades.Add(grade);
        }
        return grades;
    }

    private static bool GradeReplaced(string name, string marker, List<CyberwareGrade> grades)
    {
        foreach (CyberwareGrade other in grades)
        {
            if (other.Name.IndexOf(marker, StringComparison.Ordinal) >= 0 && other.Name.IndexOf(name, StringComparison.Ordinal) >= 0)
                return true;
        }
        return false;
    }

    private static bool GradeBanned(string name)
    {
        return name.IndexOf("Betaware", StringComparison.Ordinal) >= 0
            || name.IndexOf("Deltaware", StringComparison.Ordinal) >= 0
            || name.IndexOf("Gammaware", StringComparison.Ordinal) >= 0;
    }

    private static bool HasWare(CharacterFile character, string name)
    {
        foreach (CharacterNode ware in character.Cyberwares)
        {
            if (WareNamed(ware, name))
                return true;
        }
        return false;
    }

    private static bool WareNamed(CharacterNode ware, string name)
    {
        if (ware.Field("name") == name)
            return true;
        foreach (CharacterNode child in ware.Children("children", "cyberware"))
        {
            if (WareNamed(child, name))
                return true;
        }
        return false;
    }

    private static decimal CyberwareFormula(string formula, int rating)
    {
        if (string.IsNullOrWhiteSpace(formula))
            return 0;
        string text = formula.Trim();
        int fixedAt = text.IndexOf("FixedValues(", StringComparison.Ordinal);
        if (fixedAt >= 0)
        {
            int start = fixedAt + "FixedValues(".Length;
            int end = text.IndexOf(')', start);
            if (end > start)
            {
                string[] parts = text.Substring(start, end - start).Split(',');
                int index = rating - 1;
                if (index < 0)
                    index = 0;
                if (index >= parts.Length)
                    index = parts.Length - 1;
                text = text.Substring(0, fixedAt) + parts[index].Trim() + text.Substring(end + 1);
            }
        }
        text = text.Replace("Rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture));
        int indexIn = 0;
        decimal value = EvalAdd(text, ref indexIn);
        return indexIn >= text.Length ? value : 0;
    }

    private static decimal EvalAdd(string text, ref int index)
    {
        decimal value = EvalMul(text, ref index);
        while (index < text.Length)
        {
            EvalSkip(text, ref index);
            if (index >= text.Length || (text[index] != '+' && text[index] != '-'))
                break;
            char op = text[index++];
            decimal right = EvalMul(text, ref index);
            value = op == '+' ? value + right : value - right;
        }
        return value;
    }

    private static decimal EvalMul(string text, ref int index)
    {
        decimal value = EvalPrimary(text, ref index);
        while (index < text.Length)
        {
            EvalSkip(text, ref index);
            if (index >= text.Length || (text[index] != '*' && text[index] != '/'))
                break;
            char op = text[index++];
            decimal right = EvalPrimary(text, ref index);
            if (op == '*')
                value *= right;
            else if (right != 0)
                value /= right;
        }
        return value;
    }

    private static decimal EvalPrimary(string text, ref int index)
    {
        EvalSkip(text, ref index);
        if (index >= text.Length)
            return 0;
        if (text[index] == '+')
        {
            index++;
            return EvalPrimary(text, ref index);
        }
        if (text[index] == '-')
        {
            index++;
            return -EvalPrimary(text, ref index);
        }
        if (text[index] == '(')
        {
            index++;
            decimal value = EvalAdd(text, ref index);
            EvalSkip(text, ref index);
            if (index < text.Length && text[index] == ')')
                index++;
            return value;
        }
        int start = index;
        while (index < text.Length && (char.IsDigit(text[index]) || text[index] == '.'))
            index++;
        if (start == index)
        {
            index = text.Length;
            return 0;
        }
        return DecimalOf(text.Substring(start, index - start));
    }

    private static void EvalSkip(string text, ref int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
            index++;
    }

    private async Task<decimal?> AskNumber(string title, string prompt, decimal minimum, decimal maximum, decimal start, bool integer)
    {
        Window dialog = new Window
        {
            Title = title,
            Width = 320,
            Height = 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };
        NumericUpDown number = new NumericUpDown
        {
            Minimum = minimum,
            Maximum = maximum,
            Value = start,
            Increment = 1,
            FormatString = integer ? "0" : "0.##",
            MinWidth = 88
        };
        Button add = new Button { Content = "Add", MinWidth = 72 };
        Button cancel = new Button { Content = "Cancel", MinWidth = 72 };
        add.Click += (_, __) => dialog.Close(true);
        cancel.Click += (_, __) => dialog.Close(false);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        buttons.Children.Add(cancel);
        buttons.Children.Add(add);
        StackPanel panel = new StackPanel { Margin = new Thickness(12), Spacing = 12 };
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        line.Children.Add(new TextBlock { Text = prompt, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(new TextBlock { Text = PointText(start), FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center, MinWidth = 28 });
        TextBlock shown = (TextBlock)line.Children[1];
        number.ValueChanged += (_, __) =>
        {
            if (number.Value.HasValue)
                shown.Text = PointText(number.Value.Value);
        };
        line.Children.Add(number);
        panel.Children.Add(line);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        object result = await dialog.ShowDialog<object>(this);
        if (!(result is bool accepted) || !accepted || !number.Value.HasValue)
            return null;
        return number.Value.Value;
    }

    private static void LoadCyberware()
    {
        if (_cyberware != null)
            return;
        _cyberware = new List<CyberwareInfo>();
        _cyberwareGrades = new List<CyberwareGrade>();
        _biowareGrades = new List<CyberwareGrade>();
        _cyberwareCategories = new List<string>();
        _biowareCategories = new List<string>();
        LoadWareFile("cyberware.xml", "cyberwares", "cyberware", false, _cyberwareGrades, _cyberwareCategories);
        LoadWareFile("bioware.xml", "biowares", "bioware", true, _biowareGrades, _biowareCategories);
    }

    private static void LoadWareFile(string file, string containerName, string itemName, bool bioware, List<CyberwareGrade> grades, List<string> categories)
    {
        string path = DataFilePath(file);
        if (path.Length == 0)
            return;
        XElement root = XDocument.Load(path).Root;
        if (root == null)
            return;
        XElement gradeRoot = root.Element("grades");
        if (gradeRoot != null)
        {
            foreach (XElement grade in gradeRoot.Elements("grade"))
            {
                string name = grade.Element("name")?.Value ?? string.Empty;
                if (name.Length == 0)
                    continue;
                grades.Add(new CyberwareGrade
                {
                    Name = name,
                    Ess = DecimalOf(grade.Element("ess")?.Value),
                    Cost = DecimalOf(grade.Element("cost")?.Value)
                });
            }
        }
        XElement categoryRoot = root.Element("categories");
        if (categoryRoot != null)
        {
            foreach (XElement category in categoryRoot.Elements("category"))
            {
                if (category.Value.Length == 0 || category.Value == "Cybersuite")
                    continue;
                categories.Add(category.Value);
            }
        }
        XElement wares = root.Element(containerName);
        if (wares == null)
            return;
        foreach (XElement ware in wares.Elements(itemName))
        {
            string name = ware.Element("name")?.Value ?? string.Empty;
            string category = ware.Element("category")?.Value ?? string.Empty;
            if (name.Length == 0 || category.Length == 0 || category == "Cybersuite")
                continue;
            CyberwareInfo info = new CyberwareInfo
            {
                Id = ware.Element("id")?.Value ?? string.Empty,
                Name = name,
                Category = category,
                Ess = ware.Element("ess")?.Value ?? "0",
                Capacity = ware.Element("capacity")?.Value ?? string.Empty,
                Avail = ware.Element("avail")?.Value ?? string.Empty,
                Cost = ware.Element("cost")?.Value ?? "0",
                Weight = ware.Element("weight")?.Value ?? string.Empty,
                Source = ware.Element("source")?.Value ?? string.Empty,
                Page = ware.Element("page")?.Value ?? string.Empty,
                Mounts = ware.Element("modularmount")?.Value ?? string.Empty,
                Plugs = ware.Element("mountsto")?.Value ?? string.Empty,
                Blocks = ware.Element("blocksmounts")?.Value ?? string.Empty,
                Forced = ware.Element("forced")?.Value ?? string.Empty,
                MinRating = ware.Element("minrating")?.Value ?? string.Empty,
                MaxRating = ware.Element("rating")?.Value ?? string.Empty,
                RatingLabel = ware.Element("ratinglabel")?.Value ?? string.Empty,
                ForceGrade = ware.Element("forcegrade")?.Value ?? string.Empty,
                DeviceRating = ware.Element("devicerating")?.Value ?? string.Empty,
                AddToParentEss = ware.Element("addtoparentess") != null && ware.Element("addtoparentess").Value != "False",
                AddToParentCapacity = ware.Element("addtoparentcapacity") != null && ware.Element("addtoparentcapacity").Value != "False",
                Geneware = ware.Element("isgeneware") != null && ware.Element("isgeneware").Value != "False",
                Bioware = bioware,
                RequiresParent = ware.Element("requireparent") != null
            };
            XElement allowGear = ware.Element("allowgear");
            if (allowGear != null)
            {
                info.AllowsGear = true;
                info.GearCategories = JoinElements(allowGear, "gearcategory");
                info.GearNames = JoinElements(allowGear, "gearname");
            }
            XElement bonus = ware.Element("bonus");
            if (bonus != null)
            {
                foreach (XElement node in bonus.Descendants())
                {
                    if (node.Name.LocalName == "selecttext" || node.Name.LocalName == "selectattribute" || node.Name.LocalName == "selectskill")
                        info.NeedsExtra = true;
                }
            }
            XElement subsystems = ware.Element("allowsubsystems");
            if (subsystems != null)
            {
                StringBuilder names = new StringBuilder();
                foreach (XElement allowed in subsystems.Elements("category"))
                {
                    if (names.Length > 0)
                        names.Append(',');
                    names.Append(allowed.Value);
                }
                info.Subsystems = names.ToString();
            }
            XElement banned = ware.Element("bannedgrades");
            if (banned != null)
            {
                foreach (XElement bannedGrade in banned.Elements("grade"))
                {
                    if (bannedGrade.Value.Length > 0)
                        info.BannedGrades.Add(bannedGrade.Value);
                }
            }
            if (!categories.Contains(category))
                categories.Add(category);
            _cyberware.Add(info);
        }
    }
}
