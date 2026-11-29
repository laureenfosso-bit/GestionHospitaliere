using GestionHospitaliere.Controllers;

namespace GestionHospitaliere.Views;

/// <summary>Écrans du module Rendez-vous : choix du médecin, saisie du créneau, plannings.</summary>
public class RendezVousVue : VueBase
{
    public MedecinAffichage? ChoisirMedecin(IList<MedecinAffichage> medecins) =>
        Ecran.ChoisirDansListe("Choisir un médecin", medecins, m => $"{m.Nom} - {m.Specialite}");

    public DateTime SaisirDateHeure(string libelle) => Ecran.LireDateHeure(libelle);

    public string SaisirMotif() => Ecran.LireTexte("Motif du rendez-vous");

    public string SaisirMotifAnnulation() => Ecran.LireTexte("Motif de l'annulation");

    /// <summary>Affiche une liste de rendez-vous (planning d'un médecin ou rendez-vous du médecin connecté).</summary>
    public void AfficherRendezVous(string titre, IList<RendezVousAffichage> rendezVous)
    {
        Ecran.Titre(titre);
        if (rendezVous.Count == 0) { Ecran.Info("Aucun rendez-vous."); return; }
        foreach (RendezVousAffichage r in rendezVous) Ecran.Ligne("  " + Formater(r));
    }

    public RendezVousAffichage? ChoisirRendezVous(IList<RendezVousAffichage> rendezVous) =>
        Ecran.ChoisirDansListe("Choisir un rendez-vous", rendezVous, Formater);

    public void AfficherConfirmation(RendezVousAffichage r) =>
        Ecran.Succes($"Rendez-vous planifié le {Ecran.DateHeure(r.Rdv.DateHeureDebut)} " +
                     $"({r.Rdv.DureeMinutes} min) avec {r.Medecin} pour {r.Patient}.");

    /// <summary>Ligne de liste : date, durée, patient, médecin, statut et motif.</summary>
    public static string Formater(RendezVousAffichage r) =>
        $"{Ecran.DateHeure(r.Rdv.DateHeureDebut)} ({r.Rdv.DureeMinutes} min) - {r.Patient} - {r.Medecin} - " +
        $"{Libelles.Statut(r.Rdv.Statut)} - {r.Rdv.Motif}" +
        (r.Rdv.MotifAnnulation != null ? $" [annulé : {r.Rdv.MotifAnnulation}]" : "");
}
