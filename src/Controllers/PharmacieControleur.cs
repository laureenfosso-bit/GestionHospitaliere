using GestionHospitaliere.Data;
using GestionHospitaliere.Exceptions;
using GestionHospitaliere.Models;
using GestionHospitaliere.Views;

namespace GestionHospitaliere.Controllers;

/// <summary>
/// Module 5 : gestion de la pharmacie.
/// Règles appliquées : RG-PHA-01 à RG-PHA-11 (médicaments, mouvements de stock, alertes, délivrance en tout ou rien).
/// </summary>
public class PharmacieControleur : ControleurBase<PharmacieVue>
{
    public PharmacieControleur(BaseDeDonnees bd, Session session, PharmacieVue vue) : base(bd, session, vue) { }

    // ==================================================================
    //  Logique métier
    // ==================================================================

    /// <summary>
    /// Seul point où le stock d'un médicament varie (RG-PHA-03) : crée un mouvement de stock tracé
    /// et met à jour la quantité. Le stock ne peut jamais devenir négatif (RG-PHA-05).
    /// Doit être appelée à l'intérieur d'une transaction qui sauvegarde les médicaments ET les mouvements.
    /// </summary>
    private void AppliquerMouvement(Medicament medicament, TypeMouvement type, int quantite, Guid? ordonnanceId, string? motif)
    {
        int delta = type == TypeMouvement.Sortie ? -quantite : quantite;
        if (medicament.QuantiteStock + delta < 0)
            throw new StockInsuffisantException(
                $"Stock insuffisant pour {medicament.Nom} : {medicament.QuantiteStock} disponible(s).");

        Bd.MouvementsStock.Ajouter(new MouvementStock
        {
            MedicamentId = medicament.Id, UtilisateurId = Session.Utilisateur.Id,
            Type = type, Quantite = quantite, OrdonnanceId = ordonnanceId, Motif = motif
        });
        medicament.QuantiteStock += delta;
        medicament.Toucher();
    }

    public List<Medicament> ListerMedicaments()
    {
        Session.ExigerRole(Role.Pharmacien);
        return Bd.Medicaments.Elements.OrderBy(m => m.Nom).ToList();
    }

    /// <summary>
    /// Ajoute un médicament (RG-PHA-02). Le médicament naît avec un stock nul : le stock initial
    /// est enregistré comme une première entrée (RG-PHA-03).
    /// </summary>
    public Medicament AjouterMedicament(DonneesMedicament d, int stockInitial)
    {
        Session.ExigerRole(Role.Pharmacien);                                            // RG-PHA-01
        string code = Validateur.Obligatoire(d.Code, "Code");
        string nom = Validateur.Obligatoire(d.Nom, "Nom");
        string forme = Validateur.Obligatoire(d.Forme, "Forme");
        string dosage = Validateur.Obligatoire(d.Dosage, "Dosage");
        if (d.SeuilAlerte < 0) throw new ValidationException("Le seuil d'alerte ne peut pas être négatif.");
        if (stockInitial < 0) throw new ValidationException("Le stock initial ne peut pas être négatif.");
        if (d.DatePeremption.Date <= DateTime.Now.Date)
            throw new ValidationException("La date de péremption doit être dans le futur.");
        if (Bd.Medicaments.Elements.Any(m => string.Equals(m.Code, code, StringComparison.OrdinalIgnoreCase)))
            throw new DoublonException("Ce code de médicament existe déjà.");

        var medicament = new Medicament
        {
            Code = code, Nom = nom, Forme = forme, Dosage = dosage, SeuilAlerte = d.SeuilAlerte,
            DatePeremption = DateTime.SpecifyKind(d.DatePeremption.Date, DateTimeKind.Utc), QuantiteStock = 0, EstActif = true
        };

        Bd.Transaction(() =>
        {
            Bd.Medicaments.Ajouter(medicament);
            if (stockInitial > 0) AppliquerMouvement(medicament, TypeMouvement.Entree, stockInitial, null, "Stock initial");
        }, Bd.Medicaments, Bd.MouvementsStock);

        return medicament;
    }

    /// <summary>Enregistre une entrée de stock : quantité strictement positive (RG-PHA-04).</summary>
    public void EnregistrerEntree(Guid medicamentId, int quantite, string? motif)
    {
        Session.ExigerRole(Role.Pharmacien);
        Medicament medicament = Bd.Medicaments.Obtenir(medicamentId, "Médicament");
        Validateur.StrictementPositif(quantite, "Quantité");

        Bd.Transaction(() => AppliquerMouvement(medicament, TypeMouvement.Entree, quantite, null, Validateur.Facultatif(motif)),
                       Bd.Medicaments, Bd.MouvementsStock);
    }

