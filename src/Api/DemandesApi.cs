using GestionHospitaliere.Models;

namespace GestionHospitaliere.Api;

// =====================================================================
//  Corps des requêtes et des réponses de l'API.
//  Pour la création de comptes, de patients, de consultations et de médicaments,
//  l'API réutilise directement les objets de transfert des contrôleurs
//  (DonneesCompte, DonneesPatient, DonneesConsultation, DonneesMedicament).
// =====================================================================

public record ConnexionDemande(string NomUtilisateur, string MotDePasse);

public record ConnexionReponse(string Jeton, DateTime ExpireLe, CompteDto Utilisateur);

public record ChangementMotDePasseDemande(string Ancien, string Nouveau);

public record ModificationCompteDemande(string Nom, string Prenom, string Email, string Telephone);

public record RoleDemande(Role Role, Controllers.DonneesMedecin? Medecin);

public record RendezVousDemande(Guid PatientId, Guid MedecinId, DateTime DateHeureDebut, string Motif);

public record ReportDemande(DateTime NouvelleDateHeure);

public record AnnulationDemande(string Motif);

public record ConsultationDemande(Guid RendezVousId);

public record LigneDemande(Guid MedicamentId, int Quantite, string Posologie, int? DureeJours);

public record OrdonnanceDemande(List<LigneDemande> Lignes);

public record MedicamentDemande(string Code, string Nom, string Forme, string Dosage, int SeuilAlerte,
                                DateTime DatePeremption, int StockInitial);

public record EntreeDemande(int Quantite, string? Motif);

public record CorrectionDemande(int Quantite, string Motif);

/// <summary>
/// Représentation publique d'un compte : l'empreinte du mot de passe et le sel
/// ne sont JAMAIS renvoyés par l'API.
/// </summary>
public record CompteDto(Guid Id, string NomUtilisateur, Role Role, string Nom, string Prenom, string Email,
                        string Telephone, bool EstActif, DateTime? DerniereConnexion)
{
    public static CompteDto De(Utilisateur u) =>
        new(u.Id, u.NomUtilisateur, u.Role, u.Nom, u.Prenom, u.Email, u.Telephone, u.EstActif, u.DerniereConnexion);
}
