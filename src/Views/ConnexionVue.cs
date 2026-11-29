using GestionHospitaliere.Controllers;
using GestionHospitaliere.Models;

namespace GestionHospitaliere.Views;

// Écrans de connexion, de premier lancement et de changement de mot de passe
public class ConnexionVue : VueBase
{
    public void AfficherBienvenue()
    {
        Ecran.Titre("SYSTÈME DE GESTION HOSPITALIÈRE");
        Ecran.Info("Connectez-vous pour accéder à l'application");
    }

    // Demande les identifiants. Retourne null si l'utilisateur veut quitter (« q »)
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

    //  Premier lancement

    // Premier lancement : aucun compte n'existe, il faut créer l'administrateur initial
    public DonneesCompte SaisirPremierAdministrateur()
    {
        Ecran.Titre("Premier lancement");
        Ecran.Info("Aucun utilisateur n'existe. Créez le compte de l'administrateur initial.");
        string nomUtilisateur = Ecran.LireTexte("Nom d'utilisateur");
        string motDePasse = Ecran.LireMotDePasse("Mot de passe (8 caractères minimum, lettres et chiffres)");
        string nom = Ecran.LireTexte("Nom");
        string prenom = Ecran.LireTexte("Prénom");
        string email = Ecran.LireTexte("Email");
        string telephone = Ecran.LireTexte("Téléphone");
        return new DonneesCompte(nomUtilisateur, motDePasse, Role.Administrateur, nom, prenom, email, telephone, null);
    }

    //  Changement de mot de passe

    public (string Ancien, string Nouveau) SaisirChangementMotDePasse()
    {
        Ecran.Titre("Changer mon mots de passe");
        string ancien = Ecran.LireMotDePasse("Mot de passe actuel");
        string nouveau = Ecran.LireMotDePasse("Nouveau mot de passe");
        return (ancien, nouveau);
    }
}
