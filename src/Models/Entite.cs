using System.Text.Json.Serialization;

namespace GestionHospitaliere.Models;

/// <summary>
/// Classe abstraite dont héritent tous les éléments du modèle.
/// Elle porte les trois informations communes (voir diagramme de classes) :
/// l'identifiant UUID et les dates de création et de modification.
/// </summary>
public abstract class Entite
{
    /// <summary>
    /// Identifiant UUID généré par le système à la création (RG-TRA-01).
    /// Il n'est jamais saisi par l'utilisateur et ne change jamais.
    /// </summary>
    [JsonPropertyOrder(-3)]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Date de création, en UTC (RG-TRA-06).</summary>
    [JsonPropertyOrder(-2)]
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;

    /// <summary>Date de dernière modification, en UTC.</summary>
    [JsonPropertyOrder(-1)]
    public DateTime DateModification { get; set; } = DateTime.UtcNow;

    /// <summary>À appeler après toute modification pour mettre à jour la date de modification.</summary>
    public void Toucher() => DateModification = DateTime.UtcNow;
}