    /// <summary>Corrige le stock (quantité positive ou négative, non nulle) ; le motif est obligatoire (RG-PHA-04).</summary>
    public void Corriger(Guid medicamentId, int quantiteSignee, string? motif)
    {
        Session.ExigerRole(Role.Pharmacien);
        Medicament medicament = Bd.Medicaments.Obtenir(medicamentId, "Médicament");
        if (quantiteSignee == 0) throw new ValidationException("La correction ne peut pas être nulle.");
        string motifValide = Validateur.Obligatoire(motif, "Motif");

        Bd.Transaction(() => AppliquerMouvement(medicament, TypeMouvement.Correction, quantiteSignee, null, motifValide),
                       Bd.Medicaments, Bd.MouvementsStock);
    }

    /// <summary>Désactive un médicament : il n'est jamais supprimé, son historique est conservé (RG-PHA-11).</summary>
    public void Desactiver(Guid medicamentId)
    {
        Session.ExigerRole(Role.Pharmacien);
        Medicament medicament = Bd.Medicaments.Obtenir(medicamentId, "Médicament");
        if (!medicament.EstActif)
            throw new OperationInterditeException("Ce médicament est déjà inactif.");

        Bd.Transaction(() => { medicament.EstActif = false; medicament.Toucher(); }, Bd.Medicaments);
    }

    /// <summary>Alertes (RG-PHA-06) : stock faible, médicament périmé ou périmant dans 3 jours ou moins.</summary>
    public List<AlerteStock> Alertes()
    {
        Session.ExigerRole(Role.Pharmacien);
        return Bd.Medicaments.Elements
            .Where(m => m.EstActif)
            .Select(m => new AlerteStock(m, m.EstEnAlerteStock(), m.EstPerime(), m.EstProchePeremption()))
            .Where(a => a.StockFaible || a.Perime || a.PeremptionProche)
            .OrderBy(a => a.Medicament.Nom).ToList();
    }

    /// <summary>Ordonnances émises, en attente de délivrance. Le pharmacien n'accède qu'aux ordonnances (RG-CON-07).</summary>
    public List<OrdonnanceAffichage> OrdonnancesEmises()
    {
        Session.ExigerRole(Role.Pharmacien);
        return Bd.Ordonnances.Elements
            .Where(o => o.Statut == StatutOrdonnance.Emise)
            .OrderBy(o => o.DateEmission)
            .Select(o => Presentateur.Ordonnance(Bd, o)).ToList();
    }

    public OrdonnanceAffichage ConsulterOrdonnance(Guid ordonnanceId)
    {
        Session.ExigerRole(Role.Pharmacien);
        return Presentateur.Ordonnance(Bd, Bd.Ordonnances.Obtenir(ordonnanceId, "Ordonnance"));
    }

    /// <summary>
    /// Diagramme « Vérifier la disponibilité du stock » : pour chaque ligne, le médicament existe, n'est pas périmé
    /// (RG-PHA-09) et son stock couvre la quantité demandée (RG-PHA-08). Aucune modification n'est faite ici.
    /// </summary>
    public void VerifierStock(Ordonnance ordonnance)
    {
        foreach (LigneOrdonnance ligne in ordonnance.Lignes)
        {
            Medicament medicament = Bd.Medicaments.Trouver(ligne.MedicamentId)
                                    ?? throw new ElementIntrouvableException("Médicament introuvable.");
            if (medicament.EstPerime())
                throw new MedicamentPerimeException($"{medicament.Nom} est périmé : l'ordonnance ne peut pas être délivrée.");
            if (medicament.QuantiteStock < ligne.Quantite)
                throw new StockInsuffisantException(
                    $"Stock insuffisant pour {medicament.Nom} : {medicament.QuantiteStock} disponible(s) pour {ligne.Quantite} demandé(s). Rien n'est délivré.");
        }
    }

