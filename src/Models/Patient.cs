namespace GestionHospitaliere.Models;

// Personne prise en charge par l'établissement (module Patients).
// Le dossier médical n'est pas une classe : c'est le patient et l'ensemble de
// ses consultations et ordonnances, retrouvés en passant par ses rendez-vous
public class Patient : Entite
{
    // Code lisible généré automatiquement (par exemple PAT-2026-0001), unique et non modifiable
    public string NumeroDossier { get; set; } = string.Empty;
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public DateTime DateNaissance { get; set; }                  // pas dans le futur (RG-PAT-03)
    public Sexe Sexe { get; set; }
    public string Telephone { get; set; } = string.Empty;
    public string? Adresse { get; set; }
    public GroupeSanguin GroupeSanguin { get; set; } = GroupeSanguin.Inconnu;
    public List<string> Allergies { get; set; } = new();         // vide si aucune
    public string? PersonneAPrevenirNom { get; set; }
    public string? PersonneAPrevenirTelephone { get; set; }

    // Un patient archivé reste consultable mais ne peut plus recevoir de rendez-vous (RG-PAT-07)
    public bool EstArchive { get; set; }

    public string NomComplet() => $"{Prenom} {Nom}";

    // Âge en années révolues à la date du jour
    public int CalculerAge()
    {
        DateTime aujourdhui = DateTime.UtcNow.Date;
        int age = aujourdhui.Year - DateNaissance.Year;
        if (DateNaissance.Date > aujourdhui.AddYears(-age)) age--;
        return age;
    }
}
