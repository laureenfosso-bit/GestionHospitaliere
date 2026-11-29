using GestionHospitaliere.Data;
using GestionHospitaliere.Exceptions;
using GestionHospitaliere.Models;
using GestionHospitaliere.Views;

namespace GestionHospitaliere.Controllers;

/// <summary>
/// Module 2 : gestion des patients.
/// Règles appliquées : RG-PAT-01 à RG-PAT-08 (saisie valide, doublons, numéro de dossier, archivage).
/// </summary>
public class PatientControleur : ControleurBase<PatientVue>
{
    public PatientControleur(BaseDeDonnees bd, Session session, PatientVue vue) : base(bd, session, vue) { }

    // ==================================================================
    //  Logique métier
    // ==================================================================

    /// <summary>Enregistre un nouveau patient (RG-PAT-01 à RG-PAT-05).</summary>
    public Patient Enregistrer(DonneesPatient donnees)
    {
        Session.ExigerRole(Role.Receptionniste);                       // RG-PAT-01
        Patient patient = new();
        Appliquer(patient, donnees);

        Bd.Transaction(() =>
        {
            patient.NumeroDossier = GenererNumeroDossier();            // RG-PAT-05
            VerifierDoublon(patient);                                  // RG-PAT-04
            Bd.Patients.Ajouter(patient);
        }, Bd.Patients);

        return patient;
    }

    /// <summary>Modifie un patient. L'identifiant et le numéro de dossier ne changent jamais.</summary>
    public void Modifier(Guid id, DonneesPatient donnees)
    {
        Session.ExigerRole(Role.Receptionniste);
        Patient patient = Bd.Patients.Obtenir(id, "Patient");

        // On travaille sur une copie pour valider avant de modifier le patient réel.
        Patient brouillon = new()
        {
            Id = patient.Id, NumeroDossier = patient.NumeroDossier, EstArchive = patient.EstArchive
        };
        Appliquer(brouillon, donnees);
        VerifierDoublon(brouillon);

        Bd.Transaction(() =>
        {
            Appliquer(patient, donnees);
            patient.Toucher();
        }, Bd.Patients);
    }

    /// <summary>Recherche par nom, prénom, numéro de dossier ou téléphone (RG-PAT-06).</summary>
    public List<Patient> Rechercher(string? critere)
    {
        Session.ExigerRole(Role.Receptionniste, Role.Medecin);
        if (string.IsNullOrWhiteSpace(critere))
            throw new ValidationException("Saisissez un critère de recherche.");        // RG-PAT-06

        string recherche = critere.Trim();
        return Bd.Patients.Elements
            .Where(p => Contient(p.Nom, recherche) || Contient(p.Prenom, recherche) || Contient(p.NomComplet(), recherche)
                     || Contient(p.NumeroDossier, recherche) || Contient(p.Telephone, recherche))
            .OrderBy(p => p.Nom).ThenBy(p => p.Prenom)
            .ToList();                                                  // une liste vide n'est pas une erreur
    }

    public Patient ObtenirFiche(Guid id)
    {
        Session.ExigerRole(Role.Receptionniste, Role.Medecin);
        return Bd.Patients.Obtenir(id, "Patient");
    }

    /// <summary>Archive un patient. Impossible s'il a un rendez-vous planifié (RG-PAT-07).</summary>
    public void Archiver(Guid id)
    {
        Session.ExigerRole(Role.Receptionniste);
        Patient patient = Bd.Patients.Obtenir(id, "Patient");

        if (patient.EstArchive)
            throw new OperationInterditeException("Ce patient est déjà archivé.");
        if (Bd.RendezVous.Elements.Any(r => r.PatientId == id && r.Statut == StatutRendezVous.Planifie))
            throw new OperationInterditeException("Ce patient a un rendez-vous planifié : archivage impossible.");

        Bd.Transaction(() => { patient.EstArchive = true; patient.Toucher(); }, Bd.Patients);
    }

    /// <summary>Supprime définitivement un patient, seulement s'il n'a aucun historique (RG-PAT-08).</summary>
    public void Supprimer(Guid id)
    {
        Session.ExigerRole(Role.Receptionniste);
        Patient patient = Bd.Patients.Obtenir(id, "Patient");

        if (Bd.RendezVous.Elements.Any(r => r.PatientId == id))
            throw new OperationInterditeException("Ce patient a un historique de rendez-vous : archivez-le plutôt que de le supprimer.");

        Bd.Transaction(() => Bd.Patients.Supprimer(patient), Bd.Patients);
    }

    // ------------------------------------------------------------------
    //  Outils internes
    // ------------------------------------------------------------------

