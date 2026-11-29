using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace GestionHospitaliere.Api;

/// <summary>
/// Jetons d'accès de l'API. Après une connexion réussie, le client reçoit un jeton aléatoire à présenter
/// dans l'en-tête « Authorization: Bearer ». Les jetons sont conservés en mémoire : ils disparaissent
/// à l'arrêt du serveur (les utilisateurs doivent alors se reconnecter).
/// </summary>
public class JetonsApi
{
    private static readonly TimeSpan Duree = TimeSpan.FromHours(8);
    private readonly ConcurrentDictionary<string, (Guid UtilisateurId, DateTime ExpireLe)> _jetons = new();

    /// <summary>Émet un jeton aléatoire (32 octets) pour l'utilisateur.</summary>
    public (string Jeton, DateTime ExpireLe) Emettre(Guid utilisateurId)
    {
        string jeton = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
        DateTime expire = DateTime.UtcNow + Duree;
        _jetons[jeton] = (utilisateurId, expire);
        return (jeton, expire);
    }

    /// <summary>Retourne l'utilisateur du jeton, ou null si le jeton est inconnu ou expiré.</summary>
    public Guid? Valider(string? jeton)
    {
        if (string.IsNullOrEmpty(jeton) || !_jetons.TryGetValue(jeton, out var entree)) return null;
        if (entree.ExpireLe <= DateTime.UtcNow)
        {
            _jetons.TryRemove(jeton, out _);
            return null;
        }
        return entree.UtilisateurId;
    }

    public void Revoquer(string? jeton)
    {
        if (!string.IsNullOrEmpty(jeton)) _jetons.TryRemove(jeton, out _);
    }
}
