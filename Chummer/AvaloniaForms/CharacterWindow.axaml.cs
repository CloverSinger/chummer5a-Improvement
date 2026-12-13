using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Chummer.AvaloniaForms;

public partial class CharacterWindow : Window
{
    private readonly TextBlock _description;
    private readonly ListBox _attributeList;

    public CharacterWindow(CharacterFile character)
    {
        AvaloniaXamlLoader.Load(this);
        _description = this.FindControl<TextBlock>("Description");
        _attributeList = this.FindControl<ListBox>("AttributeList");

        string title = character.Alias.Length > 0 ? character.Alias : character.Name;
        Title = character.Created ? title + " — Career" : title + " — Create";

        _description.Text =
            character.Name + "\n" +
            character.Metatype + "\n" +
            character.Gender + "  " + character.Age;

        List<string> lines = new List<string>();
        foreach (CharacterNode attribute in character.Attributes)
            lines.Add(attribute.Field("name") + "  " + attribute.Field("totalvalue"));
        _attributeList.ItemsSource = lines;

        ListBox skillList = this.FindControl<ListBox>("SkillList");
        List<string> skills = new List<string>();
        foreach (CharacterNode skill in character.Skills)
            skills.Add(skill.Field("name") + "  " + skill.Field("base") + " / " + skill.Field("karma"));
        foreach (CharacterNode skill in character.KnowledgeSkills)
            skills.Add(skill.Field("name") + "  " + skill.Field("base") + " / " + skill.Field("karma"));
        skillList.ItemsSource = skills;

        ListBox qualityList = this.FindControl<ListBox>("QualityList");
        List<string> qualities = new List<string>();
        foreach (CharacterNode quality in character.Qualities)
        {
            int count = CountQualities(character.Qualities, quality);
            if (quality.Field("qualitytype") == "Negative" && count != -1)
            {
                if (count > 0)
                {
                    qualities.Add(quality.Field("name") + "  " + quality.Field("extra") + " (" + count + ")");
                }
                else
                {
                    qualities.Add(quality.Field("name") + "  " + quality.Field("extra"));
                }
            }
        }
        foreach (CharacterNode quality in character.Qualities)
        {
            int count = CountQualities(character.Qualities, quality);
            if (quality.Field("qualitytype") == "Positive" && count != -1)
            {
                if (count > 1)
                {
                    qualities.Add(quality.Field("name") + "  " + quality.Field("extra") + " (" + count + ")");
                }
                else
                {
                    qualities.Add(quality.Field("name") + "  " + quality.Field("extra"));
                }
            }
        }
        qualityList.ItemsSource = qualities;

        ListBox spellList = this.FindControl<ListBox>("SpellList");
        List<string> spells = new List<string>();
        foreach (CharacterNode spell in character.Spells)
            spells.Add(spell.Field("name") + "  " + spell.Field("category") + "  " + spell.Field("type") + "  " + spell.Field("dv"));
        spellList.ItemsSource = spells;

        ListBox gearList = this.FindControl<ListBox>("GearList");
        List<string> gears = new List<string>();
        foreach (CharacterNode gear in character.Gears)
            gears.Add(gear.Field("name") + "  " + gear.Field("category") + "  " + gear.Field("qty") + "  " + gear.Field("rating"));
        gearList.ItemsSource = gears;
    }


    int CountQualities(IEnumerable<CharacterNode> qualities, CharacterNode quality)
    {
        int counter = 0;
        bool before = true;
        foreach (CharacterNode qualityCheck in qualities)
        {
            if (qualityCheck.Element == quality.Element)
            {
                before = false;
            }
            if (!before && qualityCheck.Field("name") == quality.Field("name") && qualityCheck.Field("extra") == quality.Field("extra"))
            {
                counter++;
            }
            if (before && qualityCheck.Field("name") == quality.Field("name") && qualityCheck.Field("extra") == quality.Field("extra"))
            {
                return -1;
            }
        }
        return counter;
    }
}
