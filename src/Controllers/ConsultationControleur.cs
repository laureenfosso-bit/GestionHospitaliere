using GestionHospitaliere.Data;
using GestionHospitaliere.Exceptions;
using GestionHospitaliere.Models;
using GestionHospitaliere.Views;

namespace GestionHospitaliere.Controllers;

/// <summary>
/// Module 4 : consultations, ordonnances et dossier médical.
/// Règles appliquées : RG-CON-01 à RG-CON-11 (démarrage, saisie, fin de consultation, ordonnances, confidentialité).
/// </summary>
public class ConsultationControleur : ControleurBase<ConsultationVue>
{
    private readonly PatientControleur _patients;

    public ConsultationControleur(BaseDeDonnees bd, Session session, ConsultationVue vue, PatientControleur patients)
        : base(bd, session, vue) => _patients = patients;

    // ==================================================================
    //  Outils internes
    // ==================================================================

    /// <summary>Profil médecin de l'utilisateur connecté (rôle Médecin exigé, RG-AUT-05).</summary>
    private Medecin ProfilCourant()
    {
        Session.ExigerRole(Role.Medecin);
        return Bd.Medecins.Elements.FirstOrDefault(m => m.UtilisateurId == Session.Utilisateur.Id)
               ?? throw new ElementIntrouvableException("Aucun profil médecin n'est associé à votre compte.");
    }

    /// <summary>Retourne la consultation et son rendez-vous, après avoir vérifié qu'elle appartient au médecin connecté.</summary>
    private (Consultation Consultation, RendezVous Rdv) ObtenirConsultationDuMedecin(Guid consultationId)
    {
        Medecin medecin = ProfilCourant();
        Consultation consultation = Bd.Consultations.Obtenir(consultationId, "Consultation");
        RendezVous rdv = Bd.RendezVous.Obtenir(consultation.RendezVousId, "Rendez-vous");
        if (rdv.MedecinId != medecin.Id)
            throw new AccesRefuseException("Cette consultation n'est pas la vôtre.");
        return (consultation, rdv);
    }

    // ==================================================================
    //  Logique métier
    // ==================================================================

    /// <summary>Rendez-vous planifiés du jour pour le médecin connecté.</summary>
    public List<RendezVousAffichage> RendezVousDuJour()
    {
        Medecin medecin = ProfilCourant();
        DateTime aujourdhui = DateTime.Now.Date;
        return Bd.RendezVous.Elements
            .Where(r => r.MedecinId == medecin.Id && r.Statut == StatutRendezVous.Planifie
                        && r.DateHeureDebut.ToLocalTime().Date == aujourdhui)
            .OrderBy(r => r.DateHeureDebut)
            .Select(r => Presentateur.Rendez(Bd, r)).ToList();
    }

    /// <summary>Démarre une consultation à partir d'un rendez-vous (diagramme « Démarrer une consultation »).</summary>
    public Consultation Demarrer(Guid rendezVousId)
    {
        Medecin medecin = ProfilCourant();
        RendezVous rdv = Bd.RendezVous.Obtenir(rendezVousId, "Rendez-vous");

        if (rdv.MedecinId != medecin.Id)                                              // RG-CON-01
            throw new AccesRefuseException("Ce rendez-vous n'est pas le vôtre.");
        if (rdv.Statut != StatutRendezVous.Planifie                                   // RG-CON-02
            || rdv.DateHeureDebut.ToLocalTime().Date != DateTime.Now.Date)
            throw new OperationInterditeException("Le rendez-vous doit être planifié et prévu aujourd'hui.");
        if (Bd.Consultations.Elements.Any(c => c.RendezVousId == rendezVousId))       // RG-CON-03
            throw new DoublonException("Une consultation existe déjà pour ce rendez-vous.");

        var consultation = new Consultation
        {
            RendezVousId = rendezVousId, DateHeure = DateTime.UtcNow, Statut = StatutConsultation.EnCours   // RG-CON-04
        };
        Bd.Transaction(() => Bd.Consultations.Ajouter(consultation), Bd.Consultations);
        return consultation;
    }

