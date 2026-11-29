using GestionHospitaliere.Data;
using GestionHospitaliere.Exceptions;
using GestionHospitaliere.Models;
using GestionHospitaliere.Views;

namespace GestionHospitaliere.Controllers;

/// <summary>
/// Module 3 : gestion des rendez-vous.
/// Règles appliquées : RG-RDV-01 à RG-RDV-11 (disponibilité, chevauchements, statuts, report, annulation).
/// </summary>
public class RendezVousControleur : ControleurBase<RendezVousVue>
{
    private readonly PatientControleur _patients;

    public RendezVousControleur(BaseDeDonnees bd, Session session, RendezVousVue vue, PatientControleur patients)
        : base(bd, session, vue) => _patients = patients;

    // ==================================================================
    //  Logique métier
    // ==================================================================

    /// <summary>Médecins dont le compte est actif, avec leur nom et leur spécialité.</summary>
    public List<MedecinAffichage> ListerMedecinsActifs()
    {
        Session.ExigerRole(Role.Receptionniste);
        return Bd.Medecins.Elements
            .Select(m => (Medecin: m, Utilisateur: Bd.Utilisateurs.Trouver(m.UtilisateurId)))
            .Where(x => x.Utilisateur is { EstActif: true })
            .Select(x => new MedecinAffichage(x.Medecin, $"Dr {x.Utilisateur!.NomComplet()}", x.Medecin.Specialite))
            .OrderBy(x => x.Nom)
            .ToList();
    }

    /// <summary>
    /// Diagramme « Vérifier la disponibilité d'un créneau » : enchaîne les contrôles RG-RDV-02 à RG-RDV-06
    /// et lève l'exception correspondant à la première règle violée.
    /// </summary>
    /// <param name="rdvIgnoreId">Rendez-vous à exclure du contrôle de chevauchement (cas du report, RG-RDV-08).</param>
    public void VerifierDisponibilite(Guid medecinId, Guid patientId, DateTime debutUtc, int dureeMinutes, Guid? rdvIgnoreId)
    {
        // RG-RDV-02 : médecin existant et actif
        Medecin? medecin = Bd.Medecins.Trouver(medecinId);
        Utilisateur? compte = medecin == null ? null : Bd.Utilisateurs.Trouver(medecin.UtilisateurId);
        if (medecin == null || compte is not { EstActif: true })
            throw new ElementIntrouvableException("Médecin introuvable ou inactif.");

        // RG-RDV-03 : date et heure dans le futur
        if (debutUtc <= DateTime.UtcNow)
            throw new ValidationException("La date et l'heure du rendez-vous doivent être dans le futur.");

        // RG-RDV-04 : dans la plage de travail du médecin
        if (!medecin.EstDansPlage(debutUtc, dureeMinutes))
            throw new CreneauIndisponibleException(
                $"Le médecin travaille de {medecin.HeureDebut:hh\\:mm} à {medecin.HeureFin:hh\\:mm} : le rendez-vous doit tenir dans cette plage, le même jour.");

        var candidat = new RendezVous { DateHeureDebut = debutUtc, DureeMinutes = dureeMinutes };
        var planifies = Bd.RendezVous.Elements
            .Where(r => r.Statut == StatutRendezVous.Planifie && r.Id != rdvIgnoreId).ToList();

        // RG-RDV-05 : pas de chevauchement pour le médecin
        if (planifies.Any(r => r.MedecinId == medecinId && r.SeChevaucheAvec(candidat)))
            throw new CreneauIndisponibleException("Ce créneau est déjà pris par un autre rendez-vous du médecin.");

        // RG-RDV-06 : pas de chevauchement pour le patient, même avec un autre médecin
        if (planifies.Any(r => r.PatientId == patientId && r.SeChevaucheAvec(candidat)))
            throw new CreneauIndisponibleException("Ce patient a déjà un rendez-vous qui chevauche ce créneau.");
    }

