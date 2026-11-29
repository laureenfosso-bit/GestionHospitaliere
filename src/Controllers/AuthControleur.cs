using GestionHospitaliere.Data;
using GestionHospitaliere.Exceptions;
using GestionHospitaliere.Models;
using GestionHospitaliere.Views;

namespace GestionHospitaliere.Controllers;

/// <summary>
/// Module 1 : authentification et gestion des comptes.
/// Règles appliquées : RG-AUT-01 à RG-AUT-13 (connexion, verrouillage, rôles, comptes, mots de passe).
/// </summary>
public class AuthControleur : ControleurBase<ConnexionVue>
{
    private readonly CompteVue _compteVue;

    public AuthControleur(BaseDeDonnees bd, Session session, ConnexionVue vue, CompteVue compteVue)
        : base(bd, session, vue) => _compteVue = compteVue;

    // ==================================================================
    //  Logique métier (testable sans console)
    // ==================================================================

    /// <summary>Vrai tant qu'aucun compte n'existe (premier lancement de l'application).</summary>
    public bool AucunUtilisateur() => Bd.Utilisateurs.Elements.Count == 0;

    /// <summary>
    /// Connexion (diagramme de séquence « Se connecter »). Ouvre la session si les identifiants sont corrects.
    /// Ordre des contrôles : champs, existence, verrouillage, désactivation, mot de passe.
    /// </summary>
    public Utilisateur SeConnecter(string? nomUtilisateur, string? motDePasse)
    {
        // RG-AUT-01 : champs obligatoires
        if (string.IsNullOrWhiteSpace(nomUtilisateur) || string.IsNullOrEmpty(motDePasse))
            throw new ValidationException("Le nom d'utilisateur et le mot de passe sont obligatoires.");

        Utilisateur? utilisateur = Bd.Utilisateurs.Elements.FirstOrDefault(u =>
            string.Equals(u.NomUtilisateur, nomUtilisateur.Trim(), StringComparison.OrdinalIgnoreCase));

        // RG-AUT-02 : message identique que l'identifiant ou le mot de passe soit faux
        if (utilisateur == null)
            throw new IdentifiantsInvalidesException();

        // RG-AUT-13 : compte verrouillé
        if (utilisateur.EstVerrouille())
        {
            int minutes = (int)Math.Ceiling((utilisateur.VerrouilleJusqua!.Value - DateTime.UtcNow).TotalMinutes);
            throw new CompteVerrouilleException($"Compte verrouillé : réessayez dans {minutes} minute(s).");
        }

        // RG-AUT-03 : compte désactivé
        if (!utilisateur.EstActif)
            throw new CompteDesactiveException();

        if (!utilisateur.VerifierMotDePasse(motDePasse))
        {
            // Échec : le compteur est incrémenté et sauvegardé ; au 5e échec le compte est verrouillé 1 heure.
            Bd.Transaction(utilisateur.EnregistrerEchec, Bd.Utilisateurs);
            if (utilisateur.EstVerrouille())
                throw new CompteVerrouilleException("Compte verrouillé pour 1 heure après 5 échecs consécutifs.");
            throw new IdentifiantsInvalidesException();
        }

        // RG-AUT-04 : succès, compteur remis à zéro et dernière connexion mise à jour
        Bd.Transaction(() =>
        {
            utilisateur.ReinitialiserEchecs();
            utilisateur.DerniereConnexion = DateTime.UtcNow;
        }, Bd.Utilisateurs);

        Session.Ouvrir(utilisateur);
        return utilisateur;
    }

    public void SeDeconnecter() => Session.Fermer();

    /// <summary>Crée l'administrateur initial, uniquement tant qu'aucun compte n'existe.</summary>
    public Utilisateur CreerPremierAdministrateur(DonneesCompte donnees)
    {
        if (!AucunUtilisateur())
            throw new OperationInterditeException("Des comptes existent déjà : l'administrateur initial ne peut plus être créé ainsi.");
        return CreerCompteInterne(donnees with { Role = Role.Administrateur, Medecin = null });
    }

    /// <summary>Crée un compte utilisateur (RG-AUT-06 : administrateur uniquement).</summary>
    public Utilisateur CreerCompte(DonneesCompte donnees)
    {
        Session.ExigerRole(Role.Administrateur);
        return CreerCompteInterne(donnees);
    }

