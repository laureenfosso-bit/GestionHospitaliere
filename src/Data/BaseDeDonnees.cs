using GestionHospitaliere.Exceptions;
using GestionHospitaliere.Models;

namespace GestionHospitaliere.Data;

/// <summary>
/// Point d'accès unique à toutes les données : regroupe les huit dépôts (un par fichier JSON),
/// charge et vérifie les fichiers au démarrage, et garantit qu'une modification est soit
/// entièrement enregistrée, soit entièrement annulée (méthode Transaction).
/// </summary>
public class BaseDeDonnees
{
    // Un dépôt par fichier JSON. Les lignes d'ordonnance sont imbriquées dans les ordonnances.
    public DepotJson<Utilisateur> Utilisateurs { get; }
    public DepotJson<Medecin> Medecins { get; }
    public DepotJson<Patient> Patients { get; }
    public DepotJson<Medicament> Medicaments { get; }
    public DepotJson<RendezVous> RendezVous { get; }
    public DepotJson<Consultation> Consultations { get; }
    public DepotJson<Ordonnance> Ordonnances { get; }
    public DepotJson<MouvementStock> MouvementsStock { get; }

    /// <summary>Dossier qui contient les fichiers JSON.</summary>
    public string Dossier { get; }

    public BaseDeDonnees(string dossier)
    {
        Dossier = dossier;
        Utilisateurs = new DepotJson<Utilisateur>(dossier, "utilisateurs.json");
        Medecins = new DepotJson<Medecin>(dossier, "medecins.json");
        Patients = new DepotJson<Patient>(dossier, "patients.json");
        Medicaments = new DepotJson<Medicament>(dossier, "medicaments.json");
        RendezVous = new DepotJson<RendezVous>(dossier, "rendez_vous.json");
        Consultations = new DepotJson<Consultation>(dossier, "consultations.json");
        Ordonnances = new DepotJson<Ordonnance>(dossier, "ordonnances.json");
        MouvementsStock = new DepotJson<MouvementStock>(dossier, "mouvements_stock.json");
    }

    /// <summary>
    /// Localise le dossier src/Data du dépôt : d'abord depuis le dossier courant (lancement avec
    /// « dotnet run » à la racine), puis en remontant depuis l'exécutable, sinon un dossier « Data »
    /// à côté de l'exécutable.
    /// </summary>
    public static string TrouverDossierDonnees()
    {
        string depuisCourant = Path.Combine(Directory.GetCurrentDirectory(), "src", "Data");
        if (Directory.Exists(depuisCourant)) return depuisCourant;

        DirectoryInfo? dossier = new(AppContext.BaseDirectory);
        while (dossier != null)
        {
            string candidat = Path.Combine(dossier.FullName, "src", "Data");
            if (Directory.Exists(candidat)) return candidat;
            dossier = dossier.Parent;
        }

        return Path.Combine(AppContext.BaseDirectory, "Data");
    }

    // ------------------------------------------------------------------
    //  Chargement au démarrage (RG-TRA-04)
    // ------------------------------------------------------------------

    /// <summary>
    /// Charge les fichiers dans l'ordre de leurs dépendances (utilisateurs, médecins, patients,
    /// médicaments, rendez-vous, consultations, ordonnances, mouvements), puis vérifie l'intégrité.
    /// </summary>
    public void ChargerTout()
    {
        Utilisateurs.Charger();
        Medecins.Charger();
        Patients.Charger();
        Medicaments.Charger();
        RendezVous.Charger();
        Consultations.Charger();
        Ordonnances.Charger();
        MouvementsStock.Charger();
        VerifierIntegrite();
    }

    // ------------------------------------------------------------------
    //  Modification sécurisée (RG-TRA-02 et RG-TRA-08)
    // ------------------------------------------------------------------

    /// <summary>
    /// Exécute une modification des données de façon « tout ou rien ».
    /// <list type="number">
    /// <item>Une copie de sécurité de chaque dépôt concerné est prise.</item>
    /// <item>L'action modifie les listes en mémoire (elle peut lever une exception métier).</item>
    /// <item>Chaque dépôt est ensuite écrit dans son fichier JSON.</item>
    /// </list>
    /// Si l'action ou une écriture échoue, la mémoire est rétablie, les fichiers déjà écrits sont
    /// restaurés, et l'exception est relancée pour que le contrôleur l'affiche.
    /// </summary>
    /// <param name="action">Modifications à appliquer en mémoire.</param>
    /// <param name="depots">TOUS les dépôts modifiés par l'action (ils sont sauvegardés et protégés).</param>
    public void Transaction(Action action, params IDepot[] depots)
    {
        List<string> copies = depots.Select(d => d.Instantane()).ToList();
        List<int> fichiersEcrits = new();

        try
        {
            action();
            for (int i = 0; i < depots.Length; i++)
            {
                depots[i].Sauvegarder();
                fichiersEcrits.Add(i);
            }
        }
        catch
        {
            // Retour arrière en mémoire (RG-TRA-02)
            for (int i = 0; i < depots.Length; i++) depots[i].Restaurer(copies[i]);

            // Restauration des fichiers déjà écrits (RG-TRA-08), au mieux
            foreach (int i in fichiersEcrits)
            {
                try { depots[i].Sauvegarder(); } catch (HopitalException) { /* on ne masque pas l'erreur d'origine */ }
            }
            throw;
        }
    }

