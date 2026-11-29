using GestionHospitaliere.Controllers;
using GestionHospitaliere.Models;

namespace GestionHospitaliere.Views;

/// <summary>Écrans du module Pharmacie : stock, alertes, saisies de médicaments, ordonnances à délivrer.</summary>
public class PharmacieVue : VueBase
{
    public void AfficherMedicaments(IList<Medicament> medicaments)
    {
        Ecran.Titre("MÉDICAMENTS ET STOCK");
        if (medicaments.Count == 0) { Ecran.Info("Aucun médicament enregistré."); return; }
        foreach (Medicament m in medicaments) Ecran.Ligne("  " + Formater(m));
    }

    public Medicament? ChoisirMedicament(IList<Medicament> medicaments) =>
        Ecran.ChoisirDansListe("Choisir un médicament", medicaments, Formater);

    private static string Formater(Medicament m) =>
        $"{m.Code} - {m.Nom} {m.Dosage} ({m.Forme}) - stock {m.QuantiteStock} (seuil {m.SeuilAlerte}) - " +
        $"péremption {Ecran.Date(m.DatePeremption)}{(m.EstActif ? "" : " [inactif]")}";

    /// <summary>Saisie d'un nouveau médicament et de son stock initial (enregistré comme une première entrée).</summary>
    public (DonneesMedicament Donnees, int StockInitial) SaisirMedicament()
    {
        Ecran.Titre("AJOUTER UN MÉDICAMENT");
        string code = Ecran.LireTexte("Code (unique)");
        string nom = Ecran.LireTexte("Nom");
        string forme = Ecran.LireTexte("Forme (comprimé, sirop...)");
        string dosage = Ecran.LireTexte("Dosage (par exemple 500 mg)");
        int seuil = Ecran.LireEntier("Seuil d'alerte de stock");
        DateTime peremption = Ecran.LireDate("Date de péremption");
        int stock = Ecran.LireEntier("Stock initial");
        return (new DonneesMedicament(code, nom, forme, dosage, seuil, peremption), stock);
    }

    public int SaisirQuantite(string libelle) => Ecran.LireEntier(libelle);
    public string SaisirMotif(string libelle) => Ecran.LireTexte(libelle);
    public string? SaisirMotifFacultatif() => Ecran.LireTexteFacultatif("Motif");

    public void AfficherAlertes(IList<AlerteStock> alertes)
    {
        Ecran.Titre("ALERTES DE LA PHARMACIE");
        if (alertes.Count == 0) { Ecran.Info("Aucune alerte."); return; }
        foreach (AlerteStock a in alertes) Ecran.Alerte(DecrireAlerte(a));
    }

    /// <summary>Texte d'une alerte : stock faible, périmé, péremption proche (RG-PHA-06).</summary>
    public static string DecrireAlerte(AlerteStock a)
    {
        var motifs = new List<string>();
        if (a.Perime) motifs.Add("périmé");
        if (a.PeremptionProche) motifs.Add($"péremption le {Ecran.Date(a.Medicament.DatePeremption)}");
        if (a.StockFaible) motifs.Add($"stock faible ({a.Medicament.QuantiteStock} pour un seuil de {a.Medicament.SeuilAlerte})");
        return $"{a.Medicament.Code} - {a.Medicament.Nom} : {string.Join(", ", motifs)}";
    }

    // ------------------------------------------------------------------
    //  Ordonnances
    // ------------------------------------------------------------------

    public OrdonnanceAffichage? ChoisirOrdonnance(IList<OrdonnanceAffichage> ordonnances) =>
        Ecran.ChoisirDansListe("Ordonnances à délivrer", ordonnances, ConsultationVue.FormaterOrdonnance);

    public void AfficherOrdonnance(OrdonnanceAffichage o)
    {
        Ecran.SousTitre($"Ordonnance du {Ecran.DateHeure(o.Ordonnance.DateEmission)} - {Libelles.Statut(o.Ordonnance.Statut)}");
        Ecran.Ligne($"  Patient : {o.Patient}   Médecin : {o.Medecin}");
        foreach (LigneAffichage l in o.Lignes)
            Ecran.Ligne($"  - {l.Medicament} : {l.Quantite} unité(s), {l.Posologie}{(l.DureeJours != null ? $", pendant {l.DureeJours} jour(s)" : "")}");
    }
}