    private Utilisateur CreerCompteInterne(DonneesCompte d)
    {
        // Validité (RG-AUT-07, RG-AUT-08)
        string nomUtilisateur = Validateur.NomUtilisateurValide(d.NomUtilisateur);
        Validateur.MotDePasseRobuste(d.MotDePasse);
        string nom = Validateur.Obligatoire(d.Nom, "Nom");
        string prenom = Validateur.Obligatoire(d.Prenom, "Prénom");
        string email = Validateur.EmailValide(d.Email);
        string telephone = Validateur.TelephoneValide(d.Telephone);

        // Unicité (RG-AUT-07)
        if (Bd.Utilisateurs.Elements.Any(u => string.Equals(u.NomUtilisateur, nomUtilisateur, StringComparison.OrdinalIgnoreCase)))
            throw new DoublonException("Ce nom d'utilisateur existe déjà.");
        if (Bd.Utilisateurs.Elements.Any(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)))
            throw new DoublonException("Cette adresse email est déjà utilisée.");

        var utilisateur = new Utilisateur
        {
            NomUtilisateur = nomUtilisateur, Role = d.Role, Nom = nom, Prenom = prenom,
            Email = email, Telephone = telephone, EstActif = true
        };
        utilisateur.DefinirMotDePasse(d.MotDePasse);

        // RG-AUT-09 : un compte Médecin crée aussi son profil
        Medecin? profil = d.Role == Role.Medecin ? ConstruireProfilMedecin(utilisateur.Id, d.Medecin) : null;

        Bd.Transaction(() =>
        {
            Bd.Utilisateurs.Ajouter(utilisateur);
            if (profil != null) Bd.Medecins.Ajouter(profil);
        }, Bd.Utilisateurs, Bd.Medecins);

