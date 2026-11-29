using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GestionHospitaliere.Data;

/// <summary>
/// Options de sérialisation JSON communes à tous les dépôts. Elles appliquent les conventions du projet :
/// clés en camelCase, énumérations en texte, dates en ISO 8601 (UTC), accents conservés tels quels,
/// UUID en minuscules (format par défaut de System.Text.Json).
/// </summary>
public static class OptionsJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };
}
