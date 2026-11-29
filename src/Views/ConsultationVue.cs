using GestionHospitaliere.Controllers;
using GestionHospitaliere.Models;

namespace GestionHospitaliere.Views;

/// <summary>Écrans du module Consultations : rendez-vous du jour, saisie médicale, ordonnances, dossier médical.</summary>
public class ConsultationVue : VueBase
{
    public void AfficherRendezVousDuJour(IList<RendezVousAffichage> rendezVous)
    {
        Ecran.Titre("RENDEZ-VOUS DU JOUR");
        if (rendezVous.Count == 0) { Ecran.Info("Aucun rendez-vous aujourd'hui."); return; }
        foreach (RendezVousAffichage r in rendezVous) Ecran.Ligne("  " + RendezVousVue.Formater(r));
    }

    public RendezVousAffichage? ChoisirRendezVous(IList<RendezVousAffichage> rendezVous) =>
        Ecran.ChoisirDansListe("Choisir un rendez-vous", rendezVous, RendezVousVue.Formater);

    public ConsultationAffichage? ChoisirConsultation(IList<ConsultationAffichage> consultations) =>
        Ecran.ChoisirDansListe("Choisir une consultation", consultations,
            c => $"{Ecran.DateHeure(c.Consultation.DateHeure)} - {c.Patient} - {Libelles.Statut(c.Consultation.Statut)}");

    public OrdonnanceAffichage? ChoisirOrdonnance(IList<OrdonnanceAffichage> ordonnances) =>
        Ecran.ChoisirDansListe("Choisir une ordonnance", ordonnances, FormaterOrdonnance);

    /// <summary>Saisie médicale. Pour une consultation existante, un champ laissé vide conserve sa valeur.</summary>
    public DonneesConsultation SaisirConsultation(Consultation existant)
    {
        Ecran.Titre("SAISIE MÉDICALE");
        Ecran.Info("Laissez un champ vide pour conserver sa valeur actuelle.");
        string? symptomes = Garder("Symptômes", existant.Symptomes);
        string? diagnostic = Garder("Diagnostic", existant.Diagnostic);
        string? notes = Garder("Notes", existant.Notes);
        double? poids = Ecran.LireDecimalFacultatif($"Poids en kg [{existant.Poids?.ToString() ?? "-"}]") ?? existant.Poids;
        double? temperature = Ecran.LireDecimalFacultatif($"Température en °C [{existant.Temperature?.ToString() ?? "-"}]") ?? existant.Temperature;
        string? tension = Garder("Tension (par exemple 12/8)", existant.Tension);
        return new DonneesConsultation(symptomes, diagnostic, notes, poids, temperature, tension);
    }

    private static string? Garder(string libelle, string? courant)
    {
        string saisie = Ecran.LireTexte($"{libelle} [{courant ?? "-"}]");
        return saisie.Length == 0 ? courant : saisie;
    }

    public void AfficherConsultationDemarree(RendezVousAffichage r) =>
        Ecran.Succes($"Consultation démarrée pour {r.Patient}.");

    // ------------------------------------------------------------------
    //  Ordonnances
    // ------------------------------------------------------------------

    public Medicament? ChoisirMedicament(IList<Medicament> medicaments) =>
        Ecran.ChoisirDansListe("Choisir un médicament", medicaments, m => $"{m.Code} - {m.Nom} {m.Dosage} ({m.Forme})");

    public (int Quantite, string Posologie, int? DureeJours) SaisirLigne()
    {
        int quantite = Ecran.LireEntier("Quantité");
        string posologie = Ecran.LireTexte("Posologie (par exemple 1 comprimé 3 fois par jour)");
        int? duree = Ecran.LireEntierFacultatif("Durée en jours");
        return (quantite, posologie, duree);
    }

    public void AfficherOrdonnance(OrdonnanceAffichage o)
    {
        Ecran.SousTitre($"Ordonnance du {Ecran.DateHeure(o.Ordonnance.DateEmission)} - {Libelles.Statut(o.Ordonnance.Statut)}");
        Ecran.Ligne($"  Patient : {o.Patient}   Médecin : {o.Medecin}");
        foreach (LigneAffichage l in o.Lignes)
            Ecran.Ligne($"  - {l.Medicament} : {l.Quantite} unité(s), {l.Posologie}{(l.DureeJours != null ? $", pendant {l.DureeJours} jour(s)" : "")}");
    }

    public static string FormaterOrdonnance(OrdonnanceAffichage o) =>
        $"{Ecran.DateHeure(o.Ordonnance.DateEmission)} - {o.Patient} - {o.Lignes.Count} médicament(s) - {Libelles.Statut(o.Ordonnance.Statut)}";

    // ------------------------------------------------------------------
    //  Dossier médical
    // ------------------------------------------------------------------

    /// <summary>Affiche le dossier médical : le patient et l'ensemble de ses consultations et ordonnances.</summary>
    public void AfficherDossier(Patient patient, IList<EntreeDossier> entrees)
    {
        Ecran.Titre($"DOSSIER MÉDICAL - {patient.NomComplet()} ({patient.NumeroDossier})");
        Ecran.Ligne($"  Groupe sanguin : {Libelles.Groupe(patient.GroupeSanguin)}   " +
                    $"Allergies : {(patient.Allergies.Count == 0 ? "aucune" : string.Join(", ", patient.Allergies))}");
        if (entrees.Count == 0) { Ecran.Info("Aucune consultation enregistrée."); return; }

        foreach (EntreeDossier e in entrees)
        {
            Ecran.Ligne();
            Ecran.SousTitre($"Consultation du {Ecran.DateHeure(e.Consultation.DateHeure)} - {e.Medecin} - {Libelles.Statut(e.Consultation.Statut)}");
            Ecran.Ligne($"  Motif      : {e.Rdv.Motif}");
            Ecran.Ligne($"  Symptômes  : {e.Consultation.Symptomes ?? "-"}");
            Ecran.Ligne($"  Diagnostic : {e.Consultation.Diagnostic ?? "-"}");
            Ecran.Ligne($"  Notes      : {e.Consultation.Notes ?? "-"}");
            Ecran.Ligne($"  Constantes : poids {e.Consultation.Poids?.ToString() ?? "-"} kg, " +
                        $"température {e.Consultation.Temperature?.ToString() ?? "-"} °C, tension {e.Consultation.Tension ?? "-"}");
            foreach (OrdonnanceAffichage o in e.Ordonnances) AfficherOrdonnance(o);
        }
    }
}
