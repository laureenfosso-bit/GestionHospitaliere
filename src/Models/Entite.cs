using System.Text.Json.Serialization;

namespace GestionHospitaliere.Models;

/// Classe abstraite dont héritent tous les éléments du modèle.
/// Elle porte les trois informations communes (voir diagramme de classes) :
/// l'identifiant UUID et les dates de création et de modification

public abstract class Entite
{

    /// Identifiant UUID généré par le système à la création (RG-TRA-01).
    /// Il n'est jamais saisi par l'utilisateur et ne change jamais.
    
    [JsonPropertyOrder(-3)]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// Date de création, en UTC (RG-TRA-06)
    [JsonPropertyOrder(-2)]
    public DateTime DateCreation { get; set; } = DateTime.UtcNow;

    /// Date de dernière modification, en UTC
    [JsonPropertyOrder(-1)]
    public DateTime DateModification { get; set; } = DateTime.UtcNow;

    /// À appeler après toute modification pour mettre à jour la date de modification
    public void Toucher() => DateModification = DateTime.UtcNow;
}
