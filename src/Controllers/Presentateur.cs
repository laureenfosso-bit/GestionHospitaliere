using GestionHospitaliere.Data;
using GestionHospitaliere.Models;

namespace GestionHospitaliere.Controllers;

/// <summary>
/// Assemble les données à afficher (noms du patient et du médecin, détail des lignes d'ordonnance)
/// à partir des identifiants stockés. Les vues reçoivent ainsi des données prêtes à l'emploi.
/// </summary>
public static class Presentateur
{
    public static string NomPatient(BaseDeDonnees bd, Guid patientId) =>
        bd.Patients.Trouver(patientId)?.NomComplet() ?? "(patient inconnu)";

    public static string NomMedecin(BaseDeDonnees bd, Guid medecinId)
    {
        Medecin? m = bd.Medecins.Trouver(medecinId);
        Utilisateur? u = m == null ? null : bd.Utilisateurs.Trouver(m.UtilisateurId);
        return u == null ? "(médecin inconnu)" : $"Dr {u.NomComplet()}";
    }

    public static RendezVousAffichage Rendez(BaseDeDonnees bd, RendezVous r) =>
        new(r, NomPatient(bd, r.PatientId), NomMedecin(bd, r.MedecinId));

    public static OrdonnanceAffichage Ordonnance(BaseDeDonnees bd, Ordonnance o)
    {
        Consultation? c = bd.Consultations.Trouver(o.ConsultationId);
        RendezVous? r = c == null ? null : bd.RendezVous.Trouver(c.RendezVousId);
        string patient = r == null ? "(patient inconnu)" : NomPatient(bd, r.PatientId);
        string medecin = r == null ? "(médecin inconnu)" : NomMedecin(bd, r.MedecinId);
        var lignes = o.Lignes.Select(l => new LigneAffichage(
            bd.Medicaments.Trouver(l.MedicamentId) is { } m ? $"{m.Nom} {m.Dosage} ({m.Forme})" : "(médicament inconnu)",
            l.Quantite, l.Posologie, l.DureeJours)).ToList();
        return new OrdonnanceAffichage(o, patient, medecin, lignes);
    }
}