    /// <summary>Enregistre la saisie médicale (impossible une fois la consultation terminée, RG-CON-06).</summary>
    public void Saisir(Guid consultationId, DonneesConsultation d)
    {
        var (consultation, _) = ObtenirConsultationDuMedecin(consultationId);
        if (d.Poids is <= 0) throw new ValidationException("Le poids doit être strictement positif.");
        if (d.Temperature is <= 0) throw new ValidationException("La température doit être strictement positive.");

        Bd.Transaction(() => consultation.ModifierSaisie(
            Validateur.Facultatif(d.Symptomes), Validateur.Facultatif(d.Diagnostic), Validateur.Facultatif(d.Notes),
            d.Poids, d.Temperature, Validateur.Facultatif(d.Tension)), Bd.Consultations);
    }

    /// <summary>Médicaments actifs que le médecin peut prescrire (RG-CON-08, RG-CON-10 : le stock n'est pas contrôlé).</summary>
    public List<Medicament> MedicamentsPrescriptibles()
    {
        ProfilCourant();
        return Bd.Medicaments.Elements.Where(m => m.EstActif).OrderBy(m => m.Nom).ToList();
    }

    /// <summary>
    /// Valide une ligne d'ordonnance avant de l'ajouter à la liste temporaire (diagramme « Rédiger une ordonnance ») :
    /// médicament actif, absent de la liste, quantité positive, posologie renseignée (RG-CON-08, RG-CON-09).
    /// </summary>
    public LigneOrdonnance ValiderLigne(Guid medicamentId, int quantite, string? posologie, int? dureeJours,
                                        IReadOnlyCollection<LigneOrdonnance> lignesExistantes)
    {
        ProfilCourant();
        Medicament? medicament = Bd.Medicaments.Trouver(medicamentId);
        if (medicament == null || !medicament.EstActif)
            throw new ElementIntrouvableException("Médicament introuvable ou inactif.");
        if (lignesExistantes.Any(l => l.MedicamentId == medicamentId))
            throw new ValidationException("Ce médicament figure déjà dans l'ordonnance.");
        Validateur.StrictementPositif(quantite, "Quantité");
        if (dureeJours is <= 0) throw new ValidationException("La durée doit être strictement positive.");

        return new LigneOrdonnance
        {
            MedicamentId = medicamentId, Quantite = quantite,
            Posologie = Validateur.Obligatoire(posologie, "Posologie"), DureeJours = dureeJours
        };
    }

    /// <summary>
    /// Émet une ordonnance rattachée à une consultation. Possible pendant la consultation ou après sa fin,
    /// par le même médecin (ordonnance supplémentaire, RG-CON-08) : la consultation n'est pas modifiée.
    /// </summary>
    public Ordonnance EmettreOrdonnance(Guid consultationId, IReadOnlyList<LigneOrdonnance> lignes)
    {
        var (consultation, _) = ObtenirConsultationDuMedecin(consultationId);
        if (lignes.Count == 0)
            throw new ValidationException("Ajoutez au moins un médicament à l'ordonnance.");

        var ordonnance = new Ordonnance { ConsultationId = consultation.Id, Lignes = lignes.ToList() };
        Bd.Transaction(() => Bd.Ordonnances.Ajouter(ordonnance), Bd.Ordonnances);
        return ordonnance;
    }

    /// <summary>
    /// Termine la consultation : diagnostic obligatoire (RG-CON-04), le rendez-vous passe à Honoré (RG-CON-05).
    /// Deux fichiers sont modifiés ensemble (consultations et rendez-vous), en tout ou rien (RG-TRA-08).
    /// </summary>
    public void Terminer(Guid consultationId)
    {
        var (consultation, rdv) = ObtenirConsultationDuMedecin(consultationId);
        Bd.Transaction(() =>
        {
            consultation.Terminer();
            rdv.Statut = StatutRendezVous.Honore;
            rdv.Toucher();
        }, Bd.Consultations, Bd.RendezVous);
    }

