namespace GestionHospitaliere.Models;

/// <summary>Médicament disponible à la pharmacie (module Pharmacie).</summary>
public class Medicament : Entite
{
    /// <summary>Nombre de jours avant la péremption à partir duquel une alerte s'affiche (RG-PHA-06).</summary>
    public const int JoursAlertePeremption = 3;

    public string Code { get; set; } = string.Empty;             // lisible et unique
    public string Nom { get; set; } = string.Empty;
    public string Forme { get; set; } = string.Empty;            // comprimé, sirop...
    public string Dosage { get; set; } = string.Empty;           // par exemple "500 mg"

    /// <summary>
    /// Quantité en stock. Elle ne se modifie JAMAIS directement : chaque variation
    /// passe par un MouvementStock (RG-PHA-03), ce qui garantit la traçabilité.
    /// </summary>
    public int QuantiteStock { get; set; }
    public int SeuilAlerte { get; set; }
    public DateTime DatePeremption { get; set; }
    public bool EstActif { get; set; } = true;                   // un médicament inactif ne peut plus être prescrit

    /// <summary>Vrai si la date de péremption est dépassée.</summary>
    public bool EstPerime() => DatePeremption.Date < DateTime.UtcNow.Date;

    /// <summary>Vrai si le stock est inférieur ou égal au seuil d'alerte (RG-PHA-06).</summary>
    public bool EstEnAlerteStock() => QuantiteStock <= SeuilAlerte;

    /// <summary>Vrai si le médicament n'est pas encore périmé mais le sera dans 3 jours ou moins (RG-PHA-06).</summary>
    public bool EstProchePeremption() =>
        !EstPerime() && DatePeremption.Date <= DateTime.UtcNow.Date.AddDays(JoursAlertePeremption);
}
