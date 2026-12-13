using System.Collections.Generic;
using System.Xml.Linq;
using System.IO;
using System;

namespace Chummer.AvaloniaForms;

public sealed class CharacterNode
{
    public CharacterNode(XElement element)
    {
        Element = element;
    }

    public XElement Element { get; }

    public string Field(string name)
    {
        return Read(Element, name);
    }

    public IEnumerable<CharacterNode> Children(string container, string item)
    {
        return ReadChildren(Element, container, item);
    }

    public static string Read(XElement element, string name)
    {
        if (element == null || string.IsNullOrEmpty(name))
            return string.Empty;
        XElement child = element.Element(name);
        if (child != null)
            return child.Value;
        XAttribute attribute = element.Attribute(name);
        return attribute == null ? string.Empty : attribute.Value;
    }

    public static IEnumerable<CharacterNode> ReadChildren(XElement element, string container, string item)
    {
        if (element == null)
            yield break;
        XElement parent = element.Element(container);
        if (parent == null)
            yield break;
        foreach (XElement child in parent.Elements(item))
            yield return new CharacterNode(child);
    }
}

public sealed class CharacterFile
{
    private XElement _character;

    public string Name => Field("name");
    public bool Created => string.Equals(Field("created"), "True", StringComparison.Ordinal);
    public string Alias => Field("alias");
    public string Metatype => Field("metatype");
    public string Gender => Field("gender");
    public string Age => Field("age");
    public string Eyes => Field("eyes");
    public string Height => Field("height");
    public string Weight => Field("weight");
    public string Skin => Field("skin");
    public string Hair => Field("hair");
    public string PlayerName => Field("playername");
    public string DescriptionText => Field("description");
    public string Background => Field("background");
    public string Concept => Field("concept");
    public string Notes => Field("notes");
    public string GameNotes => Field("gamenotes");
    public string Karma => Field("karma");
    public string Nuyen => Field("nuyen");
    public string StreetCred => Field("streetcred");
    public string Notoriety => Field("notoriety");
    public string PublicAwareness => Field("publicawareness");
    public string InitiateGrade => Field("initiategrade");
    public string SubmersionGrade => Field("submersiongrade");
    public string TotalEssence => Field("totaless");
    public string GroupName => Field("groupname");
    public string PrimaryArm => Field("primaryarm");

    public CharacterNode Tradition
    {
        get
        {
            XElement tradition = _character?.Element("tradition");
            return tradition == null ? null : new CharacterNode(tradition);
        }
    }

    public IEnumerable<CharacterNode> Attributes => Children("attributes", "attribute");
    public IEnumerable<CharacterNode> Skills => Nested("newskills", "skills", "skill");
    public IEnumerable<CharacterNode> KnowledgeSkills => Nested("newskills", "knoskills", "skill");
    public IEnumerable<CharacterNode> KnowsoftSkills => Nested("newskills", "skilljackknowledgeskills", "skill");
    public IEnumerable<CharacterNode> SkillGroups => Nested("newskills", "groups", "group");
    public IEnumerable<CharacterNode> Qualities => Children("qualities", "quality");
    public IEnumerable<CharacterNode> Spells => Children("spells", "spell");
    public IEnumerable<CharacterNode> Powers => Children("powers", "power");
    public IEnumerable<CharacterNode> ComplexForms => Children("complexforms", "complexform");
    public IEnumerable<CharacterNode> MartialArts => Children("martialarts", "martialart");
    public IEnumerable<CharacterNode> CritterPowers => Children("critterpowers", "critterpower");
    public IEnumerable<CharacterNode> Metamagics => Children("metamagics", "metamagic");
    public IEnumerable<CharacterNode> Cyberwares => Children("cyberwares", "cyberware");
    public IEnumerable<CharacterNode> Armors => Children("armors", "armor");
    public IEnumerable<CharacterNode> Weapons => Children("weapons", "weapon");
    public IEnumerable<CharacterNode> Gears => Children("gears", "gear");
    public IEnumerable<CharacterNode> Drugs => Children("drugs", "drug");
    public IEnumerable<CharacterNode> Lifestyles => Children("lifestyles", "lifestyle");
    public IEnumerable<CharacterNode> Vehicles => Children("vehicles", "vehicle");
    public IEnumerable<CharacterNode> Contacts => Children("contacts", "contact");
    public IEnumerable<CharacterNode> Spirits => Children("spirits", "spirit");
    public IEnumerable<CharacterNode> AIPrograms => Children("aiprograms", "aiprogram");
    public IEnumerable<CharacterNode> LimitModifiers => Children("limitmodifiers", "limitmodifier");
    public IEnumerable<CharacterNode> Arts => Children("arts", "art");
    public IEnumerable<CharacterNode> Enhancements => Children("enhancements", "enhancement");
    public IEnumerable<CharacterNode> InitiationGrades => Children("initiationgrades", "initiationgrade");
    public IEnumerable<CharacterNode> MentorSpirits => Children("mentorspirits", "mentorspirit");
    public IEnumerable<CharacterNode> Expenses => Children("expenses", "expense");

    public void FromXml(string xml)
    {
        using (StringReader reader = new StringReader(xml))
        {
            if (reader.Peek() == '\uFEFF')
                reader.Read();
            _character = XDocument.Load(reader).Root;
        }

    }

    private string Field(string name)
    {
        return CharacterNode.Read(_character, name);
    }

    private IEnumerable<CharacterNode> Children(string container, string item)
    {
        return CharacterNode.ReadChildren(_character, container, item);
    }

    private IEnumerable<CharacterNode> Nested(string outer, string container, string item)
    {
        return CharacterNode.ReadChildren(_character?.Element(outer), container, item);
    }
}