    /// <summary>Prend un rendez-vous (diagramme « Prendre un rendez-vous »). L'heure saisie est une heure locale.</summary>
    public RendezVous Prendre(Guid patientId, Guid medecinId, DateTime debutLocal, string? motif)
    {
        Session.ExigerRole(Role.Receptionniste);                         // RG-RDV-01

        // RG-RDV-02 : patient existant et non archivé
        Patient? patient = Bd.Patients.Trouver(patientId);
        if (patient == null || patient.EstArchive)
            throw new ElementIntrouvableException("Patient introuvable ou archivé.");

        Medecin medecin = Bd.Medecins.Trouver(medecinId)
                          ?? throw new ElementIntrouvableException("Médecin introuvable ou inactif.");
        string motifValide = Validateur.Obligatoire(motif, "Motif");
        DateTime debutUtc = debutLocal.ToUniversalTime();
        int duree = medecin.DureeCreneauMinutes;                         // durée standard du médecin

        VerifierDisponibilite(medecinId, patientId, debutUtc, duree, null);

        var rendezVous = new RendezVous
        {
            PatientId = patientId, MedecinId = medecinId, DateHeureDebut = debutUtc, DureeMinutes = duree,
            Motif = motifValide, Statut = StatutRendezVous.Planifie, CreeParId = Session.Utilisateur.Id
        };
        Bd.Transaction(() => Bd.RendezVous.Ajouter(rendezVous), Bd.RendezVous);
        return rendezVous;
    }

    /// <summary>
    /// Reporte un rendez-vous planifié (RG-RDV-08) : le même rendez-vous est déplacé, aucun nouveau n'est créé,
    /// et les règles RG-RDV-03 à RG-RDV-06 s'appliquent en excluant le rendez-vous lui-même.
    /// </summary>
    public void Reporter(Guid rendezVousId, DateTime nouveauDebutLocal)
    {
        Session.ExigerRole(Role.Receptionniste);
        RendezVous rdv = Bd.RendezVous.Obtenir(rendezVousId, "Rendez-vous");
        ExigerPlanifie(rdv, "reporté");

        DateTime debutUtc = nouveauDebutLocal.ToUniversalTime();
        VerifierDisponibilite(rdv.MedecinId, rdv.PatientId, debutUtc, rdv.DureeMinutes, rdv.Id);

        Bd.Transaction(() => { rdv.DateHeureDebut = debutUtc; rdv.Toucher(); }, Bd.RendezVous);
    }

    /// <summary>Annule un rendez-vous planifié ; le motif est obligatoire (RG-RDV-09).</summary>
    public void Annuler(Guid rendezVousId, string? motif)
    {
        Session.ExigerRole(Role.Receptionniste);
        RendezVous rdv = Bd.RendezVous.Obtenir(rendezVousId, "Rendez-vous");
        ExigerPlanifie(rdv, "annulé");
        string motifValide = Validateur.Obligatoire(motif, "Motif de l'annulation");

        Bd.Transaction(() =>
        {
            rdv.Statut = StatutRendezVous.Annule;
            rdv.MotifAnnulation = motifValide;
            rdv.Toucher();
        }, Bd.RendezVous);
    }

    /// <summary>Marque un rendez-vous comme honoré, à partir du jour du rendez-vous (RG-RDV-10).</summary>
    public void MarquerHonore(Guid rendezVousId)
    {
        Session.ExigerRole(Role.Receptionniste);
        RendezVous rdv = Bd.RendezVous.Obtenir(rendezVousId, "Rendez-vous");
        ExigerPlanifie(rdv, "marqué comme honoré");

        if (rdv.DateHeureDebut.ToLocalTime().Date > DateTime.Now.Date)
            throw new OperationInterditeException("Ce rendez-vous n'a pas encore eu lieu : il ne peut pas être marqué comme honoré.");

        Bd.Transaction(() => { rdv.Statut = StatutRendezVous.Honore; rdv.Toucher(); }, Bd.RendezVous);
    }

    /// <summary>Planning d'un médecin, vu par le réceptionniste (RG-RDV-11).</summary>
    public List<RendezVousAffichage> PlanningMedecin(Guid medecinId)
    {
        Session.ExigerRole(Role.Receptionniste);
        return Bd.RendezVous.Elements
            .Where(r => r.MedecinId == medecinId)
            .OrderBy(r => r.DateHeureDebut)
            .Select(r => Presentateur.Rendez(Bd, r)).ToList();
    }

    /// <summary>Rendez-vous du médecin connecté, uniquement les siens (RG-RDV-11).</summary>
    public List<RendezVousAffichage> MesRendezVous()
    {
        Session.ExigerRole(Role.Medecin);
        Medecin profil = Bd.Medecins.Elements.FirstOrDefault(m => m.UtilisateurId == Session.Utilisateur.Id)
                         ?? throw new ElementIntrouvableException("Aucun profil médecin n'est associé à votre compte.");
        return Bd.RendezVous.Elements
            .Where(r => r.MedecinId == profil.Id)
            .OrderBy(r => r.DateHeureDebut)
            .Select(r => Presentateur.Rendez(Bd, r)).ToList();
    }

