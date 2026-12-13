using System;
using System.Collections.Generic;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Media;

namespace Chummer.AvaloniaForms;

public partial class CharacterWindow : Window
{
    public CharacterWindow(CharacterFile character)
    {
        AvaloniaXamlLoader.Load(this);

        string title = character.Alias.Length > 0 ? character.Alias : character.Name;
        Title = character.Created ? title + " — Career" : title + " — Create";

        TextBlock description = this.FindControl<TextBlock>("Description");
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

        TextBlock footer = this.FindControl<TextBlock>("Footer");
        footer.Text =
            "Karma " + character.Karma + "    Nuyen " + character.Nuyen + "\n" +
            "Street Cred " + character.StreetCred + "    Notoriety " + character.Notoriety + "    Public Awareness " + character.PublicAwareness + "\n" +
            "Essence " + character.TotalEssence + "    Initiate " + character.InitiateGrade + "    Submersion " + character.SubmersionGrade +
            "    Primary Arm " + character.PrimaryArm +
            (character.GroupName.Length == 0 ? string.Empty : "    Group " + character.GroupName) +
            (character.Tradition == null ? string.Empty : "    Tradition " + character.Tradition.Field("name") + " " + character.Tradition.Field("drain")) + "\n" +
            "Walk " + character.Walk + "    Run " + character.Run + "    Sprint " + character.Sprint + "    Initiative Dice " + character.InitiativeDice + "\n" +
            "Physical " + character.PhysicalCMFilled + "/" + character.PhysicalCM + "    Stun " + character.StunCMFilled + "/" + character.StunCM + "\n" +
            Roles(character) + "\n" +
            Priorities(character);

        FillMonitor(
            this.FindControl<WrapPanel>("PhysicalCM"),
            this.FindControl<TextBlock>("PhysicalCMLabel"),
            Count(character.PhysicalCM),
            Count(character.PhysicalCMOverflow),
            Count(character.PhysicalCMFilled),
            filled => character.SetField("physicalcmfilled", filled.ToString()));
        FillMonitor(
            this.FindControl<WrapPanel>("StunCM"),
            this.FindControl<TextBlock>("StunCMLabel"),
            Count(character.StunCM),
            0,
            Count(character.StunCMFilled),
            filled => character.SetField("stuncmfilled", filled.ToString()));

        List<CharacterNode> attributes = new List<CharacterNode>(character.Attributes);
        List<string> attributeLines = new List<string>();
        foreach (string name in new[] { "BOD", "AGI", "REA", "STR", "WIL", "LOG", "INT", "CHA" })
        {
            for (int i = 0; i < attributes.Count; i++)
            {
                if (attributes[i].Field("name") != name)
                    continue;
                attributeLines.Add(AttributeLine(attributes[i]));
                attributes.RemoveAt(i);
                break;
            }
        }
        foreach (CharacterNode attribute in attributes)
            attributeLines.Add(AttributeLine(attribute));
        List(this, "AttributeList").ItemsSource = attributeLines;

        List(this, "QualityList").ItemsSource = QualityLines(character);

        List<string> skills = new List<string>();
        AddGrouped(skills, character.Skills, "skillcategory", new[]
        {
            "Combat Active", "Physical Active", "Social Active", "Magical Active",
            "Pseudo-Magical Active", "Resonance Active", "Technical Active", "Vehicle Active"
        }, (lines, skill, indent) => lines.Add(indent + SkillLine(skill)));
        List(this, "SkillList").ItemsSource = skills;

        List<CharacterNode> knowledgeSkills = new List<CharacterNode>(character.KnowledgeSkills);
        knowledgeSkills.AddRange(character.KnowsoftSkills);
        List<string> knowledge = new List<string>();
        AddGrouped(knowledge, knowledgeSkills, "skillcategory", new[]
        {
            "Academic", "Interest", "Language", "Professional", "Street"
        }, (lines, skill, indent) => lines.Add(indent + SkillLine(skill)));
        List(this, "KnowledgeList").ItemsSource = knowledge;

        List<string> groups = new List<string>();
        foreach (CharacterNode group in Ordered(character.SkillGroups, "name", new[]
        {
            "Acting", "Athletics", "Biotech", "Close Combat", "Conjuring", "Cracking",
            "Electronics", "Enchanting", "Firearms", "Influence", "Engineering",
            "Outdoors", "Sorcery", "Stealth", "Tasking"
        }))
            groups.Add(group.Field("name") + "  " + group.Field("base") + " / " + group.Field("karma"));
        List(this, "SkillGroupList").ItemsSource = groups;

        List<string> martialArts = new List<string>();
        foreach (CharacterNode art in character.MartialArts)
        {
            martialArts.Add(art.Field("name"));
            foreach (CharacterNode technique in art.Children("martialarttechniques", "martialarttechnique"))
                martialArts.Add("    " + technique.Field("name"));
        }
        List(this, "MartialArtList").ItemsSource = martialArts;

        List<string> spells = new List<string>();
        AddGrouped(spells, character.Spells, "category", new[]
        {
            "Combat", "Detection", "Health", "Illusion", "Manipulation", "Enchantments", "Rituals"
        }, (lines, spell, indent) => lines.Add(indent + Join(spell, "type", "range", "damage", "duration", "dv")));
        List(this, "SpellList").ItemsSource = spells;
        StringBuilder mentors = new StringBuilder();
        foreach (CharacterNode mentor in character.MentorSpirits)
        {
            if (mentors.Length > 0)
                mentors.Append(", ");
            mentors.Append(mentor.Field("name"));
        }
        this.FindControl<TextBlock>("MentorLine").Text = mentors.Length == 0 ? string.Empty : "Mentor Spirit  " + mentors;
        List(this, "SpiritList").ItemsSource = Lines(character.Spirits, "type", "force", "services", "bound");
        List<string> foci = new List<string>();
        foreach (CharacterNode focus in character.Foci)
        {
            string name = character.NameOf(focus.Field("gearid"));
            foci.Add(name.Length == 0 ? "Focus" : name);
        }
        foreach (CharacterNode stack in character.StackedFoci)
        {
            foci.Add("Stacked");
            foreach (CharacterNode gear in stack.Children("gears", "gear"))
                AddGear(foci, gear, "    ");
        }
        List(this, "FocusList").ItemsSource = foci;
        List(this, "PowerList").ItemsSource = Lines(character.Powers, "extra", "rating");
        List(this, "ComplexFormList").ItemsSource = Lines(character.ComplexForms, "target", "duration", "fv");
        List(this, "CritterPowerList").ItemsSource = Lines(character.CritterPowers, "extra");
        List(this, "LimitList").ItemsSource = Lines(character.LimitModifiers, "limit", "bonus", "condition");
        List<string> grades = new List<string>();
        foreach (CharacterNode grade in character.InitiationGrades)
        {
            string kind = grade.Field("res") == "True" ? "Submersion" : "Initiation";
            grades.Add(kind + " " + grade.Field("grade"));
        }
        List(this, "InitiationGradeList").ItemsSource = grades;
        List(this, "MetamagicList").ItemsSource = Lines(character.Metamagics);
        List(this, "ArtList").ItemsSource = Lines(character.Arts);
        List(this, "EnhancementList").ItemsSource = Lines(character.Enhancements);
        List(this, "AIProgramList").ItemsSource = Lines(character.AIPrograms, "extra", "requiresprogram");

        List<string> cyberwares = new List<string>();
        AddGrouped(cyberwares, character.Cyberwares, "category", new[]
        {
            "Headware", "Eyeware", "Earware", "Bodyware", "Cosmetic Enhancement",
            "Cyberlimb", "Cyberlimb Accessory", "Cyberlimb Enhancement",
            "Cyber Implant Weapon", "Cyber Implant Weapon Accessory",
            "Basic", "Cultured", "Biosculpting", "Cosmetic Bioware"
        }, AddCyberware);
        List(this, "CyberwareList").ItemsSource = cyberwares;

        List<string> gears = new List<string>();
        AddLocated(gears, character.GearLocations, character.Gears, AddGear);
        List(this, "GearList").ItemsSource = gears;

        List<string> armors = new List<string>();
        AddLocated(armors, character.ArmorLocations, character.Armors, AddArmor);
        List(this, "ArmorList").ItemsSource = armors;

        List<string> weapons = new List<string>();
        AddLocated(weapons, character.WeaponLocations, character.Weapons, AddWeapon);
        List(this, "WeaponList").ItemsSource = weapons;

        List(this, "DrugList").ItemsSource = Lines(character.Drugs);
        List(this, "LifestyleList").ItemsSource = Lines(character.Lifestyles, "cost");
        List<string> vehicles = new List<string>();
        AddLocated(vehicles, character.VehicleLocations, character.Vehicles, AddVehicle);
        List(this, "VehicleList").ItemsSource = vehicles;

        List<string> contacts = new List<string>();
        foreach (CharacterNode contact in character.Contacts)
            contacts.Add(Join(contact, "role", "connection", "loyalty", "metatype", "location"));
        List(this, "ContactList").ItemsSource = contacts;

        this.FindControl<TextBlock>("InfoConcept").Text = character.Concept;
        this.FindControl<TextBlock>("InfoDescription").Text = character.DescriptionText;
        this.FindControl<TextBlock>("InfoBackground").Text = character.Background;
        this.FindControl<TextBlock>("InfoNotes").Text = character.Notes;
        this.FindControl<TextBlock>("InfoGameNotes").Text = character.GameNotes;

        List<string> expenses = new List<string>();
        foreach (CharacterNode expense in character.Expenses)
            expenses.Add(expense.Field("date") + "  " + expense.Field("amount") + "  " + expense.Field("type") + "  " + expense.Field("reason"));
        List(this, "ExpenseList").ItemsSource = expenses;

        List<string> weeks = new List<string>();
        foreach (CharacterNode week in character.Calendar)
            weeks.Add(week.Field("year") + " week " + week.Field("week") + "  " + week.Field("notes"));
        List(this, "CalendarList").ItemsSource = weeks;

        List<string> sustained = new List<string>();
        foreach (CharacterNode item in character.Sustained)
        {
            string name = character.NameOf(item.Field("linkedobject"));
            if (name.Length == 0)
                name = item.Field("linkedobjecttype");
            sustained.Add(name + "  force " + item.Field("force") + "  hits " + item.Field("nethits"));
        }
        List(this, "SustainedList").ItemsSource = sustained;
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

    private static string AttributeLine(CharacterNode attribute)
    {
        return AttributeName(attribute.Field("name")) + "  " + attribute.Field("metatypemin") + "/" + attribute.Field("metatypemax") + "  " + attribute.Field("base") + "  " + attribute.Field("totalvalue");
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

    private static string SkillLine(CharacterNode skill)
    {
        string line = skill.Field("name") + "  " + skill.Field("base") + " / " + skill.Field("karma");
        StringBuilder specs = new StringBuilder();
        foreach (CharacterNode spec in skill.Children("specs", "spec"))
        {
            if (specs.Length > 0)
                specs.Append(", ");
            specs.Append(spec.Field("name"));
        }
        if (specs.Length > 0)
            line += "  (" + specs + ")";
        return line;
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
            if (later > 0)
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

    private static void AddCyberware(List<string> lines, CharacterNode cyberware, string indent)
    {
        lines.Add(indent + Join(cyberware, "grade", "rating", "ess"));
        foreach (CharacterNode child in cyberware.Children("children", "cyberware"))
            AddCyberware(lines, child, indent + "    ");
        foreach (CharacterNode gear in cyberware.Children("gears", "gear"))
            AddGear(lines, gear, indent + "    ");
    }
}
