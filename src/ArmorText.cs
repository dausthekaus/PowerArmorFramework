using System.Globalization;
using System.Text.Json;
using Meitou.Localisation;

namespace PowerArmorFramework;

/// <summary>Resolve the same catalog in the item data phase and in the inventory UI.</summary>
internal sealed class ArmorText
{
    private readonly Dictionary<string, string> _messages;
    internal ArmorText(string folder, string? language = null, Action<string>? log = null)
    {
        Dictionary<string, string> Read(string code) =>
            JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(folder, "locales", code + ".json")))
            ?? throw new InvalidDataException("Empty translation file.");
        _messages = Read("en_GB");
        language ??= Loc.Language.Code;
        if (language == "en_GB" || Path.GetFileName(language) != language ||
            !File.Exists(Path.Combine(folder, "locales", language + ".json"))) return;
        try
        {
            foreach (var (key, value) in Read(language))
            {
                if (string.IsNullOrWhiteSpace(value)) continue;
                try
                {
                    if (System.Text.CompositeFormat.Parse(value).MinimumArgumentCount <=
                        System.Text.CompositeFormat.Parse(_messages.GetValueOrDefault(key, "")).MinimumArgumentCount)
                        _messages[key] = value;
                }
                catch (FormatException) { log?.Invoke($"Invalid translation placeholder in {language}: {key}"); }
            }
        }
        catch (Exception e) when (e is IOException or JsonException or InvalidDataException or UnauthorizedAccessException)
        { log?.Invoke($"Using English for {language}: {e.Message}"); }
    }

    internal string this[string key] => _messages[key];
    internal string Format(string key, params object[] values) => string.Format(CultureInfo.InvariantCulture, this[key], values);
    internal string? Description(ModuleDefinition module) => _messages.GetValueOrDefault(module.Id + ".description");
    internal string Name(ModuleDefinition module) => _messages.GetValueOrDefault(module.Id, module.Name);
}