    /// <summary>Annule une ordonnance émise, par son médecin, tant qu'elle n'est pas délivrée (RG-CON-11).</summary>
    public void AnnulerOrdonnance(Guid ordonnanceId)
    {
        Ordonnance ordonnance = Bd.Ordonnances.Obtenir(ordonnanceId, "Ordonnance");
        ObtenirConsultationDuMedecin(ordonnance.ConsultationId);        // vérifie que l'ordonnance est la sienne
        Bd.Transaction(ordonnance.Annuler, Bd.Ordonnances);
    }

    /// <summary>
    /// Dossier médical d'un patient : toutes ses consultations avec leurs ordonnances (RG-CON-07 : médecin uniquement,
    /// le réceptionniste n'a pas accès aux diagnostics).
    /// </summary>
    public List<EntreeDossier> DossierMedical(Guid patientId)
    {
        ProfilCourant();
        Bd.Patients.Obtenir(patientId, "Patient");

        return Bd.RendezVous.Elements
            .Where(r => r.PatientId == patientId)
            .Select(r => (Rdv: r, Consultation: Bd.Consultations.Elements.FirstOrDefault(c => c.RendezVousId == r.Id)))
            .Where(x => x.Consultation != null)
            .OrderByDescending(x => x.Consultation!.DateHeure)
            .Select(x => new EntreeDossier(
                x.Consultation!, x.Rdv, Presentateur.NomMedecin(Bd, x.Rdv.MedecinId),
                Bd.Ordonnances.Elements.Where(o => o.ConsultationId == x.Consultation!.Id)
                    .OrderBy(o => o.DateEmission).Select(o => Presentateur.Ordonnance(Bd, o)).ToList()))
            .ToList();
    }

    /// <summary>Consultations du médecin connecté, éventuellement seulement celles en cours.</summary>
    public List<ConsultationAffichage> MesConsultations(bool seulementEnCours)
    {
        Medecin medecin = ProfilCourant();
        return Bd.Consultations.Elements
            .Select(c => (Consultation: c, Rdv: Bd.RendezVous.Trouver(c.RendezVousId)))
            .Where(x => x.Rdv != null && x.Rdv.MedecinId == medecin.Id
                        && (!seulementEnCours || x.Consultation.Statut == StatutConsultation.EnCours))
            .OrderByDescending(x => x.Consultation.DateHeure)
            .Select(x => new ConsultationAffichage(x.Consultation, x.Rdv!, Presentateur.NomPatient(Bd, x.Rdv!.PatientId)))
            .ToList();
    }

    /// <summary>Ordonnances émises (non délivrées) rédigées par le médecin connecté.</summary>
    public List<OrdonnanceAffichage> MesOrdonnancesEmises()
    {
        Medecin medecin = ProfilCourant();
        return Bd.Ordonnances.Elements
            .Where(o => o.Statut == StatutOrdonnance.Emise
                        && Bd.Consultations.Trouver(o.ConsultationId) is { } c
                        && Bd.RendezVous.Trouver(c.RendezVousId)?.MedecinId == medecin.Id)
            .OrderByDescending(o => o.DateEmission)
            .Select(o => Presentateur.Ordonnance(Bd, o)).ToList();
    }

    // ==================================================================
    //  Parcours interactifs
    // ==================================================================

