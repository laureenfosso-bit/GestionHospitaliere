namespace GestionHospitaliere.Models;

// Créneau réservé entre un patient et un médecin (module Rendez-vous)
public class RendezVous : Entite
{
    public Guid PatientId { get; set; }
    public Guid MedecinId { get; set; }

    // Début du rendez-vous, en UTC
    public DateTime DateHeureDebut { get; set; }
    public int DureeMinutes { get; set; }
    public string Motif { get; set; } = string.Empty;
    public StatutRendezVous Statut { get; set; } = StatutRendezVous.Planifie;

    // Obligatoire si et seulement si le statut est Annule (RG-RDV-09)
    public string? MotifAnnulation { get; set; }

    // Utilisateur (réceptionniste) qui a créé le rendez-vous
    public Guid CreeParId { get; set; }

    // Fin du rendez-vous (début + durée)
    public DateTime DateHeureFin() => DateHeureDebut.AddMinutes(DureeMinutes);

    // Vrai si les deux créneaux se recouvrent (RG-RDV-05, RG-RDV-06)
    public bool SeChevaucheAvec(RendezVous autre) =>
        DateHeureDebut < autre.DateHeureFin() && autre.DateHeureDebut < DateHeureFin();
}
