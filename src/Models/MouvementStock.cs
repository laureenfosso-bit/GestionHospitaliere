namespace GestionHospitaliere.Models;

// Trace de chaque variation du stock : elle explique pourquoi la quantité d'un médicament a changé.
// Règle de cohérence (RG-TRA-07) : le stock d'un médicament est toujours égal à la somme de ses mouvements
public class MouvementStock : Entite
{
    public Guid MedicamentId { get; set; }
    public Guid UtilisateurId { get; set; }
    public TypeMouvement Type { get; set; }

    // Strictement positive pour une entrée ou une sortie ; non nulle (positive ou négative)
    // pour une correction (RG-PHA-04)
    public int Quantite { get; set; }

    // Obligatoire pour une sortie (ordonnance délivrée), vide sinon
    public Guid? OrdonnanceId { get; set; }

    //Obligatoire pour une correction
    public string? Motif { get; set; }
    public DateTime DateMouvement { get; set; } = DateTime.UtcNow;

    // Effet du mouvement sur le stock : négatif pour une sortie, positif sinon
    public int Delta() => Type == TypeMouvement.Sortie ? -Quantite : Quantite;
}
