using GestionHospitaliere.Controllers;
using GestionHospitaliere.Models;

namespace GestionHospitaliere.Views;

/// <summary>Écrans de connexion, de premier lancement et de changement de mot de passe.</summary>
public class ConnexionVue : VueBase
{
    public void AfficherBienvenue()
    {
        Ecran.Titre("SYSTÈME DE GESTION HOSPITALIÈRE");
        Ecran.Info("Connectez-vous pour accéder à l'application.");
    }

    /// <summary>Demande les identifiants. Retourne null si l'utilisateur veut quitter (« q »).</summary>
    public (string NomUtilisateur, string MotDePasse)? SaisirIdentifiants()
    {
        Ecran.Ligne();
        string nom = Ecran.LireTexte("Nom d'utilisateur (q pour quitter)");
        if (nom.Equals("q", StringComparison.OrdinalIgnoreCase)) return null;
        string motDePasse = Ecran.LireMotDePasse("Mot de passe");
        return (nom, motDePasse);
    }

    public void AfficherConnexionReussie(Utilisateur utilisateur) =>
        Ecran.Succes($"Bienvenue {utilisateur.NomComplet()} ({utilisateur.Role}).");

    public void AfficherDeconnexion() => Ecran.Info("Vous êtes déconnecté.");

    // ------------------------------------------------------------------
    //  Premier lancement
    // ------------------------------------------------------------------

    /// <summary>Premier lancement : aucun compte n'existe, il faut créer l'administrateur initial.</summary>
    public DonneesCompte SaisirPremierAdministrateur()
    {
        Ecran.Titre("PREMIER LANCEMENT");
        Ecran.Info("Aucun utilisateur n'existe. Créez le compte de l'administrateur initial.");
        string nomUtilisateur = Ecran.LireTexte("Nom d'utilisateur");
        string motDePasse = Ecran.LireMotDePasse("Mot de passe (8 caractères minimum, lettres et chiffres)");
        string nom = Ecran.LireTexte("Nom");
        string prenom = Ecran.LireTexte("Prénom");
        string email = Ecran.LireTexte("Email");
        string telephone = Ecran.LireTexte("Téléphone");
        return new DonneesCompte(nomUtilisateur, motDePasse, Role.Administrateur, nom, prenom, email, telephone, null);
    }

    // ------------------------------------------------------------------
    //  Changement de mot de passe
    // ------------------------------------------------------------------

    public (string Ancien, string Nouveau) SaisirChangementMotDePasse()
    {
        Ecran.Titre("CHANGER MON MOT DE PASSE");
        string ancien = Ecran.LireMotDePasse("Mot de passe actuel");
        string nouveau = Ecran.LireMotDePasse("Nouveau mot de passe");
        return (ancien, nouveau);
    }
}
