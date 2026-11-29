using GestionHospitaliere.Controllers;
using GestionHospitaliere.Models;

namespace GestionHospitaliere.Views;

/// <summary>Écrans de gestion des comptes utilisateurs (réservés à l'administrateur).</summary>
public class CompteVue : VueBase
{
    public DonneesCompte SaisirNouveauCompte()
    {
        Ecran.Titre("CRÉER UN COMPTE UTILISATEUR");
        string nomUtilisateur = Ecran.LireTexte("Nom d'utilisateur");
        string motDePasse = Ecran.LireMotDePasse("Mot de passe (8 caractères minimum, lettres et chiffres)");
        string nom = Ecran.LireTexte("Nom");
        string prenom = Ecran.LireTexte("Prénom");
        string email = Ecran.LireTexte("Email");
        string telephone = Ecran.LireTexte("Téléphone");

        Role? role = ChoisirRole();
        if (role == null) throw new OperationCanceledException();

        // Un compte de rôle Médecin s'accompagne de son profil (RG-AUT-09).
        DonneesMedecin? profil = role == Role.Medecin ? SaisirProfilMedecin() : null;
        return new DonneesCompte(nomUtilisateur, motDePasse, role.Value, nom, prenom, email, telephone, profil);
    }

    public Role? ChoisirRole()
    {
        Role[] roles = Enum.GetValues<Role>();
        int choix = Ecran.Menu("Choisir un rôle", roles.Select(r => r.ToString()).ToList(), "Annuler");
        return choix == 0 ? null : roles[choix - 1];
    }

    public DonneesMedecin SaisirProfilMedecin()
    {
        Ecran.SousTitre("Profil du médecin");
        string specialite = Ecran.LireTexte("Spécialité");
        string matricule = Ecran.LireTexte("Matricule");
        TimeSpan debut = Ecran.LireHeure("Début de la plage de travail");
        TimeSpan fin = Ecran.LireHeure("Fin de la plage de travail");
        int duree = Ecran.LireEntier("Durée d'un créneau en minutes");
        return new DonneesMedecin(specialite, matricule, debut, fin, duree);
    }

    public void AfficherComptes(IList<Utilisateur> comptes)
    {
        Ecran.Titre("COMPTES UTILISATEURS");
        if (comptes.Count == 0) { Ecran.Info("Aucun compte."); return; }
        foreach (Utilisateur u in comptes) Ecran.Ligne("  " + Formater(u));
    }

    public Utilisateur? ChoisirCompte(IList<Utilisateur> comptes) =>
        Ecran.ChoisirDansListe("Choisir un compte", comptes, Formater);

    private static string Formater(Utilisateur u) =>
        $"{u.NomUtilisateur} - {u.NomComplet()} - {u.Role} - {(u.EstActif ? "actif" : "désactivé")}";

    /// <summary>Saisie de modification : un champ laissé vide conserve sa valeur actuelle.</summary>
    public (string Nom, string Prenom, string Email, string Telephone) SaisirModification(Utilisateur u)
    {
        Ecran.Titre("MODIFIER UN COMPTE");
        Ecran.Info("Laissez un champ vide pour conserver sa valeur actuelle.");
        return (GarderSiVide("Nom", u.Nom), GarderSiVide("Prénom", u.Prenom),
                GarderSiVide("Email", u.Email), GarderSiVide("Téléphone", u.Telephone));
    }

    private static string GarderSiVide(string libelle, string courant)
    {
        string saisie = Ecran.LireTexte($"{libelle} [{courant}]");
        return saisie.Length == 0 ? courant : saisie;
    }
}
