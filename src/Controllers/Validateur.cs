using System.Text.RegularExpressions;
using GestionHospitaliere.Exceptions;

namespace GestionHospitaliere.Controllers;

/// <summary>
/// Contrôles de validité réutilisés par les contrôleurs : champs obligatoires, formats, plages de valeurs.
/// Toute donnée invalide lève une ValidationException avec un message clair.
/// </summary>
public static class Validateur
{
    private static readonly Regex Email = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private static readonly Regex Telephone = new(@"^\+?[0-9]{8,15}$", RegexOptions.Compiled);

    /// <summary>Exige un texte non vide et retourne sa version nettoyée (espaces de début et de fin retirés).</summary>
    public static string Obligatoire(string? valeur, string champ)
    {
        if (string.IsNullOrWhiteSpace(valeur))
            throw new ValidationException($"Le champ « {champ} » est obligatoire.");
        return valeur.Trim();
    }

    /// <summary>Retourne null si le texte est vide, sinon le texte nettoyé (champ facultatif).</summary>
    public static string? Facultatif(string? valeur) =>
        string.IsNullOrWhiteSpace(valeur) ? null : valeur.Trim();

    /// <summary>Exige un numéro de téléphone valide (8 à 15 chiffres, « + » initial facultatif) ; espaces et tirets tolérés.</summary>
    public static string TelephoneValide(string? valeur, string champ = "Téléphone")
    {
        string brut = Obligatoire(valeur, champ);
        string nettoye = Regex.Replace(brut, @"[\s\-\.]", "");
        if (!Telephone.IsMatch(nettoye))
            throw new ValidationException($"Le champ « {champ} » n'a pas un format valide (8 à 15 chiffres, « + » initial facultatif).");
        return nettoye;
    }

    public static string EmailValide(string? valeur)
    {
        string email = Obligatoire(valeur, "Email");
        if (!Email.IsMatch(email))
            throw new ValidationException("L'adresse email n'a pas un format valide.");
        return email;
    }

    /// <summary>Nom d'utilisateur : 3 à 30 caractères, sans espace.</summary>
    public static string NomUtilisateurValide(string? valeur)
    {
        string nom = Obligatoire(valeur, "Nom d'utilisateur");
        if (nom.Length is < 3 or > 30 || nom.Any(char.IsWhiteSpace))
            throw new ValidationException("Le nom d'utilisateur doit contenir de 3 à 30 caractères, sans espace.");
        return nom;
    }

    /// <summary>Robustesse du mot de passe (RG-AUT-08) : huit caractères minimum avec au moins une lettre et un chiffre.</summary>
    public static string MotDePasseRobuste(string? valeur)
    {
        if (string.IsNullOrEmpty(valeur) || valeur.Length < 8 || !valeur.Any(char.IsLetter) || !valeur.Any(char.IsDigit))
            throw new ValidationException("Le mot de passe doit contenir au moins 8 caractères, avec des lettres et des chiffres.");
        return valeur;
    }

    public static int StrictementPositif(int valeur, string champ)
    {
        if (valeur <= 0)
            throw new ValidationException($"Le champ « {champ} » doit être strictement positif.");
        return valeur;
    }
}