    /// <summary>RG-RDV-07 : seul un rendez-vous planifié peut changer d'état ou être déplacé.</summary>
    private static void ExigerPlanifie(RendezVous rdv, string action)
    {
        if (rdv.Statut != StatutRendezVous.Planifie)
            throw new TransitionStatutInvalideException(
                $"Ce rendez-vous est {Libelles.Statut(rdv.Statut).ToLowerInvariant()} (état définitif) : il ne peut pas être {action}.");
    }

    // ==================================================================
    //  Parcours interactifs
    // ==================================================================

    /// <summary>Choisit un médecin puis l'un de ses rendez-vous planifiés (pour reporter, annuler, honorer).</summary>
    private RendezVousAffichage? ChoisirRendezVousPlanifie()
    {
        MedecinAffichage? medecin = Vue.ChoisirMedecin(ListerMedecinsActifs());
        if (medecin == null) return null;
        var planifies = PlanningMedecin(medecin.Medecin.Id).Where(r => r.Rdv.Statut == StatutRendezVous.Planifie).ToList();
        if (planifies.Count == 0) { Vue.AfficherInfo("Ce médecin n'a aucun rendez-vous planifié."); return null; }
        return Vue.ChoisirRendezVous(planifies);
    }

    /// <summary>Menu du réceptionniste pour les rendez-vous.</summary>
    public void Menu()
    {
        while (true)
        {
            int choix = Vue.ChoisirMenu("GESTION DES RENDEZ-VOUS", new[]
            {
                "Prendre un rendez-vous", "Consulter le planning d'un médecin", "Reporter un rendez-vous",
                "Annuler un rendez-vous", "Marquer un rendez-vous comme honoré"
            });
            if (choix == 0) return;

            Executer(() =>
            {
                switch (choix)
                {
                    case 1: PrendreInteractif(); break;
                    case 2:
                        MedecinAffichage? m = Vue.ChoisirMedecin(ListerMedecinsActifs());
                        if (m != null) Vue.AfficherRendezVous($"PLANNING - {m.Nom}", PlanningMedecin(m.Medecin.Id));
                        break;
                    case 3:
                        RendezVousAffichage? aReporter = ChoisirRendezVousPlanifie();
                        if (aReporter == null) return;
                        Reporter(aReporter.Rdv.Id, Vue.SaisirDateHeure("Nouvelle date et heure"));
                        Vue.AfficherSucces("Rendez-vous reporté.");
                        break;
                    case 4:
                        RendezVousAffichage? aAnnuler = ChoisirRendezVousPlanifie();
                        if (aAnnuler == null) return;
                        Annuler(aAnnuler.Rdv.Id, Vue.SaisirMotifAnnulation());
                        Vue.AfficherSucces("Rendez-vous annulé.");
                        break;
                    case 5:
                        RendezVousAffichage? aHonorer = ChoisirRendezVousPlanifie();
                        if (aHonorer == null || !Vue.Confirmer("Confirmer que le patient s'est présenté ?")) return;
                        MarquerHonore(aHonorer.Rdv.Id);
                        Vue.AfficherSucces("Rendez-vous marqué comme honoré.");
                        break;
                }
            });
        }
    }

    /// <summary>
    /// Prise de rendez-vous : recherche du patient, choix du médecin, saisie du créneau. Si le créneau est
    /// indisponible, on propose d'en choisir un autre (boucle du diagramme de séquence).
    /// </summary>
    private void PrendreInteractif()
    {
        Patient? patient = _patients.RechercherEtChoisir();
        if (patient == null) return;

        MedecinAffichage? medecin = Vue.ChoisirMedecin(ListerMedecinsActifs());
        if (medecin == null) return;

        DateTime debut = Vue.SaisirDateHeure("Date et heure du rendez-vous");
        string motif = Vue.SaisirMotif();

        while (true)
        {
            try
            {
                RendezVous cree = Prendre(patient.Id, medecin.Medecin.Id, debut, motif);
                Vue.AfficherConfirmation(Presentateur.Rendez(Bd, cree));
                return;
            }
            catch (CreneauIndisponibleException ex)
            {
                Vue.AfficherErreur(ex.Message);
                if (!Vue.Confirmer("Choisir un autre créneau ?")) return;
                debut = Vue.SaisirDateHeure("Nouvelle date et heure");
            }
        }
    }

    /// <summary>Affichage des rendez-vous du médecin connecté.</summary>
    public void AfficherMesRendezVous() => Executer(() =>
        Vue.AfficherRendezVous("MES RENDEZ-VOUS", MesRendezVous()));
}
