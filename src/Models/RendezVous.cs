namespace GestionHospitaliere.Models;

/// <summary>Créneau réservé entre un patient et un médecin (module Rendez-vous).</summary>
public class RendezVous : Entite
{
    public Guid PatientId { get; set; }
    public Guid MedecinId { get; set; }

    /// <summary>Début du rendez-vous, en UTC.</summary>
    public DateTime DateHeureDebut { get; set; }
    public int DureeMinutes { get; set; }
    public string Motif { get; set; } = string.Empty;
    public StatutRendezVous Statut { get; set; } = StatutRendezVous.Planifie;

    /// <summary>Obligatoire si et seulement si le statut est Annule (RG-RDV-09).</summary>
    public string? MotifAnnulation { get; set; }

    /// <summary>Utilisateur (réceptionniste) qui a créé le rendez-vous.</summary>
    public Guid CreeParId { get; set; }

    /// <summary>Fin du rendez-vous (début + durée).</summary>
    public DateTime DateHeureFin() => DateHeureDebut.AddMinutes(DureeMinutes);

    /// <summary>Vrai si les deux créneaux se recouvrent (RG-RDV-05, RG-RDV-06).</summary>
    public bool SeChevaucheAvec(RendezVous autre) =>
        DateHeureDebut < autre.DateHeureFin() && autre.DateHeureDebut < DateHeureFin();
}
