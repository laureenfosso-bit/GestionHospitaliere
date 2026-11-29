namespace GestionHospitaliere.Data;

/// <summary>
/// Contrat commun à tous les dépôts, quel que soit le type d'élément stocké.
/// Il permet à BaseDeDonnees de piloter plusieurs dépôts à la fois (opérations multi-fichiers, RG-TRA-08).
/// </summary>
public interface IDepot
{
    /// <summary>Nom du fichier JSON associé (par exemple « patients.json »).</summary>
    string NomFichier { get; }

    /// <summary>Lit le fichier JSON et remplit la liste en mémoire.</summary>
    void Charger();

    /// <summary>Écrit la liste en mémoire dans le fichier JSON, de façon sécurisée (RG-TRA-03).</summary>
    void Sauvegarder();

    /// <summary>Copie sérialisée de l'état actuel de la liste, utilisée comme copie de sécurité.</summary>
    string Instantane();

    /// <summary>Remplace le contenu de la liste par une copie de sécurité (retour arrière en mémoire).</summary>
    void Restaurer(string instantane);
}
