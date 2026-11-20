using System.Xml;
using System.Xml.Serialization;
using MCRA.General.SettingsDefinitions;
using MCRA.Utils.Xml;

namespace MCRA.General.Action.Settings;

public enum McraLoopType {
    Undefined,
    Scoping,
    DataSource,
    Setting,
    Complex
}

/// <summary>
/// Class to deserialize only the deserialized version info from
/// a full loop settings XML
/// </summary>
[XmlRoot("LoopSettings")]
public class LoopSettingsInfo {
    //structure holding version information of the MCRA version these settings
    //initialize with a new instance, containing only zeroes
    public virtual McraVersionInfo McraVersion { get; set; } = new();
}

/// <summary>
/// Class to deserialize action settings that contain a scoping loop definition
/// </summary>
[XmlRoot("Project")]
public class ActionLoopSettings {
    public HashSet<ScopingType> LoopScopingTypes { get; set; } = [];
}

/// <summary>
/// Full class definition abstract class
/// </summary>
public class LoopSettings {
    public virtual int Id { get; set; }
    public virtual string Name { get; set; }
    public virtual string ShortName { get; set; }
    public virtual string Description { get; set; }
    public virtual McraVersionInfo McraVersion { get; set; } = new();
    public virtual McraLoopType LoopType { get; set; } = McraLoopType.Scoping;
    [XmlAnyElement]
    public virtual XmlElement LoopConfiguration { get; set; }

    //default parameterless constructor
    public LoopSettings() {
    }

    //initialize from old style LoopScopingTypes hashset
    public LoopSettings(object config) => SetConfiguration(config);

    public void SetConfiguration(object config) {
        LoopType = config switch {
            ScopeLoopConfig => McraLoopType.Scoping,
            DataSourceLoopConfig => McraLoopType.DataSource,
            SettingLoopConfig => McraLoopType.Setting,
            ComplexLoopConfig => McraLoopType.Complex,
            _ => throw new ArgumentException($"Not a valid object type for configuration ({config.GetType().FullName})"),
        };

        var objectXml = XmlSerialization.ToXml(config);
        var xmlDoc = new XmlDocument();
        var obj = xmlDoc.CreateElement("root");
        obj.InnerXml = objectXml;
        var elem = xmlDoc.CreateElement(nameof(LoopConfiguration));
        elem.InnerXml = obj.FirstChild.InnerXml;
        LoopConfiguration = elem;
    }

    public T GetConfig<T>() {
        var currentLoopType = typeof(T).Name switch {
            nameof(ScopeLoopConfig) => McraLoopType.Scoping,
            nameof(DataSourceLoopConfig) => McraLoopType.DataSource,
            nameof(SettingLoopConfig) => McraLoopType.Setting,
            nameof(ComplexLoopConfig) => McraLoopType.Complex,
            _ => McraLoopType.Undefined
        };

        return LoopType == currentLoopType
            ? XmlSerialization.FromXml<T>(LoopConfiguration.OuterXml)
            : default;
    }
}

[XmlRoot(nameof(LoopSettings.LoopConfiguration))]
public class ScopeLoopConfig {
    public ScopingType ScopingType { get; set; }
}

[XmlRoot(nameof(LoopSettings.LoopConfiguration))]
public class DataSourceLoopConfig {
    public SourceTableGroup SourceTableGroup { get; set; }
    [XmlArrayItem("Name")]
    public HashSet<string> NamesFilter { get; set; } = null;
    public bool ExcludeNames { get; set; } = false;
}

[XmlRoot(nameof(LoopSettings.LoopConfiguration))]
public class SettingLoopConfig {
    public ActionType ActionType { get; set; }
    public SettingsItemType SettingsItemType { get; set; }
    [XmlArrayItem("Value")]
    public string[] LoopValues { get; set; }
}

[XmlRoot(nameof(LoopSettings.LoopConfiguration))]
public class ComplexLoopConfig {
    [XmlArrayItem("LoopItem")]
    public ComplexLoopItem[] LoopItems { get; set; }
}
