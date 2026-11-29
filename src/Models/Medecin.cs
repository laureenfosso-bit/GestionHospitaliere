namespace GestionHospitaliere.Models;

/// <summary>
/// Profil complémentaire d'un utilisateur ayant le rôle Médecin.
/// Il porte la spécialité, le matricule et la plage de travail quotidienne
/// qui sert à contrôler les rendez-vous (RG-RDV-04).
/// </summary>
public class Medecin : Entite
{
    /// <summary>Référence unique vers l'utilisateur de rôle Médecin.</summary>
    public Guid UtilisateurId { get; set; }
    public string Specialite { get; set; } = string.Empty;
    public string Matricule { get; set; } = string.Empty;        // unique

    /// <summary>Début de la plage de travail, en heure locale (par exemple 08:00:00).</summary>
    public TimeSpan HeureDebut { get; set; }

    /// <summary>Fin de la plage de travail, en heure locale (par exemple 16:00:00).</summary>
    public TimeSpan HeureFin { get; set; }

    /// <summary>Durée standard d'un rendez-vous, en minutes.</summary>
    public int DureeCreneauMinutes { get; set; }

    /// <summary>
    /// Vrai si un rendez-vous commençant à <paramref name="debutUtc"/> et durant
    /// <paramref name="dureeMinutes"/> minutes tient dans la plage de travail du médecin
    /// (comparaison en heure locale, sur une seule journée).
    /// </summary>
    public bool EstDansPlage(DateTime debutUtc, int dureeMinutes)
    {
        DateTime debut = debutUtc.ToLocalTime();
        DateTime fin = debut.AddMinutes(dureeMinutes);
        return debut.Date == fin.Date && debut.TimeOfDay >= HeureDebut && fin.TimeOfDay <= HeureFin;
    }
}
