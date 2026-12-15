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

    public void SetField(string name, string value)
    {
        if (Element == null || string.IsNullOrEmpty(name))
            return;
        XElement child = Element.Element(name);
        if (child == null)
            Element.Add(child = new XElement(name));
        child.Value = value;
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
    public string Metavariant => Field("metavariant");
    public string MetatypeCategory => Field("metatypecategory");
    public string Movement => Field("movement");
    public string Walk => Field("walk");
    public string Run => Field("run");
    public string Sprint => Field("sprint");
    public string InitiativeDice => Field("initiativedice");
    public IEnumerable<CharacterNode> Improvements => Children("improvements", "improvement");
    public string BuildMethod => Field("buildmethod");
    public string PriorityMetatype => Field("prioritymetatype");
    public string PriorityAttributes => Field("priorityattributes");
    public string PrioritySpecial => Field("priorityspecial");
    public string PrioritySkills => Field("priorityskills");
    public string PriorityResources => Field("priorityresources");
    public string PriorityTalent => Field("prioritytalent");
    public string PhysicalCM => ChildField("calculatedvalues", "physicalcm");
    public string StunCM => ChildField("calculatedvalues", "stuncm");
    public string PhysicalCMOverflow => ChildField("calculatedvalues", "physicalcmoverflow");
    public string PhysicalCMFilled => Field("physicalcmfilled");
    public string StunCMFilled => Field("stuncmfilled");
    public string Magician => Field("magician");
    public string Adept => Field("adept");
    public string Technomancer => Field("technomancer");
    public string MagicEnabled => Field("magenabled");
    public string ResonanceEnabled => Field("resenabled");
    public string AdvancedPrograms => Field("ai");
    public string Critter => Field("critter");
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
    public string SpellLimit => Field("spelllimit");
    public string CfpLimit => Field("cfplimit");
    public string AINormalProgramLimit => Field("ainormalprogramlimit");
    public string AIAdvancedProgramLimit => Field("aiadvancedprogramlimit");
    public string TotalAttributes => Field("totalattributes");
    public string TotalSpecial => Field("totalspecial");
    public string SkillPointsMaximum => ChildField("newskills", "skillptsmax");
    public string SkillGroupPointsMaximum => ChildField("newskills", "skillgrpsmax");
    public string Nuyen => Field("nuyen");
    public string StartingNuyen => Field("startingnuyen");
    public string NuyenBP => Field("nuyenbp");
    public string NuyenMaxBP => Field("nuyenmaxbp");
    public string StreetCred => Field("streetcred");
    public string Notoriety => Field("notoriety");
    public string PublicAwareness => Field("publicawareness");
    public string InitiateGrade => Field("initiategrade");
    public string MysticAdeptPowerPoints => Field("magsplitadept");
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
    public IEnumerable<CharacterNode> Calendar => Children("calendar", "week");
    public IEnumerable<CharacterNode> Sustained => Children("sustainedobjects", "sustainedobject");
    public IEnumerable<CharacterNode> Foci => Children("foci", "focus");
    public IEnumerable<CharacterNode> StackedFoci => Children("stackedfoci", "stackedfocus");
    public IEnumerable<CharacterNode> GearLocations => Children("gearlocations", "location");
    public IEnumerable<CharacterNode> ArmorLocations => Children("armorlocations", "location");
    public IEnumerable<CharacterNode> WeaponLocations => Children("weaponlocations", "location");
    public IEnumerable<CharacterNode> VehicleLocations => Children("vehiclelocations", "location");

    public IEnumerable<string> PrioritySkillChoices
    {
        get
        {
            if (_character == null)
                yield break;
            XElement parent = _character.Element("priorityskills");
            if (parent == null)
                yield break;
            foreach (XElement skill in parent.Elements("priorityskill"))
            {
                if (skill.Value.Length > 0)
                    yield return skill.Value;
            }
        }
    }

    public CharacterNode FindGuid(string guid)
    {
        if (_character == null || string.IsNullOrEmpty(guid))
            return null;
        foreach (XElement id in _character.Descendants("guid"))
        {
            if (id.Value == guid && id.Parent != null)
                return new CharacterNode(id.Parent);
        }
        return null;
    }

    public CharacterNode AddFocusGear(string id, string name, string category, int rating, int maxRating, string cost, string extra, string source, string page)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("gears");
        if (container == null)
            _character.Add(container = new XElement("gears"));
        string gearId = Guid.NewGuid().ToString("D");
        XElement gear = new XElement("gear",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", gearId),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("capacity"),
            new XElement("armorcapacity"),
            new XElement("minrating"),
            new XElement("maxrating", maxRating > 0 ? maxRating.ToString() : string.Empty),
            new XElement("rating", rating.ToString()),
            new XElement("qty", "1"),
            new XElement("avail"),
            new XElement("cost", cost ?? string.Empty),
            new XElement("weight"),
            new XElement("extra", extra ?? string.Empty),
            new XElement("bonded", "True"),
            new XElement("equipped", "True"),
            new XElement("wirelesson", "True"),
            new XElement("stolen", "False"),
            new XElement("bonus"),
            new XElement("wirelessbonus"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("children"),
            new XElement("location"),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("discountedcost", "False"));
        container.Add(gear);
        XElement foci = _character.Element("foci");
        if (foci == null)
            _character.Add(foci = new XElement("foci"));
        foci.Add(new XElement("focus",
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("gearid", gearId)));
        return new CharacterNode(gear);
    }

    public CharacterNode AddGear(string id, string name, string category, int rating, string minRating, string maxRating, decimal qty, decimal costFor, string cost, string capacity, string armorCapacity, string avail, string weight, string extra, string source, string page)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("gears");
        if (container == null)
            _character.Add(container = new XElement("gears"));
        XElement gear = new XElement("gear",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("capacity", capacity ?? string.Empty),
            new XElement("armorcapacity", armorCapacity ?? string.Empty),
            new XElement("minrating", minRating ?? string.Empty),
            new XElement("maxrating", maxRating ?? string.Empty),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("qty", PointText(qty)),
            new XElement("avail", avail ?? string.Empty),
            costFor > 1 ? new XElement("costfor", PointText(costFor)) : null,
            new XElement("cost", cost ?? string.Empty),
            new XElement("weight", weight ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("bonded", "False"),
            new XElement("equipped", "True"),
            new XElement("wirelesson", "False"),
            new XElement("stolen", "False"),
            new XElement("bonus"),
            new XElement("wirelessbonus"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("children"),
            new XElement("location"),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("discountedcost", "False"));
        container.Add(gear);
        return new CharacterNode(gear);
    }

    public CharacterNode AddVehicleGear(CharacterNode vehicle, string id, string name, string category, int rating, string minRating, string maxRating, decimal qty, decimal costFor, string cost, string capacity, string armorCapacity, string avail, string weight, string extra, string source, string page, string ammoFor)
    {
        if (vehicle == null || vehicle.Element == null)
            return null;
        XElement container = vehicle.Element.Element("gears");
        if (container == null)
            vehicle.Element.Add(container = new XElement("gears"));
        XElement gear = new XElement("gear",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("capacity", capacity ?? string.Empty),
            new XElement("armorcapacity", armorCapacity ?? string.Empty),
            new XElement("minrating", minRating ?? string.Empty),
            new XElement("maxrating", maxRating ?? string.Empty),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("qty", PointText(qty)),
            new XElement("avail", avail ?? string.Empty),
            costFor > 1 ? new XElement("costfor", PointText(costFor)) : null,
            new XElement("cost", cost ?? string.Empty),
            new XElement("weight", weight ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("ammoforweapontype", ammoFor ?? string.Empty),
            new XElement("bonded", "False"),
            new XElement("equipped", "True"),
            new XElement("wirelesson", "False"),
            new XElement("stolen", "False"),
            new XElement("included", "False"),
            new XElement("parentid", vehicle.Field("guid")),
            new XElement("bonus"),
            new XElement("wirelessbonus"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("children"),
            new XElement("location"),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("discountedcost", "False"));
        container.Add(gear);
        return new CharacterNode(gear);
    }

    public CharacterNode AddGearChild(CharacterNode parent, string id, string name, string category, int rating, string minRating, string maxRating, decimal qty, decimal costFor, string cost, string capacity, string armorCapacity, string avail, string weight, string extra, string source, string page, string ammoFor, string containerName = "children")
    {
        if (parent == null || parent.Element == null)
            return null;
        if (containerName == null || containerName.Length == 0)
            containerName = "children";
        XElement container = parent.Element.Element(containerName);
        if (container == null)
            parent.Element.Add(container = new XElement(containerName));
        XElement gear = new XElement("gear",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("capacity", capacity ?? string.Empty),
            new XElement("armorcapacity", armorCapacity ?? string.Empty),
            new XElement("minrating", minRating ?? string.Empty),
            new XElement("maxrating", maxRating ?? string.Empty),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("qty", PointText(qty)),
            new XElement("avail", avail ?? string.Empty),
            costFor > 1 ? new XElement("costfor", PointText(costFor)) : null,
            new XElement("cost", cost ?? string.Empty),
            new XElement("weight", weight ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("ammoforweapontype", ammoFor ?? string.Empty),
            new XElement("bonded", "False"),
            new XElement("equipped", "True"),
            new XElement("wirelesson", "False"),
            new XElement("stolen", "False"),
            new XElement("included", "False"),
            new XElement("parentid", parent.Field("guid")),
            new XElement("bonus"),
            new XElement("wirelessbonus"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("children"),
            new XElement("location"),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("discountedcost", "False"));
        container.Add(gear);
        return new CharacterNode(gear);
    }

    private static string PointText(decimal value)
    {
        return value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }

    public CharacterNode AddArmor(string id, string name, string category, string armor, string armorCapacity, string avail, string cost, int rating, string maxRating, string extra, string source, string page)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("armors");
        if (container == null)
            _character.Add(container = new XElement("armors"));
        XElement item = new XElement("armor",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("armor", armor ?? string.Empty),
            new XElement("armorcapacity", armorCapacity ?? string.Empty),
            new XElement("avail", avail ?? string.Empty),
            new XElement("cost", cost ?? string.Empty),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("equipped", "True"),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("maxrating", maxRating ?? string.Empty),
            new XElement("stolen", "False"),
            new XElement("armormods"),
            new XElement("bonus"),
            new XElement("wirelessbonus"),
            new XElement("location"),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("discountedcost", "False"));
        container.Add(item);
        return new CharacterNode(item);
    }

    public CharacterNode AddArmorMod(CharacterNode armor, string id, string name, string category, string armorValue, string capacity, string maxRating, int rating, string avail, string cost, string source, string page)
    {
        if (armor == null || armor.Element == null)
            return null;
        XElement mods = armor.Element.Element("armormods");
        if (mods == null)
            armor.Element.Add(mods = new XElement("armormods"));
        XElement item = new XElement("armormod",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("armor", armorValue ?? string.Empty),
            new XElement("armorcapacity", capacity ?? string.Empty),
            new XElement("maxrating", maxRating ?? string.Empty),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("avail", avail ?? string.Empty),
            new XElement("cost", cost ?? string.Empty),
            new XElement("included", "False"),
            new XElement("equipped", "True"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("extra"),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        mods.Add(item);
        return new CharacterNode(item);
    }

    public CharacterNode AddWeapon(string id, string name, string category, string type, string damage, string ap, string mode, string ammo, string accuracy, string reach, string avail, string cost, int rating, string maxRating, string extra, string source, string page)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("weapons");
        if (container == null)
            _character.Add(container = new XElement("weapons"));
        XElement item = new XElement("weapon",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("type", type ?? string.Empty),
            new XElement("damage", damage ?? string.Empty),
            new XElement("ap", ap ?? string.Empty),
            new XElement("mode", mode ?? string.Empty),
            new XElement("ammo", ammo ?? string.Empty),
            new XElement("accuracy", accuracy ?? string.Empty),
            new XElement("reach", reach ?? string.Empty),
            new XElement("avail", avail ?? string.Empty),
            new XElement("cost", cost ?? string.Empty),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("maxrating", maxRating ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("equipped", "True"),
            new XElement("stolen", "False"),
            new XElement("location"),
            new XElement("accessories"),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        container.Add(item);
        return new CharacterNode(item);
    }

    public CharacterNode AddMountedWeapon(CharacterNode mount, string id, string name, string category, string type, string damage, string ap, string mode, string ammo, string accuracy, string reach, string avail, string cost, int rating, string maxRating, string extra, string source, string page)
    {
        if (mount == null || mount.Element == null)
            return null;
        XElement weapons = mount.Element.Element("weapons");
        if (weapons == null)
            mount.Element.Add(weapons = new XElement("weapons"));
        XElement item = new XElement("weapon",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("type", type ?? string.Empty),
            new XElement("damage", damage ?? string.Empty),
            new XElement("ap", ap ?? string.Empty),
            new XElement("mode", mode ?? string.Empty),
            new XElement("ammo", ammo ?? string.Empty),
            new XElement("accuracy", accuracy ?? string.Empty),
            new XElement("reach", reach ?? string.Empty),
            new XElement("avail", avail ?? string.Empty),
            new XElement("cost", cost ?? string.Empty),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("maxrating", maxRating ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("parentid", mount.Field("guid")),
            new XElement("included", "False"),
            new XElement("equipped", "True"),
            new XElement("stolen", "False"),
            new XElement("accessories"),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        weapons.Add(item);
        return new CharacterNode(item);
    }

    public CharacterNode AddVehicleWeapon(CharacterNode vehicle, string parentId, string id, string name, string category, string type, string damage, string ap, string mode, string ammo, string accuracy, string reach, string avail, int rating, string maxRating, string extra, string source, string page)
    {
        if (vehicle == null || vehicle.Element == null)
            return null;
        XElement weapons = vehicle.Element.Element("weapons");
        if (weapons == null)
            vehicle.Element.Add(weapons = new XElement("weapons"));
        XElement item = new XElement("weapon",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("type", type ?? string.Empty),
            new XElement("damage", damage ?? string.Empty),
            new XElement("ap", ap ?? string.Empty),
            new XElement("mode", mode ?? string.Empty),
            new XElement("ammo", ammo ?? string.Empty),
            new XElement("accuracy", accuracy ?? string.Empty),
            new XElement("reach", reach ?? string.Empty),
            new XElement("avail", avail ?? string.Empty),
            new XElement("cost", "0"),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("maxrating", maxRating ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("parentid", parentId ?? string.Empty),
            new XElement("included", "False"),
            new XElement("equipped", "True"),
            new XElement("stolen", "False"),
            new XElement("accessories"),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        weapons.Add(item);
        return new CharacterNode(item);
    }

    public CharacterNode AddWeaponAccessory(CharacterNode weapon, string id, string name, string mount, string extraMount, string addMount, string rc, string maxRating, int rating, string conceal, string avail, string cost, string accuracy, string source, string page)
    {
        if (weapon == null || weapon.Element == null)
            return null;
        XElement accessories = weapon.Element.Element("accessories");
        if (accessories == null)
            weapon.Element.Add(accessories = new XElement("accessories"));
        XElement item = new XElement("accessory",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("mount", mount ?? string.Empty),
            new XElement("extramount", extraMount ?? string.Empty),
            new XElement("addmount", addMount ?? string.Empty),
            new XElement("rc", rc ?? string.Empty),
            new XElement("maxrating", maxRating ?? string.Empty),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("conceal", conceal ?? string.Empty),
            new XElement("avail", avail ?? string.Empty),
            new XElement("cost", cost ?? string.Empty),
            new XElement("included", "False"),
            new XElement("equipped", "True"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("accuracy", accuracy ?? string.Empty),
            new XElement("ammobonus", "0"),
            new XElement("ammoreplace"),
            new XElement("modifyammocapacity"),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        accessories.Add(item);
        return new CharacterNode(item);
    }

    public CharacterNode AddDrug(string id, string name, string category, decimal quantity, string cost, string grade, string rating, string threshold, string addictionType, string vectors, string avail, string source, string page)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("drugs");
        if (container == null)
            _character.Add(container = new XElement("drugs"));
        XElement item = new XElement("drug",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("quantity", PointText(quantity)),
            new XElement("cost", cost ?? string.Empty),
            new XElement("grade", grade ?? string.Empty),
            new XElement("rating", rating ?? string.Empty),
            new XElement("threshold", threshold ?? string.Empty),
            new XElement("addictiontype", addictionType ?? string.Empty),
            new XElement("vectors", vectors ?? string.Empty),
            new XElement("availability", avail ?? string.Empty),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("stolen", "False"),
            new XElement("discountedcost", "False"),
            new XElement("drugcomponents"),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        container.Add(item);
        return new CharacterNode(item);
    }

    public CharacterNode AddLifestyle(string id, string name, string cost, int months, string dice, string lp, string multiplier, string source, string page)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("lifestyles");
        if (container == null)
            _character.Add(container = new XElement("lifestyles"));
        XElement item = new XElement("lifestyle",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("cost", cost ?? string.Empty),
            new XElement("months", months.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("dice", dice ?? string.Empty),
            new XElement("lp", lp ?? string.Empty),
            new XElement("baselifestyle", name ?? string.Empty),
            new XElement("multiplier", multiplier ?? string.Empty),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("type", "Standard"),
            new XElement("increment", "Month"),
            new XElement("lifestylequalities"),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        container.Add(item);
        return new CharacterNode(item);
    }

    public CharacterNode AddLifestyleQuality(CharacterNode lifestyle, string id, string name, string category, string extra, string cost, string multiplier, string baseMultiplier, int lp, bool free, string source, string page)
    {
        if (lifestyle == null || lifestyle.Element == null)
            return null;
        XElement container = lifestyle.Element.Element("lifestylequalities");
        if (container == null)
            lifestyle.Element.Add(container = new XElement("lifestylequalities"));
        XElement item = new XElement("lifestylequality",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("cost", cost ?? string.Empty),
            new XElement("multiplier", multiplier ?? string.Empty),
            new XElement("basemultiplier", baseMultiplier ?? string.Empty),
            new XElement("lp", lp.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("uselpcost", "True"),
            new XElement("print", "True"),
            new XElement("lifestylequalitytype", category ?? string.Empty),
            new XElement("lifestylequalitysource", "Selected"),
            new XElement("free", free ? "True" : "False"),
            new XElement("isfreegrid", "False"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("allowed", string.Empty),
            new XElement("bonus", string.Empty),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        container.Add(item);
        return new CharacterNode(item);
    }

    public CharacterNode AddVehicle(string id, string name, string category, string handling, string accel, string speed, string pilot, string body, string armor, string sensor, string seats, string avail, string cost, string source, string page)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("vehicles");
        if (container == null)
            _character.Add(container = new XElement("vehicles"));
        XElement item = new XElement("vehicle",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("handling", handling ?? string.Empty),
            new XElement("accel", accel ?? string.Empty),
            new XElement("speed", speed ?? string.Empty),
            new XElement("pilot", pilot ?? string.Empty),
            new XElement("body", body ?? string.Empty),
            new XElement("armor", armor ?? string.Empty),
            new XElement("sensor", sensor ?? string.Empty),
            new XElement("seats", seats ?? string.Empty),
            new XElement("avail", avail ?? string.Empty),
            new XElement("cost", cost ?? string.Empty),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("stolen", "False"),
            new XElement("discountedcost", "False"),
            new XElement("mods"),
            new XElement("gears"),
            new XElement("weapons"),
            new XElement("location"),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        container.Add(item);
        return new CharacterNode(item);
    }

    public CharacterNode AddVehicleMod(CharacterNode vehicle, string id, string name, string category, string slots, string capacity, string maxRating, int rating, string avail, string cost, string source, string page, bool downgrade, string limit, string conditionMonitor, string subsystems, string weaponMountCategories, string ammoBonus, string ammoReplace)
    {
        if (vehicle == null || vehicle.Element == null)
            return null;
        XElement mods = vehicle.Element.Element("mods");
        if (mods == null)
            vehicle.Element.Add(mods = new XElement("mods"));
        XElement item = new XElement("mod",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("limit", limit ?? string.Empty),
            new XElement("slots", slots ?? string.Empty),
            new XElement("capacity", capacity ?? string.Empty),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("maxrating", maxRating ?? string.Empty),
            new XElement("conditionmonitor", conditionMonitor == null || conditionMonitor.Length == 0 ? "0" : conditionMonitor),
            new XElement("avail", avail ?? string.Empty),
            new XElement("cost", cost ?? string.Empty),
            new XElement("markup", "0"),
            new XElement("extra"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("included", "False"),
            new XElement("equipped", "True"),
            new XElement("wirelesson", "False"),
            new XElement("subsystems", subsystems ?? string.Empty),
            new XElement("weaponmountcategories", weaponMountCategories ?? string.Empty),
            new XElement("ammobonus", ammoBonus == null || ammoBonus.Length == 0 ? "0" : ammoBonus),
            new XElement("ammoreplace", ammoReplace ?? string.Empty),
            new XElement("weapons"),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("discountedcost", "False"));
        if (downgrade)
            item.Add(new XElement("downgrade"));
        mods.Add(item);
        return new CharacterNode(item);
    }

    public CharacterNode AddWeaponMount(CharacterNode vehicle, string id, string name, string slots, string avail, string cost, string source, string page, string weaponCategories, string visibilityId, string visibilityName, string visibilitySlots, string visibilityAvail, string visibilityCost, string flexibilityId, string flexibilityName, string flexibilitySlots, string flexibilityAvail, string flexibilityCost, string controlId, string controlName, string controlSlots, string controlAvail, string controlCost)
    {
        if (vehicle == null || vehicle.Element == null)
            return null;
        XElement mounts = vehicle.Element.Element("weaponmounts");
        if (mounts == null)
            vehicle.Element.Add(mounts = new XElement("weaponmounts"));
        XElement item = new XElement("weaponmount",
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("sourceid", id ?? string.Empty),
            new XElement("name", name ?? string.Empty),
            new XElement("category", "Size"),
            new XElement("limit"),
            new XElement("slots", slots ?? "0"),
            new XElement("avail", avail ?? string.Empty),
            new XElement("cost", cost ?? "0"),
            new XElement("markup", "0"),
            new XElement("extra"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("included", "False"),
            new XElement("equipped", "True"),
            new XElement("weaponmountcategories", weaponCategories ?? string.Empty),
            new XElement("weapons"),
            new XElement("weaponmountoptions",
                WeaponMountOption(visibilityId, visibilityName, "Visibility", visibilitySlots, visibilityAvail, visibilityCost),
                WeaponMountOption(flexibilityId, flexibilityName, "Flexibility", flexibilitySlots, flexibilityAvail, flexibilityCost),
                WeaponMountOption(controlId, controlName, "Control", controlSlots, controlAvail, controlCost)),
            new XElement("mods"),
            new XElement("notes"),
            new XElement("discountedcost", "False"));
        mounts.Add(item);
        return new CharacterNode(item);
    }

    public CharacterNode AddWeaponMountMod(CharacterNode mount, string id, string name, string category, string slots, int rating, string avail, string cost, string source, string page, string ammoBonus, string ammoReplace, string ammoBonusPercent)
    {
        if (mount == null || mount.Element == null)
            return null;
        XElement mods = mount.Element.Element("mods");
        if (mods == null)
            mount.Element.Add(mods = new XElement("mods"));
        XElement item = new XElement("mod",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("limit"),
            new XElement("slots", slots ?? "0"),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("maxrating", "0"),
            new XElement("avail", avail ?? string.Empty),
            new XElement("cost", cost ?? "0"),
            new XElement("markup", "0"),
            new XElement("extra"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("included", "False"),
            new XElement("equipped", "True"),
            new XElement("ammobonus", ammoBonus == null || ammoBonus.Length == 0 ? "0" : ammoBonus),
            new XElement("ammoreplace", ammoReplace ?? string.Empty),
            new XElement("ammobonuspercent", ammoBonusPercent == null || ammoBonusPercent.Length == 0 ? "0" : ammoBonusPercent),
            new XElement("weapons"),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("discountedcost", "False"));
        mods.Add(item);
        return new CharacterNode(item);
    }

    private static XElement WeaponMountOption(string id, string name, string category, string slots, string avail, string cost)
    {
        return new XElement("weaponmountoption",
            new XElement("id", id ?? string.Empty),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("slots", slots ?? "0"),
            new XElement("avail", avail ?? string.Empty),
            new XElement("cost", cost ?? "0"));
    }

    public CharacterNode AddContact(string name, string role, string location, string metatype, int connection, int loyalty, bool group)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("contacts");
        if (container == null)
            _character.Add(container = new XElement("contacts"));
        XElement contact = new XElement("contact",
            new XElement("name", name ?? string.Empty),
            new XElement("role", role ?? string.Empty),
            new XElement("location", location ?? string.Empty),
            new XElement("connection", connection.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("loyalty", loyalty.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("metatype", metatype ?? string.Empty),
            new XElement("gender"),
            new XElement("age"),
            new XElement("contacttype"),
            new XElement("preferredpayment"),
            new XElement("hobbiesvice"),
            new XElement("personallife"),
            new XElement("type", "Contact"),
            new XElement("file"),
            new XElement("relative"),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("groupname"),
            new XElement("colour", "0"),
            new XElement("group", group ? "True" : "False"),
            new XElement("family", "False"),
            new XElement("blackmail", "False"),
            new XElement("free", "False"),
            new XElement("groupenabled", "False"),
            new XElement("guid", Guid.NewGuid().ToString("D")));
        container.Add(contact);
        return new CharacterNode(contact);
    }

    public CharacterNode AddExpense(DateTime date, decimal amount, string reason, bool nuyen, bool refund, bool forceCareerVisible, string karmaType, string nuyenType)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("expenses");
        if (container == null)
            _character.Add(container = new XElement("expenses"));
        string written = date.ToString("s", System.Globalization.CultureInfo.InvariantCulture);
        XElement expense = new XElement("expense",
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("date", written),
            new XElement("amount", PointText(amount)),
            new XElement("reason", reason ?? string.Empty),
            new XElement("type", nuyen ? "Nuyen" : "Karma"),
            new XElement("refund", refund ? "True" : "False"),
            new XElement("forcecareervisible", forceCareerVisible ? "True" : "False"),
            new XElement("undo",
                new XElement("karmatype", karmaType ?? string.Empty),
                new XElement("nuyentype", nuyenType ?? string.Empty),
                new XElement("objectid"),
                new XElement("qty", "0"),
                new XElement("extra")));
        XElement before = null;
        foreach (XElement existing in container.Elements("expense"))
        {
            DateTime existingDate;
            if (!DateTime.TryParseExact(existing.Element("date")?.Value, "s", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out existingDate))
                continue;
            if (existingDate > date)
            {
                before = existing;
                break;
            }
        }
        if (before == null)
            container.Add(expense);
        else
            before.AddBeforeSelf(expense);
        return new CharacterNode(expense);
    }

    public CharacterNode AddSustained(string linkedId, string linkedType)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("sustainedobjects");
        if (container == null)
            _character.Add(container = new XElement("sustainedobjects"));
        XElement item = new XElement("sustainedobject",
            new XElement("linkedobject", linkedId ?? string.Empty),
            new XElement("linkedobjecttype", linkedType ?? string.Empty),
            new XElement("force", "0"),
            new XElement("nethits", "0"),
            new XElement("self", "True"));
        container.Add(item);
        return new CharacterNode(item);
    }

    public CharacterNode AddCalendarWeek(int year, int week)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("calendar");
        if (container == null)
            _character.Add(container = new XElement("calendar"));
        XElement entry = new XElement("week",
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("year", year.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("week", week.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        container.Add(entry);
        return new CharacterNode(entry);
    }

    public string NameOf(string guid)
    {
        if (_character == null || string.IsNullOrEmpty(guid))
            return string.Empty;
        foreach (XElement id in _character.Descendants("guid"))
        {
            if (id.Value == guid)
                return id.Parent?.Element("name")?.Value ?? string.Empty;
        }
        return string.Empty;
    }

    public CharacterNode AddSpell(string id, string name, string descriptors, string category, string type, string range, string damage, string duration, string dv, string useSkill, bool limited, bool extended, bool customExtended, bool alchemical, string source, string page, string extra)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("spells");
        if (container == null)
            _character.Add(container = new XElement("spells"));
        XElement spell = new XElement("spell",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("descriptors", descriptors ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("type", type ?? string.Empty),
            new XElement("range", range ?? string.Empty),
            new XElement("damage", damage ?? string.Empty),
            new XElement("duration", duration ?? string.Empty),
            new XElement("dv", dv ?? string.Empty),
            new XElement("useskill", useSkill ?? string.Empty),
            new XElement("limited", limited ? "True" : "False"),
            new XElement("extended", extended ? "True" : "False"),
            new XElement("customextended", customExtended ? "True" : "False"),
            new XElement("alchemical", alchemical ? "True" : "False"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("freebonus", "False"),
            new XElement("barehandedadept", "False"),
            new XElement("improvementsource", "Spell"),
            new XElement("grade", "0"));
        container.Add(spell);
        return new CharacterNode(spell);
    }

    public CharacterNode AddComplexForm(string id, string name, string target, string duration, string fv, string extra, string source, string page)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("complexforms");
        if (container == null)
            _character.Add(container = new XElement("complexforms"));
        XElement form = new XElement("complexform",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("useskill"),
            new XElement("target", target ?? string.Empty),
            new XElement("duration", duration ?? string.Empty),
            new XElement("fv", fv ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("grade", "0"));
        container.Add(form);
        return new CharacterNode(form);
    }

    public CharacterNode AddAIProgram(string id, string name, bool advanced, string requiresProgram, string extra, string source, string page)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("aiprograms");
        if (container == null)
            _character.Add(container = new XElement("aiprograms"));
        XElement program = new XElement("aiprogram",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("candelete", "True"),
            new XElement("isadvancedprogram", advanced ? "True" : "False"),
            new XElement("requiresprogram", requiresProgram ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        container.Add(program);
        return new CharacterNode(program);
    }

    public CharacterNode AddCyberware(string id, string name, string category, string ess, string capacity, string avail, string cost, string weight, string source, string page, string mounts, string plugs, string blocks, string forced, int rating, string minRating, string maxRating, string ratingLabel, string subsystems, string grade, string extra, string forceGrade, bool addToParentEss, bool addToParentCapacity, bool geneware, string deviceRating, string improvementSource)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("cyberwares");
        if (container == null)
            _character.Add(container = new XElement("cyberwares"));
        XElement ware = new XElement("cyberware",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("limbslot"),
            new XElement("limbslotcount"),
            new XElement("inheritattributes", "False"),
            new XElement("ess", ess ?? string.Empty),
            new XElement("capacity", capacity ?? string.Empty),
            new XElement("avail", avail ?? string.Empty),
            new XElement("cost", cost ?? string.Empty),
            new XElement("weight", weight ?? string.Empty),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("parentid"),
            new XElement("hasmodularmount", mounts ?? string.Empty),
            new XElement("plugsintomodularmount", plugs ?? string.Empty),
            new XElement("blocksmounts", blocks ?? string.Empty),
            new XElement("forced", forced ?? string.Empty),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("minrating", minRating ?? string.Empty),
            new XElement("maxrating", maxRating ?? string.Empty),
            new XElement("ratinglabel", ratingLabel ?? string.Empty),
            new XElement("subsystems", subsystems ?? string.Empty),
            new XElement("wirelesson", "False"),
            new XElement("grade", grade ?? string.Empty),
            new XElement("location"),
            new XElement("extra", extra ?? string.Empty),
            new XElement("suite", "False"),
            new XElement("stolen", "False"),
            new XElement("essdiscount", "0"),
            new XElement("extraessadditivemultiplier", "0"),
            new XElement("extraessmultiplicativemultiplier", "1"),
            new XElement("forcegrade", forceGrade ?? string.Empty),
            new XElement("bonus"),
            new XElement("pairbonus"),
            new XElement("wirelessbonus"),
            new XElement("wirelesspairbonus"),
            new XElement("improvementsource", improvementSource ?? "Cyberware"),
            new XElement("pairinclude", new XElement("name", name ?? string.Empty)),
            new XElement("wirelesspairinclude"),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("discountedcost", "False"),
            new XElement("addtoparentess", addToParentEss ? "True" : "False"),
            new XElement("addtoparentcapacity", addToParentCapacity ? "True" : "False"),
            new XElement("isgeneware", geneware ? "True" : "False"),
            new XElement("devicerating", deviceRating ?? string.Empty));
        container.Add(ware);
        return new CharacterNode(ware);
    }

    public CharacterNode AddCyberwareChild(CharacterNode parent, string id, string name, string category, string ess, string capacity, string avail, string cost, string weight, string source, string page, string mounts, string plugs, string blocks, string forced, int rating, string minRating, string maxRating, string ratingLabel, string subsystems, string grade, string extra, string forceGrade, bool addToParentEss, bool addToParentCapacity, bool geneware, string deviceRating, string improvementSource)
    {
        if (parent == null || parent.Element == null)
            return null;
        XElement container = parent.Element.Element("children");
        if (container == null)
            parent.Element.Add(container = new XElement("children"));
        XElement ware = new XElement("cyberware",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("category", category ?? string.Empty),
            new XElement("limbslot"),
            new XElement("limbslotcount"),
            new XElement("inheritattributes", "False"),
            new XElement("ess", ess ?? string.Empty),
            new XElement("capacity", capacity ?? string.Empty),
            new XElement("avail", avail ?? string.Empty),
            new XElement("cost", cost ?? string.Empty),
            new XElement("weight", weight ?? string.Empty),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("parentid", parent.Field("guid")),
            new XElement("hasmodularmount", mounts ?? string.Empty),
            new XElement("plugsintomodularmount", plugs ?? string.Empty),
            new XElement("blocksmounts", blocks ?? string.Empty),
            new XElement("forced", forced ?? string.Empty),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("minrating", minRating ?? string.Empty),
            new XElement("maxrating", maxRating ?? string.Empty),
            new XElement("ratinglabel", ratingLabel ?? string.Empty),
            new XElement("subsystems", subsystems ?? string.Empty),
            new XElement("wirelesson", "False"),
            new XElement("grade", grade ?? string.Empty),
            new XElement("location"),
            new XElement("extra", extra ?? string.Empty),
            new XElement("suite", "False"),
            new XElement("stolen", "False"),
            new XElement("essdiscount", "0"),
            new XElement("extraessadditivemultiplier", "0"),
            new XElement("extraessmultiplicativemultiplier", "1"),
            new XElement("forcegrade", forceGrade ?? string.Empty),
            new XElement("bonus"),
            new XElement("pairbonus"),
            new XElement("wirelessbonus"),
            new XElement("wirelesspairbonus"),
            new XElement("improvementsource", improvementSource ?? "Cyberware"),
            new XElement("pairinclude", new XElement("name", name ?? string.Empty)),
            new XElement("wirelesspairinclude"),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("discountedcost", "False"),
            new XElement("addtoparentess", addToParentEss ? "True" : "False"),
            new XElement("addtoparentcapacity", addToParentCapacity ? "True" : "False"),
            new XElement("isgeneware", geneware ? "True" : "False"),
            new XElement("devicerating", deviceRating ?? string.Empty));
        container.Add(ware);
        return new CharacterNode(ware);
    }

    public CharacterNode AddSpirit(string name, int force, int services, bool bound, bool sprite, bool ignoreBoundLimit)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("spirits");
        if (container == null)
            _character.Add(container = new XElement("spirits"));
        XElement spirit = new XElement("spirit",
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("crittername"),
            new XElement("services", services.ToString()),
            new XElement("force", force.ToString()),
            new XElement("bound", bound ? "True" : "False"),
            new XElement("fettered", "False"),
            new XElement("type", sprite ? "Sprite" : "Spirit"),
            new XElement("file"),
            new XElement("relative"),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("ignoreboundspiritlimit", ignoreBoundLimit ? "True" : "False"));
        container.Add(spirit);
        return new CharacterNode(spirit);
    }

    public CharacterNode AddPower(string id, string name, string extra, string points, string adeptWay, string action, bool levels, int maxLevels, string source, string page)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("powers");
        if (container == null)
            _character.Add(container = new XElement("powers"));
        XElement power = new XElement("power",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("pointsperlevel", points ?? "0"),
            new XElement("adeptway", adeptWay ?? "0"),
            new XElement("action", action ?? string.Empty),
            new XElement("rating", "1"),
            new XElement("extrapointcost", "0"),
            new XElement("levels", levels ? "True" : "False"),
            new XElement("maxlevels", maxLevels.ToString()),
            new XElement("discounted", "False"),
            new XElement("discountedgeas", "False"),
            new XElement("bonussource"),
            new XElement("freepoints", "0"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("bonus"),
            new XElement("adeptwayrequires"),
            new XElement("enhancements"),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        container.Add(power);
        return new CharacterNode(power);
    }

    public CharacterNode AddCritterPower(string id, string name, string extra, int rating, string category, string type, string action, string range, string duration, int karma, string source, string page)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("critterpowers");
        if (container == null)
            _character.Add(container = new XElement("critterpowers"));
        XElement power = new XElement("critterpower",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("rating", rating.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("category", category ?? string.Empty),
            new XElement("type", type ?? string.Empty),
            new XElement("action", action ?? string.Empty),
            new XElement("range", range ?? string.Empty),
            new XElement("duration", duration ?? string.Empty),
            new XElement("grade", "0"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("karma", karma.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new XElement("points", "0"),
            new XElement("counttowardslimit", "True"),
            new XElement("bonus"),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("sortorder", "0"));
        container.Add(power);
        return new CharacterNode(power);
    }

    public CharacterNode AddMartialArt(string id, string name, string source, string page, int cost)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("martialarts");
        if (container == null)
            _character.Add(container = new XElement("martialarts"));
        XElement art = new XElement("martialart",
            new XElement("name", name ?? string.Empty),
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("cost", cost.ToString()),
            new XElement("isquality", "False"),
            new XElement("martialarttechniques"),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        container.Add(art);
        return new CharacterNode(art);
    }

    public CharacterNode AddMartialArtTechnique(CharacterNode art, string id, string name, string source, string page)
    {
        if (art == null)
            return null;
        XElement container = art.Element.Element("martialarttechniques");
        if (container == null)
            art.Element.Add(container = new XElement("martialarttechniques"));
        XElement technique = new XElement("martialarttechnique",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("notes"),
            new XElement("notesColor", "Black"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty));
        container.Add(technique);
        return new CharacterNode(technique);
    }

    public CharacterNode AddQuality(string id, string name, string extra, int karma, string category, string source, string page, bool contribute)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("qualities");
        if (container == null)
            _character.Add(container = new XElement("qualities"));
        XElement quality = new XElement("quality",
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("extra", extra ?? string.Empty),
            new XElement("bp", karma.ToString()),
            new XElement("implemented", "True"),
            new XElement("contributetobp", contribute ? "True" : "False"),
            new XElement("contributetolimit", "False"),
            new XElement("stagedpurchase", "False"),
            new XElement("doublecareer", "False"),
            new XElement("canbuywithspellpoints", "False"),
            new XElement("metagenic", "False"),
            new XElement("print", "True"),
            new XElement("qualitytype", category ?? string.Empty),
            new XElement("qualitysource", "Selected"),
            new XElement("mutant", "False"),
            new XElement("source", source ?? string.Empty),
            new XElement("page", page ?? string.Empty),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        container.Add(quality);
        return new CharacterNode(quality);
    }

    public CharacterNode AddInitiationGrade(int grade, bool technomancer, bool group, bool ordeal, bool schooling)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element("initiationgrades");
        if (container == null)
            _character.Add(container = new XElement("initiationgrades"));
        XElement node = new XElement("initiationgrade",
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("res", technomancer ? "True" : "False"),
            new XElement("grade", grade.ToString()),
            new XElement("group", group ? "True" : "False"),
            new XElement("ordeal", ordeal ? "True" : "False"),
            new XElement("schooling", schooling ? "True" : "False"),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        container.Add(node);
        SetField(technomancer ? "submersiongrade" : "initiategrade", grade.ToString());
        return new CharacterNode(node);
    }

    public CharacterNode AddMetamagic(string id, string name, string source, string page, int grade, bool echo)
    {
        return AddCatalogItem("metamagics", "metamagic", id, name, source, page, grade, echo ? "Echo" : "Metamagic");
    }

    public CharacterNode AddArt(string id, string name, string source, string page, int grade)
    {
        return AddCatalogItem("arts", "art", id, name, source, page, grade, "Metamagic");
    }

    public CharacterNode AddEnhancement(string id, string name, string source, string page, int grade)
    {
        return AddCatalogItem("enhancements", "enhancement", id, name, source, page, grade, "Metamagic");
    }

    private CharacterNode AddCatalogItem(string containerName, string itemName, string id, string name, string source, string page, int grade, string improvementSource)
    {
        if (_character == null)
            return null;
        XElement container = _character.Element(containerName);
        if (container == null)
            _character.Add(container = new XElement(containerName));
        XElement node = new XElement(itemName,
            new XElement("sourceid", id ?? string.Empty),
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("name", name ?? string.Empty),
            new XElement("source", source ?? string.Empty),
            new XElement("paidwithkarma", "False"),
            new XElement("page", page ?? string.Empty),
            new XElement("grade", grade.ToString()),
            new XElement("bonus"),
            new XElement("improvementsource", improvementSource),
            new XElement("notes"),
            new XElement("notesColor", "Black"));
        container.Add(node);
        return new CharacterNode(node);
    }

    public CharacterNode AddKnowledgeSkill(string name, string category)
    {
        if (_character == null)
            return null;
        XElement skills = _character.Element("newskills");
        if (skills == null)
            _character.Add(skills = new XElement("newskills"));
        XElement container = skills.Element("knoskills");
        if (container == null)
            skills.Add(container = new XElement("knoskills"));
        XElement skill = new XElement("skill",
            new XElement("guid", Guid.NewGuid().ToString("D")),
            new XElement("suid", Guid.NewGuid().ToString("D")),
            new XElement("isknowledge", "True"),
            new XElement("skillcategory", category),
            new XElement("karma", "0"),
            new XElement("base", "0"),
            new XElement("notes"),
            new XElement("buywithkarma", "False"),
            new XElement("name", name),
            new XElement("type", category));
        container.Add(skill);
        return new CharacterNode(skill);
    }

    public void FromXml(string xml)
    {
        using (StringReader reader = new StringReader(xml))
        {
            if (reader.Peek() == '\uFEFF')
                reader.Read();
            _character = XDocument.Load(reader).Root;
        }

    }

    public void SetField(string name, string value)
    {
        if (_character == null)
            return;
        XElement child = _character.Element(name);
        if (child == null)
            _character.Add(child = new XElement(name));
        child.Value = value;
    }

    private string Field(string name)
    {
        return CharacterNode.Read(_character, name);
    }

    private string ChildField(string parent, string name)
    {
        return CharacterNode.Read(_character?.Element(parent), name);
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
