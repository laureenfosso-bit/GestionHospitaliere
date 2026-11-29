namespace GestionHospitaliere.Models;

/// <summary>
/// Trace de chaque variation du stock : elle explique pourquoi la quantité d'un médicament a changé.
/// Règle de cohérence (RG-TRA-07) : le stock d'un médicament est toujours égal à la somme de ses mouvements.
/// </summary>
public class MouvementStock : Entite
{
    public Guid MedicamentId { get; set; }
    public Guid UtilisateurId { get; set; }
    public TypeMouvement Type { get; set; }

    /// <summary>
    /// Strictement positive pour une entrée ou une sortie ; non nulle (positive ou négative)
    /// pour une correction (RG-PHA-04).
    /// </summary>
    public int Quantite { get; set; }

    /// <summary>Obligatoire pour une sortie (ordonnance délivrée), vide sinon.</summary>
    public Guid? OrdonnanceId { get; set; }

    /// <summary>Obligatoire pour une correction.</summary>
    public string? Motif { get; set; }
    public DateTime DateMouvement { get; set; } = DateTime.UtcNow;

    /// <summary>Effet du mouvement sur le stock : négatif pour une sortie, positif sinon.</summary>
    public int Delta() => Type == TypeMouvement.Sortie ? -Quantite : Quantite;
}