    /// <summary>
    /// Délivre une ordonnance, en tout ou rien (diagramme « Délivrer une ordonnance », RG-PHA-07 à RG-PHA-10).
    /// Toutes les lignes sont d'abord vérifiées ; ensuite, une seule transaction crée un mouvement de sortie par ligne,
    /// décrémente les stocks et passe l'ordonnance à Délivrée. Trois fichiers sont sauvegardés ensemble (RG-TRA-08).
    /// </summary>
    /// <returns>Les alertes de stock déclenchées par cette délivrance (stock faible), à afficher au pharmacien.</returns>
    public List<AlerteStock> Delivrer(Guid ordonnanceId)
    {
        Session.ExigerRole(Role.Pharmacien);
        Ordonnance ordonnance = Bd.Ordonnances.Obtenir(ordonnanceId, "Ordonnance");

        if (ordonnance.Statut != StatutOrdonnance.Emise)                                  // RG-PHA-07
            throw new OrdonnanceDejaDelivreeException();

        VerifierStock(ordonnance);                                                        // RG-PHA-08, RG-PHA-09

        Guid pharmacienId = Session.Utilisateur.Id;
        var medicamentsTouches = new List<Medicament>();

        Bd.Transaction(() =>
        {
            foreach (LigneOrdonnance ligne in ordonnance.Lignes)
            {
                Medicament medicament = Bd.Medicaments.Obtenir(ligne.MedicamentId, "Médicament");
                AppliquerMouvement(medicament, TypeMouvement.Sortie, ligne.Quantite, ordonnance.Id, null);
                medicamentsTouches.Add(medicament);
            }
            ordonnance.MarquerDelivree(pharmacienId);                                     // RG-PHA-10
        }, Bd.Ordonnances, Bd.Medicaments, Bd.MouvementsStock);

        return medicamentsTouches
            .Where(m => m.EstEnAlerteStock())
            .Select(m => new AlerteStock(m, true, m.EstPerime(), m.EstProchePeremption())).ToList();
    }

    // ==================================================================
    //  Parcours interactifs
    // ==================================================================

    public void Menu()
    {
        while (true)
        {
            int choix = Vue.ChoisirMenu("PHARMACIE", new[]
            {
                "Consulter le stock", "Consulter les alertes", "Ajouter un médicament", "Enregistrer une entrée de stock",
                "Corriger le stock", "Désactiver un médicament", "Consulter une ordonnance", "Délivrer une ordonnance"
            });
            if (choix == 0) return;

            Executer(() =>
            {
                switch (choix)
                {
                    case 1: Vue.AfficherMedicaments(ListerMedicaments()); break;
                    case 2: Vue.AfficherAlertes(Alertes()); break;
                    case 3:
                        var saisie = Vue.SaisirMedicament();
                        AjouterMedicament(saisie.Donnees, saisie.StockInitial);
                        Vue.AfficherSucces("Médicament ajouté.");
                        break;
                    case 4:
                        Medicament? pourEntree = Vue.ChoisirMedicament(ListerMedicaments());
                        if (pourEntree == null) return;
                        EnregistrerEntree(pourEntree.Id, Vue.SaisirQuantite("Quantité reçue"), Vue.SaisirMotifFacultatif());
                        Vue.AfficherSucces("Entrée enregistrée.");
                        break;
                    case 5:
                        Medicament? aCorriger = Vue.ChoisirMedicament(ListerMedicaments());
                        if (aCorriger == null) return;
                        Corriger(aCorriger.Id, Vue.SaisirQuantite("Correction (positive ou négative)"), Vue.SaisirMotif("Motif (obligatoire)"));
                        Vue.AfficherSucces("Stock corrigé.");
                        break;
                    case 6:
                        Medicament? aDesactiver = Vue.ChoisirMedicament(ListerMedicaments().Where(m => m.EstActif).ToList());
                        if (aDesactiver == null || !Vue.Confirmer($"Désactiver {aDesactiver.Nom} ?")) return;
                        Desactiver(aDesactiver.Id);
                        Vue.AfficherSucces("Médicament désactivé.");
                        break;
                    case 7:
                        OrdonnanceAffichage? aConsulter = Vue.ChoisirOrdonnance(OrdonnancesEmises());
                        if (aConsulter != null) Vue.AfficherOrdonnance(ConsulterOrdonnance(aConsulter.Ordonnance.Id));
                        break;
                    case 8: DelivrerInteractif(); break;
                }
            });
        }
    }

    private void DelivrerInteractif()
    {
        OrdonnanceAffichage? choisie = Vue.ChoisirOrdonnance(OrdonnancesEmises());
        if (choisie == null) return;

        Vue.AfficherOrdonnance(ConsulterOrdonnance(choisie.Ordonnance.Id));
        if (!Vue.Confirmer("Confirmer la délivrance ?")) return;

        List<AlerteStock> alertes = Delivrer(choisie.Ordonnance.Id);
        Vue.AfficherSucces("Ordonnance délivrée.");
        foreach (AlerteStock a in alertes) Vue.AfficherAlerte(PharmacieVue.DecrireAlerte(a));
    }
}
