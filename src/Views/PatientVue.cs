using GestionHospitaliere.Controllers;
using GestionHospitaliere.Models;

namespace GestionHospitaliere.Views;

/// <summary>Écrans du module Patients : saisie, recherche, liste et fiche.</summary>
public class PatientVue : VueBase
{
    /// <summary>
    /// Saisie des informations d'un patient. Pour une modification, un champ laissé vide
    /// conserve la valeur actuelle du patient.
    /// </summary>
    public DonneesPatient SaisirPatient(Patient? existant = null)
    {
        Ecran.Titre(existant == null ? "ENREGISTRER UN PATIENT" : $"MODIFIER LE PATIENT {existant.NumeroDossier}");
        if (existant != null) Ecran.Info("Laissez un champ vide pour conserver sa valeur actuelle.");

        string nom = Demander("Nom", existant?.Nom);
        string prenom = Demander("Prénom", existant?.Prenom);

        DateTime dateNaissance;
        if (existant == null) dateNaissance = Ecran.LireDate("Date de naissance");
        else dateNaissance = Ecran.LireDateFacultative($"Date de naissance [{Ecran.Date(existant.DateNaissance)}]") ?? existant.DateNaissance;

        Sexe sexe = Ecran.ChoisirEnum<Sexe>("Sexe", existant == null ? "Annuler" : "Conserver") ?? existant?.Sexe
                    ?? throw new OperationCanceledException();
        string telephone = Demander("Téléphone", existant?.Telephone);
        string? adresse = existant == null ? Ecran.LireTexteFacultatif("Adresse")
                                           : Garder("Adresse", existant.Adresse) ?? existant.Adresse;
        GroupeSanguin groupe = Ecran.ChoisirEnum<GroupeSanguin>("Groupe sanguin", existant == null ? "Inconnu" : "Conserver", Libelles.Groupe)
                               ?? existant?.GroupeSanguin ?? GroupeSanguin.Inconnu;

        string? allergiesSaisie = Ecran.LireTexteFacultatif(
            existant == null ? "Allergies (séparées par des virgules)"
                             : $"Allergies [{string.Join(", ", existant.Allergies)}] (séparées par des virgules)");
        List<string> allergies = allergiesSaisie == null
            ? (existant?.Allergies ?? new List<string>())
            : allergiesSaisie.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

        string? contactNom = existant == null ? Ecran.LireTexteFacultatif("Personne à prévenir (nom)")
                                              : Garder("Personne à prévenir (nom)", existant.PersonneAPrevenirNom) ?? existant.PersonneAPrevenirNom;
        string? contactTel = existant == null ? Ecran.LireTexteFacultatif("Personne à prévenir (téléphone)")
                                              : Garder("Personne à prévenir (téléphone)", existant.PersonneAPrevenirTelephone) ?? existant.PersonneAPrevenirTelephone;

        return new DonneesPatient(nom, prenom, dateNaissance, sexe, telephone, adresse, groupe, allergies, contactNom, contactTel);
    }

    /// <summary>Texte obligatoire ; en modification, une saisie vide reprend la valeur actuelle.</summary>
    private static string Demander(string libelle, string? courant)
    {
        if (courant == null) return Ecran.LireTexte(libelle);
        string saisie = Ecran.LireTexte($"{libelle} [{courant}]");
        return saisie.Length == 0 ? courant : saisie;
    }

    /// <summary>Texte facultatif en modification : retourne null si la saisie est vide (valeur conservée).</summary>
    private static string? Garder(string libelle, string? courant)
    {
        string saisie = Ecran.LireTexte($"{libelle} [{courant ?? "-"}]");
        return saisie.Length == 0 ? null : saisie;
    }

    public string SaisirCritere()
    {
        Ecran.SousTitre("Recherche d'un patient");
        return Ecran.LireTexte("Nom, prénom, numéro de dossier ou téléphone");
    }

    public void AfficherListe(IList<Patient> patients)
    {
        Ecran.Titre("PATIENTS");
        if (patients.Count == 0) { Ecran.Info("Aucun patient trouvé."); return; }
        foreach (Patient p in patients) Ecran.Ligne("  " + Formater(p));
    }

    public Patient? ChoisirPatient(IList<Patient> patients) =>
        Ecran.ChoisirDansListe("Résultats de la recherche", patients, Formater);

    private static string Formater(Patient p) =>
        $"{p.NumeroDossier} - {p.NomComplet()} - né(e) le {Ecran.Date(p.DateNaissance)}{(p.EstArchive ? " (archivé)" : "")}";

    public void AfficherFiche(Patient p)
    {
        Ecran.Titre($"FICHE PATIENT {p.NumeroDossier}");
        Ecran.Ligne($"  Nom complet        : {p.NomComplet()}");
        Ecran.Ligne($"  Né(e) le           : {Ecran.Date(p.DateNaissance)} ({p.CalculerAge()} ans)");
        Ecran.Ligne($"  Sexe               : {p.Sexe}");
        Ecran.Ligne($"  Téléphone          : {p.Telephone}");
        Ecran.Ligne($"  Adresse            : {p.Adresse ?? "-"}");
        Ecran.Ligne($"  Groupe sanguin     : {Libelles.Groupe(p.GroupeSanguin)}");
        Ecran.Ligne($"  Allergies          : {(p.Allergies.Count == 0 ? "aucune" : string.Join(", ", p.Allergies))}");
        Ecran.Ligne($"  Personne à prévenir: {p.PersonneAPrevenirNom ?? "-"} {p.PersonneAPrevenirTelephone}");
        Ecran.Ligne($"  Statut             : {(p.EstArchive ? "archivé" : "actif")}");
    }
}
