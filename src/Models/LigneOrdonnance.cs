namespace GestionHospitaliere.Models;

/// <summary>
/// Un médicament prescrit dans une ordonnance. Dans les fichiers JSON, les lignes
/// sont imbriquées dans le tableau « lignes » de leur ordonnance.
/// </summary>
public class LigneOrdonnance : Entite
{
    public Guid MedicamentId { get; set; }
    public int Quantite { get; set; }                            // strictement positive (RG-CON-09)
    public string Posologie { get; set; } = string.Empty;        // obligatoire, par exemple "1 comprimé 3 fois par jour"
    public int? DureeJours { get; set; }                         // facultative
}
