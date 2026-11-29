namespace GestionHospitaliere.Models;

// Profil complémentaire d'un utilisateur ayant le rôle Médecin.
// Il porte la spécialité, le matricule et la plage de travail quotidienne
// qui sert à contrôler les rendez-vous (RG-RDV-04)
public class Medecin : Entite
{
    // Référence unique vers l'utilisateur de rôle Médecin
    public Guid UtilisateurId { get; set; }
    public string Specialite { get; set; } = string.Empty;
    public string Matricule { get; set; } = string.Empty;        // unique

    // Début de la plage de travail, en heure locale (par exemple 08:00:00)
    public TimeSpan HeureDebut { get; set; }

    // Fin de la plage de travail, en heure locale (par exemple 16:00:00)
    public TimeSpan HeureFin { get; set; }

    // Durée standard d'un rendez-vous, en minutes
    public int DureeCreneauMinutes { get; set; }

    // (comparaison en heure locale, sur une seule journée)
    public bool EstDansPlage(DateTime debutUtc, int dureeMinutes)
    {
        DateTime debut = debutUtc.ToLocalTime();
        DateTime fin = debut.AddMinutes(dureeMinutes);
        return debut.Date == fin.Date && debut.TimeOfDay >= HeureDebut && fin.TimeOfDay <= HeureFin;
    }
}