    // ------------------------------------------------------------------
    //  Vérification d'intégrité (RG-TRA-04 et RG-TRA-07)
    // ------------------------------------------------------------------

    /// <summary>
    /// Contrôle les références, les unicités, la cohérence des statuts, l'absence de chevauchement
    /// entre rendez-vous et l'égalité entre le stock de chaque médicament et la somme de ses mouvements.
    /// Lève DonneesCorrompuesException à la première anomalie.
    /// </summary>
    public void VerifierIntegrite()
    {
        // ----- utilisateurs -----
        VerifierUnicite(Utilisateurs.Elements.Select(u => u.NomUtilisateur.ToLowerInvariant()), Utilisateurs.NomFichier, "nomUtilisateur");
        VerifierUnicite(Utilisateurs.Elements.Select(u => u.Email.ToLowerInvariant()), Utilisateurs.NomFichier, "email");
        foreach (var u in Utilisateurs.Elements)
            Exiger(u.NombreEchecsConnexion is >= 0 and <= Utilisateur.MaxEchecs, Utilisateurs.NomFichier,
                   $"nombreEchecsConnexion hors limites pour {u.NomUtilisateur}");
        if (Utilisateurs.Elements.Count > 0)
            Exiger(Utilisateurs.Elements.Any(u => u.Role == Role.Administrateur && u.EstActif), Utilisateurs.NomFichier,
                   "aucun administrateur actif");

        // ----- médecins -----
        VerifierUnicite(Medecins.Elements.Select(m => m.UtilisateurId.ToString()), Medecins.NomFichier, "utilisateurId");
        VerifierUnicite(Medecins.Elements.Select(m => m.Matricule.ToLowerInvariant()), Medecins.NomFichier, "matricule");
        foreach (var m in Medecins.Elements)
        {
            var u = Utilisateurs.Trouver(m.UtilisateurId);
            Exiger(u != null && u.Role == Role.Medecin, Medecins.NomFichier,
                   $"le médecin {m.Matricule} doit référencer un utilisateur de rôle Médecin");
            Exiger(m.HeureDebut < m.HeureFin && m.DureeCreneauMinutes > 0, Medecins.NomFichier,
                   $"plage de travail invalide pour {m.Matricule}");
        }

        // ----- patients -----
        VerifierUnicite(Patients.Elements.Select(p => p.NumeroDossier.ToLowerInvariant()), Patients.NomFichier, "numeroDossier");
        VerifierUnicite(Patients.Elements.Select(p =>
            $"{p.Nom}|{p.Prenom}|{p.DateNaissance:yyyyMMdd}|{p.Telephone}".ToLowerInvariant()), Patients.NomFichier, "identité du patient");

        // ----- médicaments -----
        VerifierUnicite(Medicaments.Elements.Select(m => m.Code.ToLowerInvariant()), Medicaments.NomFichier, "code");
        foreach (var m in Medicaments.Elements)
            Exiger(m.QuantiteStock >= 0 && m.SeuilAlerte >= 0, Medicaments.NomFichier, $"quantités négatives pour {m.Code}");

        // ----- rendez-vous -----
        foreach (var r in RendezVous.Elements)
        {
            Exiger(Patients.Trouver(r.PatientId) != null, RendezVous.NomFichier, "patientId inconnu");
            Exiger(Medecins.Trouver(r.MedecinId) != null, RendezVous.NomFichier, "medecinId inconnu");
            Exiger(Utilisateurs.Trouver(r.CreeParId) != null, RendezVous.NomFichier, "creeParId inconnu");
            Exiger((r.Statut == StatutRendezVous.Annule) == !string.IsNullOrWhiteSpace(r.MotifAnnulation),
                   RendezVous.NomFichier, "motifAnnulation obligatoire si et seulement si le statut est Annule");
        }
        var planifies = RendezVous.Elements.Where(r => r.Statut == StatutRendezVous.Planifie).ToList();
        VerifierAbsenceChevauchement(planifies.GroupBy(r => r.MedecinId), "médecin");
        VerifierAbsenceChevauchement(planifies.GroupBy(r => r.PatientId), "patient");

        // ----- consultations -----
        VerifierUnicite(Consultations.Elements.Select(c => c.RendezVousId.ToString()), Consultations.NomFichier, "rendezVousId");
        foreach (var c in Consultations.Elements)
        {
            var rdv = RendezVous.Trouver(c.RendezVousId);
            Exiger(rdv != null, Consultations.NomFichier, "rendezVousId inconnu");
            if (c.Statut == StatutConsultation.Terminee)
            {
                Exiger(!string.IsNullOrWhiteSpace(c.Diagnostic), Consultations.NomFichier, "diagnostic vide pour une consultation terminée");
                Exiger(rdv!.Statut == StatutRendezVous.Honore, Consultations.NomFichier, "une consultation terminée suppose un rendez-vous honoré");
            }
        }

        // ----- ordonnances et lignes -----
        foreach (var o in Ordonnances.Elements)
        {
            Exiger(Consultations.Trouver(o.ConsultationId) != null, Ordonnances.NomFichier, "consultationId inconnu");
            Exiger(o.Lignes.Count >= 1, Ordonnances.NomFichier, "une ordonnance doit avoir au moins une ligne");
            Exiger(o.Lignes.Select(l => l.MedicamentId).Distinct().Count() == o.Lignes.Count, Ordonnances.NomFichier,
                   "médicament en double dans une ordonnance");
            foreach (var l in o.Lignes)
            {
                Exiger(Medicaments.Trouver(l.MedicamentId) != null, Ordonnances.NomFichier, "medicamentId inconnu");
                Exiger(l.Quantite > 0 && !string.IsNullOrWhiteSpace(l.Posologie), Ordonnances.NomFichier, "ligne invalide");
            }
            bool delivree = o.Statut == StatutOrdonnance.Delivree;
            Exiger(delivree == (o.DelivreeParId != null && o.DateDelivrance != null)
                   && (delivree || (o.DelivreeParId == null && o.DateDelivrance == null)),
                   Ordonnances.NomFichier, "delivreeParId et dateDelivrance doivent être renseignés si et seulement si le statut est Delivree");
        }

        // ----- mouvements de stock -----
        foreach (var mv in MouvementsStock.Elements)
        {
            Exiger(Medicaments.Trouver(mv.MedicamentId) != null, MouvementsStock.NomFichier, "medicamentId inconnu");
            Exiger(Utilisateurs.Trouver(mv.UtilisateurId) != null, MouvementsStock.NomFichier, "utilisateurId inconnu");
            Exiger(mv.Type == TypeMouvement.Correction ? mv.Quantite != 0 : mv.Quantite > 0, MouvementsStock.NomFichier, "quantité invalide");
            Exiger(mv.Type == TypeMouvement.Sortie
                       ? mv.OrdonnanceId != null && Ordonnances.Trouver(mv.OrdonnanceId.Value) != null
                       : mv.OrdonnanceId == null,
                   MouvementsStock.NomFichier, "ordonnanceId obligatoire pour une sortie, vide sinon");
        }

        // ----- RG-TRA-07 : stock = somme des mouvements -----
        foreach (var m in Medicaments.Elements)
        {
            int somme = MouvementsStock.Elements.Where(mv => mv.MedicamentId == m.Id).Sum(mv => mv.Delta());
            Exiger(somme == m.QuantiteStock, Medicaments.NomFichier,
                   $"le stock de {m.Code} ({m.QuantiteStock}) ne correspond pas à la somme de ses mouvements ({somme})");
        }
    }

    private static void Exiger(bool condition, string fichier, string message)
    {
        if (!condition) throw new DonneesCorrompuesException($"{fichier} : {message}.");
    }

    private static void VerifierUnicite(IEnumerable<string> valeurs, string fichier, string cle)
    {
        bool doublon = valeurs.GroupBy(v => v).Any(g => g.Count() > 1);
        Exiger(!doublon, fichier, $"valeur en double pour {cle}");
    }

    /// <summary>Vérifie qu'aucun groupe de rendez-vous planifiés ne contient deux créneaux qui se recouvrent.</summary>
    private static void VerifierAbsenceChevauchement(IEnumerable<IGrouping<Guid, RendezVous>> groupes, string proprietaire)
    {
        foreach (var groupe in groupes)
        {
            DateTime? finMax = null;
            foreach (var r in groupe.OrderBy(x => x.DateHeureDebut))
            {
                if (finMax != null && r.DateHeureDebut < finMax)
                    throw new DonneesCorrompuesException($"rendez_vous.json : chevauchement de rendez-vous pour un même {proprietaire}.");
                if (finMax == null || r.DateHeureFin() > finMax) finMax = r.DateHeureFin();
            }
        }
    }
}
