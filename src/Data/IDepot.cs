namespace GestionHospitaliere.Data;

// Contrat commun à tous les dépôts, quel que soit le type d'élément stocké.
// Il permet à BaseDeDonnees de piloter plusieurs dépôts à la fois (opérations multi-fichiers, RG-TRA-08)
public interface IDepot
{
    // Nom du fichier JSON associé (par exemple « patients.json »)
    string NomFichier { get; }

    // Lit le fichier JSON et remplit la liste en mémoire
    void Charger();

    // Écrit la liste en mémoire dans le fichier JSON, de façon sécurisée (RG-TRA-03)
    void Sauvegarder();

    // Copie sérialisée de l'état actuel de la liste, utilisée comme copie de sécurité
    string Instantane();

    // Remplace le contenu de la liste par une copie de sécurité (retour arrière en mémoire)
    void Restaurer(string instantane);
}
