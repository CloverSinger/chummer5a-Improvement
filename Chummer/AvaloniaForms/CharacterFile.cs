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
