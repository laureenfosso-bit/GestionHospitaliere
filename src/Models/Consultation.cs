using GestionHospitaliere.Exceptions;

namespace GestionHospitaliere.Models;

/// <summary>
/// Acte médical réalisé à partir d'un rendez-vous.
/// Elle ne stocke ni le patient ni le médecin : ils se déduisent du rendez-vous,
/// ce qui évite toute incohérence (une seule source de vérité).
/// </summary>
public class Consultation : Entite
{
    /// <summary>Référence obligatoire et unique : une seule consultation par rendez-vous (RG-CON-03).</summary>
    public Guid RendezVousId { get; set; }
    public DateTime DateHeure { get; set; }
    public string? Symptomes { get; set; }
    public string? Diagnostic { get; set; }
    public string? Notes { get; set; }
    public StatutConsultation Statut { get; set; } = StatutConsultation.EnCours;

    // Constantes relevées (facultatives)
    public double? Poids { get; set; }                           // en kg
    public double? Temperature { get; set; }                     // en °C
    public string? Tension { get; set; }                         // par exemple "12/8"

    /// <summary>Met à jour la saisie médicale. Impossible une fois la consultation terminée (RG-CON-06).</summary>
    public void ModifierSaisie(string? symptomes, string? diagnostic, string? notes,
                               double? poids, double? temperature, string? tension)
    {
        if (Statut == StatutConsultation.Terminee)
            throw new OperationInterditeException("La consultation est terminée : elle n'est plus modifiable.");

        Symptomes = symptomes;
        Diagnostic = diagnostic;
        Notes = notes;
        Poids = poids;
        Temperature = temperature;
        Tension = tension;
        Toucher();
    }

    /// <summary>Termine la consultation. Le diagnostic est obligatoire (RG-CON-04).</summary>
    public void Terminer()
    {
        if (Statut == StatutConsultation.Terminee)
            throw new OperationInterditeException("La consultation est déjà terminée.");
        if (string.IsNullOrWhiteSpace(Diagnostic))
            throw new ValidationException("Le diagnostic est obligatoire pour terminer la consultation.");

        Statut = StatutConsultation.Terminee;
        Toucher();
    }
}
