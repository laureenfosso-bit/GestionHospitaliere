using GestionHospitaliere.Data;
using GestionHospitaliere.Models;
using GestionHospitaliere.Views;

namespace GestionHospitaliere.Controllers;

/// <summary>
/// Chef d'orchestre de l'application console : assemble les vues et les contrôleurs, gère le premier
/// lancement, la connexion, puis affiche le menu correspondant au rôle de l'utilisateur connecté.
/// </summary>
public class ApplicationControleur
{
    private readonly Session _session;
    private readonly AuthControleur _auth;
    private readonly PatientControleur _patients;
    private readonly RendezVousControleur _rendezVous;
    private readonly ConsultationControleur _consultations;
    private readonly PharmacieControleur _pharmacie;
    private readonly MenuVue _menuVue = new();

    public ApplicationControleur(BaseDeDonnees bd)
    {
        _session = new Session(bd);
        _auth = new AuthControleur(bd, _session, new ConnexionVue(), new CompteVue());
        _patients = new PatientControleur(bd, _session, new PatientVue());
        _rendezVous = new RendezVousControleur(bd, _session, new RendezVousVue(), _patients);
        _consultations = new ConsultationControleur(bd, _session, new ConsultationVue(), _patients);
        _pharmacie = new PharmacieControleur(bd, _session, new PharmacieVue());
    }

    /// <summary>Boucle principale : connexion, menu du rôle, déconnexion, et ainsi de suite jusqu'à « quitter ».</summary>
    public void Demarrer()
    {
        // Premier lancement : aucun compte, il faut créer l'administrateur initial.
        if (!_auth.InitialiserSiNecessaire()) return;

        while (true)
        {
            if (!_auth.OuvrirSession()) return;      // l'utilisateur a choisi de quitter
            MenuSelonRole();
            _auth.Deconnecter();
        }
    }

    /// <summary>Menu principal adapté au rôle (RG-AUT-04). Le choix 0 déconnecte l'utilisateur.</summary>
    private void MenuSelonRole()
    {
        Utilisateur utilisateur = _session.Utilisateur;

        // Chaque rôle dispose d'une liste d'entrées de menu (libellé, action).
        List<(string Libelle, Action Action)> entrees = utilisateur.Role switch
        {
            Role.Administrateur => new()
            {
                ("Gérer les comptes utilisateurs", _auth.MenuComptes)
            },
            Role.Receptionniste => new()
            {
                ("Gestion des patients", _patients.Menu),
                ("Gestion des rendez-vous", _rendezVous.Menu)
            },
            Role.Medecin => new()
            {
                ("Consultations et ordonnances", _consultations.Menu),
                ("Mes rendez-vous", _rendezVous.AfficherMesRendezVous),
                ("Rechercher un patient", _patients.RechercherEtAfficher)
            },
            Role.Pharmacien => new()
            {
                ("Pharmacie", _pharmacie.Menu)
            },
            _ => new()
        };
        entrees.Add(("Changer mon mot de passe", _auth.ChangerMotDePasseInteractif));

        while (true)
        {
            int choix = _menuVue.ChoisirMenu($"MENU PRINCIPAL - {utilisateur.NomComplet()} ({utilisateur.Role})",
                                             entrees.Select(e => e.Libelle).ToList(), "Se déconnecter");
            if (choix == 0) return;
            entrees[choix - 1].Action();
        }
    }
}
