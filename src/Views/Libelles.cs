using GestionHospitaliere.Models;

namespace GestionHospitaliere.Views;

/// <summary>Libellés lisibles des valeurs d'énumération, pour l'affichage uniquement.</summary>
public static class Libelles
{
    public static string Groupe(GroupeSanguin g) => g switch
    {
        GroupeSanguin.APositif => "A+", GroupeSanguin.ANegatif => "A-",
        GroupeSanguin.BPositif => "B+", GroupeSanguin.BNegatif => "B-",
        GroupeSanguin.ABPositif => "AB+", GroupeSanguin.ABNegatif => "AB-",
        GroupeSanguin.OPositif => "O+", GroupeSanguin.ONegatif => "O-",
        _ => "Inconnu"
    };

    public static string Statut(StatutRendezVous s) => s switch
    {
        StatutRendezVous.Planifie => "Planifié",
        StatutRendezVous.Honore => "Honoré",
        _ => "Annulé"
    };

    public static string Statut(StatutConsultation s) => s == StatutConsultation.EnCours ? "En cours" : "Terminée";

    public static string Statut(StatutOrdonnance s) => s switch
    {
        StatutOrdonnance.Emise => "Émise",
        StatutOrdonnance.Delivree => "Délivrée",
        _ => "Annulée"
    };

    public static string Type(TypeMouvement t) => t switch
    {
        TypeMouvement.Entree => "Entrée",
        TypeMouvement.Sortie => "Sortie",
        _ => "Correction"
    };
}
