namespace GestionHospitaliere.Models;

// =====================================================================
//  Énumérations du modèle.
//  Dans les fichiers JSON, elles sont stockées sous forme de texte
//  (par exemple "Planifie"), jamais sous forme de numéro.
// =====================================================================

/// <summary>Rôle d'un utilisateur : détermine ce qu'il a le droit de faire.</summary>
public enum Role
{
    Administrateur,
    Receptionniste,
    Medecin,
    Pharmacien
}

public enum Sexe
{
    Masculin,
    Feminin
}

public enum GroupeSanguin
{
    APositif, ANegatif,
    BPositif, BNegatif,
    ABPositif, ABNegatif,
    OPositif, ONegatif,
    Inconnu
}

/// <summary>Cycle de vie d'un rendez-vous : Planifie vers Honore ou Annule (états définitifs, RG-RDV-07).</summary>
public enum StatutRendezVous
{
    Planifie,
    Honore,
    Annule
}

public enum StatutConsultation
{
    EnCours,
    Terminee
}

public enum StatutOrdonnance
{
    Emise,
    Delivree,
    Annulee
}

public enum TypeMouvement
{
    Entree,
    Sortie,
    Correction
}
