using System.Security.Cryptography;

namespace GestionHospitaliere.Models;

/// <summary>
/// Toute personne autorisée à se connecter à l'application (module Authentification).
/// Le mot de passe n'est jamais conservé en clair : on stocke une empreinte
/// (PBKDF2 / SHA-256) accompagnée d'un sel aléatoire (RG-AUT-08).
/// </summary>
public class Utilisateur : Entite
{
    /// <summary>Nombre d'échecs de connexion consécutifs qui déclenche le verrouillage (RG-AUT-13).</summary>
    public const int MaxEchecs = 5;

    /// <summary>Durée du verrouillage du compte (RG-AUT-13).</summary>
    public static readonly TimeSpan DureeVerrouillage = TimeSpan.FromHours(1);

    private const int Iterations = 100_000;

    public string NomUtilisateur { get; set; } = string.Empty;   // unique, 3 à 30 caractères, sans espace
    public string MotDePasseHash { get; set; } = string.Empty;   // empreinte en Base64
    public string Sel { get; set; } = string.Empty;              // sel en Base64
    public Role Role { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Prenom { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;            // unique, format valide
    public string Telephone { get; set; } = string.Empty;
    public bool EstActif { get; set; } = true;                   // un compte désactivé ne peut plus se connecter
    public DateTime? DerniereConnexion { get; set; }
    public int NombreEchecsConnexion { get; set; }               // de 0 à 5
    public DateTime? VerrouilleJusqua { get; set; }              // renseignée seulement si le compte est verrouillé

    /// <summary>Nom complet affiché dans les menus et les listes.</summary>
    public string NomComplet() => $"{Prenom} {Nom}";

    // ------------------------------------------------------------------
    //  Mot de passe
    // ------------------------------------------------------------------

    /// <summary>Calcule l'empreinte d'un mot de passe avec un sel donné (ou généré s'il est absent).</summary>
    private static (string hash, string sel) CalculerEmpreinte(string motDePasse, byte[]? sel = null)
    {
        sel ??= RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(motDePasse, sel, Iterations, HashAlgorithmName.SHA256, 32);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(sel));
    }

    /// <summary>Définit un nouveau mot de passe : génère un sel neuf et stocke l'empreinte.</summary>
    public void DefinirMotDePasse(string motDePasse)
    {
        (MotDePasseHash, Sel) = CalculerEmpreinte(motDePasse);
        Toucher();
    }

    /// <summary>Vérifie un mot de passe saisi, en comparant les empreintes en temps constant.</summary>
    public bool VerifierMotDePasse(string motDePasse)
    {
        if (string.IsNullOrEmpty(Sel) || string.IsNullOrEmpty(MotDePasseHash)) return false;
        var (hash, _) = CalculerEmpreinte(motDePasse, Convert.FromBase64String(Sel));
        return CryptographicOperations.FixedTimeEquals(
            Convert.FromBase64String(hash), Convert.FromBase64String(MotDePasseHash));
    }

    // ------------------------------------------------------------------
    //  Verrouillage du compte (RG-AUT-13)
    // ------------------------------------------------------------------

    /// <summary>Vrai tant que la date de fin de verrouillage n'est pas atteinte.</summary>
    public bool EstVerrouille() => VerrouilleJusqua.HasValue && VerrouilleJusqua.Value > DateTime.UtcNow;

    /// <summary>
    /// Enregistre un échec de connexion. Un verrouillage échu remet d'abord le
    /// compteur à zéro ; au cinquième échec consécutif, le compte est verrouillé une heure.
    /// </summary>
    public void EnregistrerEchec()
    {
        if (VerrouilleJusqua.HasValue && VerrouilleJusqua.Value <= DateTime.UtcNow)
        {
            NombreEchecsConnexion = 0;
            VerrouilleJusqua = null;
        }

        NombreEchecsConnexion = Math.Min(NombreEchecsConnexion + 1, MaxEchecs);
        if (NombreEchecsConnexion >= MaxEchecs)
            VerrouilleJusqua = DateTime.UtcNow + DureeVerrouillage;
        Toucher();
    }

    /// <summary>Remet le compteur d'échecs à zéro (connexion réussie, RG-AUT-04).</summary>
    public void ReinitialiserEchecs()
    {
        NombreEchecsConnexion = 0;
        VerrouilleJusqua = null;
        Toucher();
    }
}