        return utilisateur;
    }

    private Medecin ConstruireProfilMedecin(Guid utilisateurId, DonneesMedecin? p)
    {
        if (p == null) throw new ValidationException("Le profil du médecin est obligatoire pour le rôle Médecin.");

        string specialite = Validateur.Obligatoire(p.Specialite, "Spécialité");
        string matricule = Validateur.Obligatoire(p.Matricule, "Matricule");
        if (Bd.Medecins.Elements.Any(m => string.Equals(m.Matricule, matricule, StringComparison.OrdinalIgnoreCase)))
            throw new DoublonException("Ce matricule existe déjà.");
        if (p.HeureDebut >= p.HeureFin)
            throw new ValidationException("L'heure de début de la plage de travail doit précéder l'heure de fin.");
        Validateur.StrictementPositif(p.DureeCreneauMinutes, "Durée du créneau");
        if (p.DureeCreneauMinutes > (p.HeureFin - p.HeureDebut).TotalMinutes)
            throw new ValidationException("La durée du créneau dépasse la plage de travail.");

        return new Medecin
        {
            UtilisateurId = utilisateurId, Specialite = specialite, Matricule = matricule,
            HeureDebut = p.HeureDebut, HeureFin = p.HeureFin, DureeCreneauMinutes = p.DureeCreneauMinutes
        };
    }

    public List<Utilisateur> ListerComptes()
    {
        Session.ExigerRole(Role.Administrateur);
        return Bd.Utilisateurs.Elements.OrderBy(u => u.NomUtilisateur).ToList();
    }

    public void ModifierCompte(Guid id, string nom, string prenom, string email, string telephone)
    {
        Session.ExigerRole(Role.Administrateur);
        Utilisateur u = Bd.Utilisateurs.Obtenir(id, "Compte");

        string nomValide = Validateur.Obligatoire(nom, "Nom");
        string prenomValide = Validateur.Obligatoire(prenom, "Prénom");
        string emailValide = Validateur.EmailValide(email);
        string telephoneValide = Validateur.TelephoneValide(telephone);
        if (Bd.Utilisateurs.Elements.Any(x => x.Id != id && string.Equals(x.Email, emailValide, StringComparison.OrdinalIgnoreCase)))
            throw new DoublonException("Cette adresse email est déjà utilisée.");

        Bd.Transaction(() =>
        {
            u.Nom = nomValide; u.Prenom = prenomValide; u.Email = emailValide; u.Telephone = telephoneValide;
            u.Toucher();
        }, Bd.Utilisateurs);
    }

    /// <summary>Désactive un compte (RG-AUT-10 et RG-AUT-11) : le compte n'est jamais supprimé.</summary>
    public void DesactiverCompte(Guid id)
    {
        Session.ExigerRole(Role.Administrateur);
        Utilisateur u = Bd.Utilisateurs.Obtenir(id, "Compte");

        if (!u.EstActif)
            throw new OperationInterditeException("Ce compte est déjà désactivé.");
        if (u.Id == Session.Utilisateur.Id)
            throw new OperationInterditeException("Vous ne pouvez pas désactiver votre propre compte.");
        if (u.Role == Role.Administrateur && NombreAdministrateursActifs() <= 1)
            throw new OperationInterditeException("Impossible de désactiver le dernier administrateur actif.");
        if (u.Role == Role.Medecin && AUnRendezVousPlanifie(u.Id))
            throw new OperationInterditeException("Ce médecin a des rendez-vous planifiés : désactivation impossible.");

        Bd.Transaction(() => { u.EstActif = false; u.Toucher(); }, Bd.Utilisateurs);
    }

    /// <summary>
    /// Change le rôle d'un utilisateur. Passer à Médecin exige un profil. Quitter le rôle Médecin est
    /// refusé si le médecin a des rendez-vous planifiés (RG-AUT-11), et aussi s'il a un historique de
    /// rendez-vous (intégrité : son profil ne peut pas disparaître tant qu'il est référencé).
    /// </summary>
    public void AttribuerRole(Guid id, Role nouveauRole, DonneesMedecin? profil = null)
    {
        Session.ExigerRole(Role.Administrateur);
        Utilisateur u = Bd.Utilisateurs.Obtenir(id, "Compte");
        if (u.Role == nouveauRole) return;

        if (u.Role == Role.Administrateur && u.EstActif && NombreAdministrateursActifs() <= 1)
            throw new OperationInterditeException("Impossible de retirer le rôle du dernier administrateur actif.");

        Medecin? ancienProfil = Bd.Medecins.Elements.FirstOrDefault(m => m.UtilisateurId == u.Id);
        if (u.Role == Role.Medecin && ancienProfil != null)
        {
            if (AUnRendezVousPlanifie(u.Id))
                throw new OperationInterditeException("Ce médecin a des rendez-vous planifiés : changement de rôle impossible.");
            if (Bd.RendezVous.Elements.Any(r => r.MedecinId == ancienProfil.Id))
                throw new OperationInterditeException("Ce médecin a un historique de rendez-vous : son rôle ne peut plus changer.");
        }

        Medecin? nouveauProfil = nouveauRole == Role.Medecin ? ConstruireProfilMedecin(u.Id, profil) : null;

        Bd.Transaction(() =>
        {
            if (ancienProfil != null && u.Role == Role.Medecin) Bd.Medecins.Supprimer(ancienProfil);
            if (nouveauProfil != null) Bd.Medecins.Ajouter(nouveauProfil);
            u.Role = nouveauRole;
            u.Toucher();
        }, Bd.Utilisateurs, Bd.Medecins);
    }

    /// <summary>Changement de mot de passe de l'utilisateur connecté (RG-AUT-12).</summary>
    public void ChangerMotDePasse(string ancien, string nouveau)
    {
        Utilisateur u = Session.Utilisateur;
        if (!u.VerifierMotDePasse(ancien))
            throw new IdentifiantsInvalidesException("Le mot de passe actuel est incorrect.");
        if (ancien == nouveau)
            throw new ValidationException("Le nouveau mot de passe doit être différent de l'ancien.");
        Validateur.MotDePasseRobuste(nouveau);

        Bd.Transaction(() => u.DefinirMotDePasse(nouveau), Bd.Utilisateurs);
    }

    private int NombreAdministrateursActifs() =>
        Bd.Utilisateurs.Elements.Count(u => u.Role == Role.Administrateur && u.EstActif);

    private bool AUnRendezVousPlanifie(Guid utilisateurId)
    {
        Medecin? profil = Bd.Medecins.Elements.FirstOrDefault(m => m.UtilisateurId == utilisateurId);
        return profil != null && Bd.RendezVous.Elements.Any(r => r.MedecinId == profil.Id && r.Statut == StatutRendezVous.Planifie);
    }

    // ==================================================================
    //  Parcours interactifs (appellent la vue)
    // ==================================================================

    /// <summary>
    /// Premier lancement : propose de créer l'administrateur initial. Retourne false si l'utilisateur renonce.
    /// </summary>
    public bool InitialiserSiNecessaire()
    {
        if (!AucunUtilisateur()) return true;

        while (true)
        {
            try
            {
                Utilisateur admin = CreerPremierAdministrateur(Vue.SaisirPremierAdministrateur());
                Vue.AfficherSucces($"Administrateur « {admin.NomUtilisateur} » créé.");
                return true;
            }
            catch (HopitalException ex)
            {
                Vue.AfficherErreur(ex.Message);
                if (!Vue.Confirmer("Réessayer ?")) return false;
            }
        }
    }

    /// <summary>
    /// Écran de connexion : boucle tant que l'utilisateur n'est pas connecté.
    /// Retourne false si l'utilisateur choisit de quitter l'application.
    /// </summary>
    public bool OuvrirSession()
    {
        Vue.AfficherBienvenue();
        while (true)
        {
            var identifiants = Vue.SaisirIdentifiants();
            if (identifiants == null) return false;

            try
            {
                Utilisateur u = SeConnecter(identifiants.Value.NomUtilisateur, identifiants.Value.MotDePasse);
                Vue.AfficherConnexionReussie(u);
                return true;
            }
            catch (HopitalException ex)
            {
                // Compte verrouillé ou désactivé, identifiants faux, champ vide : message puis nouvel essai.
                Vue.AfficherErreur(ex.Message);
            }
        }
    }

    public void Deconnecter()
    {
        SeDeconnecter();
        Vue.AfficherDeconnexion();
    }

    public void ChangerMotDePasseInteractif() => Executer(() =>
    {
        var (ancien, nouveau) = Vue.SaisirChangementMotDePasse();
        ChangerMotDePasse(ancien, nouveau);
        Vue.AfficherSucces("Mot de passe modifié.");
    });

    /// <summary>Menu de gestion des comptes (administrateur).</summary>
    public void MenuComptes()
    {
        Session.ExigerRole(Role.Administrateur);
        while (true)
        {
            int choix = Vue.ChoisirMenu("GESTION DES COMPTES", new[]
            {
                "Créer un compte", "Lister les comptes", "Modifier un compte", "Désactiver un compte", "Attribuer un rôle"
            });
            if (choix == 0) return;

            Executer(() =>
            {
                switch (choix)
                {
                    case 1:
                        CreerCompte(_compteVue.SaisirNouveauCompte());
                        _compteVue.AfficherSucces("Compte créé.");
                        break;
                    case 2:
                        _compteVue.AfficherComptes(ListerComptes());
                        break;
                    case 3:
                        Utilisateur? aModifier = _compteVue.ChoisirCompte(ListerComptes());
                        if (aModifier == null) return;
                        var m = _compteVue.SaisirModification(aModifier);
                        ModifierCompte(aModifier.Id, m.Nom, m.Prenom, m.Email, m.Telephone);
                        _compteVue.AfficherSucces("Compte modifié.");
                        break;
                    case 4:
                        Utilisateur? aDesactiver = _compteVue.ChoisirCompte(ListerComptes());
                        if (aDesactiver == null) return;
                        if (!_compteVue.Confirmer($"Désactiver le compte « {aDesactiver.NomUtilisateur} » ?")) return;
                        DesactiverCompte(aDesactiver.Id);
                        _compteVue.AfficherSucces("Compte désactivé.");
                        break;
                    case 5:
                        Utilisateur? cible = _compteVue.ChoisirCompte(ListerComptes());
                        if (cible == null) return;
                        Role? role = _compteVue.ChoisirRole();
                        if (role == null) return;
                        DonneesMedecin? profil = role == Role.Medecin ? _compteVue.SaisirProfilMedecin() : null;
                        AttribuerRole(cible.Id, role.Value, profil);
                        _compteVue.AfficherSucces("Rôle attribué.");
                        break;
                }
            });
        }
    }
}