    public void Menu()
    {
        while (true)
        {
            int choix = Vue.ChoisirMenu("CONSULTATIONS", new[]
            {
                "Voir mes rendez-vous du jour", "Démarrer une consultation", "Saisir le diagnostic et les notes",
                "Rédiger une ordonnance", "Terminer une consultation", "Annuler une ordonnance",
                "Consulter le dossier médical d'un patient"
            });
            if (choix == 0) return;

            Executer(() =>
            {
                switch (choix)
                {
                    case 1: Vue.AfficherRendezVousDuJour(RendezVousDuJour()); break;
                    case 2: DemarrerInteractif(); break;
                    case 3:
                        ConsultationAffichage? aSaisir = Vue.ChoisirConsultation(MesConsultations(seulementEnCours: true));
                        if (aSaisir == null) return;
                        Saisir(aSaisir.Consultation.Id, Vue.SaisirConsultation(aSaisir.Consultation));
                        Vue.AfficherSucces("Saisie enregistrée.");
                        break;
                    case 4:
                        ConsultationAffichage? pourOrdonnance = Vue.ChoisirConsultation(MesConsultations(seulementEnCours: false));
                        if (pourOrdonnance != null) RedigerOrdonnanceInteractif(pourOrdonnance.Consultation.Id);
                        break;
                    case 5:
                        ConsultationAffichage? aTerminer = Vue.ChoisirConsultation(MesConsultations(seulementEnCours: true));
                        if (aTerminer == null || !Vue.Confirmer("Terminer cette consultation ?")) return;
                        Terminer(aTerminer.Consultation.Id);
                        Vue.AfficherSucces("Consultation terminée : le rendez-vous est marqué comme honoré.");
                        break;
                    case 6:
                        OrdonnanceAffichage? aAnnuler = Vue.ChoisirOrdonnance(MesOrdonnancesEmises());
                        if (aAnnuler == null || !Vue.Confirmer("Annuler cette ordonnance ?")) return;
                        AnnulerOrdonnance(aAnnuler.Ordonnance.Id);
                        Vue.AfficherSucces("Ordonnance annulée.");
                        break;
                    case 7: ConsulterDossierInteractif(); break;
                }
            });
        }
    }

    /// <summary>Démarre une consultation puis affiche le dossier médical du patient pour éclairer le médecin.</summary>
    private void DemarrerInteractif()
    {
        RendezVousAffichage? choisi = Vue.ChoisirRendezVous(RendezVousDuJour());
        if (choisi == null) return;

        Demarrer(choisi.Rdv.Id);
        Vue.AfficherConsultationDemarree(choisi);
        Patient patient = Bd.Patients.Obtenir(choisi.Rdv.PatientId, "Patient");
        Vue.AfficherDossier(patient, DossierMedical(patient.Id));
    }

    /// <summary>
    /// Rédaction d'ordonnance : boucle d'ajout de lignes (une erreur sur une ligne n'abandonne pas l'ordonnance),
    /// puis émission. Les lignes sont conservées dans une liste temporaire jusqu'à la validation.
    /// </summary>
    private void RedigerOrdonnanceInteractif(Guid consultationId)
    {
        ObtenirConsultationDuMedecin(consultationId);                   // contrôle d'accès avant toute saisie
        var lignes = new List<LigneOrdonnance>();

        do
        {
            try
            {
                Medicament? medicament = Vue.ChoisirMedicament(MedicamentsPrescriptibles());
                if (medicament == null) break;
                var saisie = Vue.SaisirLigne();
                lignes.Add(ValiderLigne(medicament.Id, saisie.Quantite, saisie.Posologie, saisie.DureeJours, lignes));
                Vue.AfficherSucces("Ligne ajoutée.");
            }
            catch (HopitalException ex)
            {
                Vue.AfficherErreur(ex.Message);
            }
        } while (Vue.Confirmer("Ajouter un autre médicament ?"));

        if (lignes.Count == 0) { Vue.AfficherInfo("Aucun médicament ajouté : ordonnance non créée."); return; }

        Ordonnance emise = EmettreOrdonnance(consultationId, lignes);
        Vue.AfficherSucces("Ordonnance émise.");
        Vue.AfficherOrdonnance(Presentateur.Ordonnance(Bd, emise));
    }

    private void ConsulterDossierInteractif()
    {
        Patient? patient = _patients.RechercherEtChoisir();
        if (patient != null) Vue.AfficherDossier(patient, DossierMedical(patient.Id));
    }
}