    /// <summary>Valide la saisie (RG-PAT-02, RG-PAT-03) et la recopie dans le patient.</summary>
    private static void Appliquer(Patient p, DonneesPatient d)
    {
        string nom = Validateur.Obligatoire(d.Nom, "Nom");
        string prenom = Validateur.Obligatoire(d.Prenom, "Prénom");
        string telephone = Validateur.TelephoneValide(d.Telephone);
        if (d.DateNaissance.Date > DateTime.Now.Date)
            throw new ValidationException("La date de naissance ne peut pas être dans le futur.");
        if (d.DateNaissance.Year < 1900)
            throw new ValidationException("La date de naissance n'est pas plausible.");

        string? contactTel = Validateur.Facultatif(d.PersonneAPrevenirTelephone);
        if (contactTel != null) contactTel = Validateur.TelephoneValide(contactTel, "Téléphone de la personne à prévenir");

        p.Nom = nom;
        p.Prenom = prenom;
        p.DateNaissance = DateTime.SpecifyKind(d.DateNaissance.Date, DateTimeKind.Utc);
        p.Sexe = d.Sexe;
        p.Telephone = telephone;
        p.Adresse = Validateur.Facultatif(d.Adresse);
        p.GroupeSanguin = d.GroupeSanguin;
        p.Allergies = (d.Allergies ?? new List<string>()).Select(a => a.Trim()).Where(a => a.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        p.PersonneAPrevenirNom = Validateur.Facultatif(d.PersonneAPrevenirNom);
        p.PersonneAPrevenirTelephone = contactTel;
    }

    /// <summary>RG-PAT-04 : mêmes nom, prénom, date de naissance et téléphone qu'un autre patient.</summary>
    private void VerifierDoublon(Patient p)
    {
        bool doublon = Bd.Patients.Elements.Any(autre =>
            autre.Id != p.Id
            && string.Equals(autre.Nom, p.Nom, StringComparison.OrdinalIgnoreCase)
            && string.Equals(autre.Prenom, p.Prenom, StringComparison.OrdinalIgnoreCase)
            && autre.DateNaissance.Date == p.DateNaissance.Date
            && autre.Telephone == p.Telephone);
        if (doublon)
            throw new DoublonException("Un patient avec les mêmes nom, prénom, date de naissance et téléphone existe déjà.");
    }

    /// <summary>Numéro lisible de la forme PAT-AAAA-NNNN : le plus grand numéro de l'année plus un (RG-PAT-05).</summary>
    private string GenererNumeroDossier()
    {
        int annee = DateTime.UtcNow.Year;
        string prefixe = $"PAT-{annee}-";
        int max = Bd.Patients.Elements
            .Where(p => p.NumeroDossier.StartsWith(prefixe, StringComparison.Ordinal))
            .Select(p => int.TryParse(p.NumeroDossier[prefixe.Length..], out int n) ? n : 0)
            .DefaultIfEmpty(0).Max();
        return $"{prefixe}{max + 1:0000}";
    }

    private static bool Contient(string texte, string recherche) =>
        texte.Contains(recherche, StringComparison.OrdinalIgnoreCase);

    // ==================================================================
    //  Parcours interactifs
    // ==================================================================

    /// <summary>
    /// Diagramme « Rechercher un patient » : demande un critère, affiche les résultats et laisse choisir.
    /// Réutilisé par la prise de rendez-vous et la consultation du dossier médical.
    /// Retourne null si aucun patient n'est trouvé ou si l'utilisateur annule.
    /// </summary>
    public Patient? RechercherEtChoisir()
    {
        Patient? choisi = null;
        Executer(() =>
        {
            List<Patient> resultats = Rechercher(Vue.SaisirCritere());
            if (resultats.Count == 0) { Vue.AfficherInfo("Aucun patient trouvé."); return; }
            choisi = Vue.ChoisirPatient(resultats);
        });
        return choisi;
    }

    /// <summary>Recherche simple suivie de l'affichage de la liste (entrée du menu du médecin).</summary>
    public void RechercherEtAfficher() => Executer(() => Vue.AfficherListe(Rechercher(Vue.SaisirCritere())));

    public void Menu()
    {
        while (true)
        {
            int choix = Vue.ChoisirMenu("GESTION DES PATIENTS", new[]
            {
                "Enregistrer un patient", "Rechercher un patient", "Consulter la fiche d'un patient",
                "Modifier un patient", "Archiver un patient", "Supprimer un patient"
            });
            if (choix == 0) return;

            Executer(() =>
            {
                switch (choix)
                {
                    case 1:
                        Patient cree = Enregistrer(Vue.SaisirPatient());
                        Vue.AfficherSucces($"Patient enregistré sous le numéro {cree.NumeroDossier}.");
                        break;
                    case 2:
                        Vue.AfficherListe(Rechercher(Vue.SaisirCritere()));
                        break;
                    case 3:
                        Patient? aConsulter = RechercherEtChoisir();
                        if (aConsulter != null) Vue.AfficherFiche(ObtenirFiche(aConsulter.Id));
                        break;
                    case 4:
                        Patient? aModifier = RechercherEtChoisir();
                        if (aModifier == null) return;
                        Modifier(aModifier.Id, Vue.SaisirPatient(aModifier));
                        Vue.AfficherSucces("Patient modifié.");
                        break;
                    case 5:
                        Patient? aArchiver = RechercherEtChoisir();
                        if (aArchiver == null || !Vue.Confirmer($"Archiver {aArchiver.NomComplet()} ?")) return;
                        Archiver(aArchiver.Id);
                        Vue.AfficherSucces("Patient archivé.");
                        break;
                    case 6:
                        Patient? aSupprimer = RechercherEtChoisir();
                        if (aSupprimer == null || !Vue.Confirmer($"Supprimer définitivement {aSupprimer.NomComplet()} ?")) return;
                        Supprimer(aSupprimer.Id);
                        Vue.AfficherSucces("Patient supprimé.");
                        break;
                }
            });
        }
    }
}
