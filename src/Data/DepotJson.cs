using System.Text;
using System.Text.Json;
using GestionHospitaliere.Exceptions;
using GestionHospitaliere.Models;

namespace GestionHospitaliere.Data;

/// <summary>
/// Dépôt générique : une liste en mémoire (List&lt;T&gt;) sauvegardée dans un fichier JSON.
/// C'est la seule classe, avec BaseDeDonnees, à connaître le format de stockage :
/// les contrôleurs lui demandent des éléments ou de sauvegarder, sans savoir où ni comment.
/// </summary>
public class DepotJson<T> : IDepot where T : Entite
{
    private List<T> _elements = new();
    private readonly string _chemin;

    public string NomFichier { get; }

    public DepotJson(string dossier, string nomFichier)
    {
        NomFichier = nomFichier;
        _chemin = Path.Combine(dossier, nomFichier);
    }

    /// <summary>Contenu actuel du dépôt, en lecture seule. Les modifications passent par Ajouter et Supprimer.</summary>
    public IReadOnlyList<T> Elements => _elements;

    // ------------------------------------------------------------------
    //  Accès aux éléments
    // ------------------------------------------------------------------

    public void Ajouter(T element) => _elements.Add(element);

    public bool Supprimer(T element) => _elements.Remove(element);

    /// <summary>Retourne l'élément ayant cet identifiant, ou null s'il n'existe pas.</summary>
    public T? Trouver(Guid id) => _elements.FirstOrDefault(e => e.Id == id);

    /// <summary>Retourne l'élément ayant cet identifiant, ou lève ElementIntrouvableException.</summary>
    public T Obtenir(Guid id, string libelle) =>
        Trouver(id) ?? throw new ElementIntrouvableException($"{libelle} introuvable.");

    // ------------------------------------------------------------------
    //  Lecture et écriture du fichier JSON
    // ------------------------------------------------------------------

    public void Charger()
    {
        if (!File.Exists(_chemin))
        {
            // Premier lancement : le fichier sera créé à la première sauvegarde.
            _elements = new List<T>();
            return;
        }

        try
        {
            string json = File.ReadAllText(_chemin, Encoding.UTF8);
            _elements = JsonSerializer.Deserialize<List<T>>(json, OptionsJson.Options) ?? new List<T>();
        }
        catch (JsonException ex)
        {
            throw new DonneesCorrompuesException($"Le fichier {NomFichier} est illisible : {ex.Message}", ex);
        }
        catch (IOException ex)
        {
            throw new PersistanceException($"Lecture impossible du fichier {NomFichier}.", ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new PersistanceException($"Accès refusé au fichier {NomFichier}.", ex);
        }
    }

    /// <summary>
    /// Écrit d'abord dans un fichier temporaire, qui remplace ensuite le fichier réel (RG-TRA-03) :
    /// un arrêt en cours d'écriture ne laisse jamais un fichier à moitié écrit.
    /// </summary>
    public void Sauvegarder()
    {
        string temporaire = _chemin + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_chemin)!);
            string json = JsonSerializer.Serialize(_elements, OptionsJson.Options);
            File.WriteAllText(temporaire, json, new UTF8Encoding(false));
            File.Move(temporaire, _chemin, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            try { if (File.Exists(temporaire)) File.Delete(temporaire); } catch { /* nettoyage au mieux */ }
            throw new PersistanceException($"Écriture impossible du fichier {NomFichier}.", ex);
        }
    }

    // ------------------------------------------------------------------
    //  Copies de sécurité (retour arrière, RG-TRA-02 et RG-TRA-08)
    // ------------------------------------------------------------------

    public string Instantane() => JsonSerializer.Serialize(_elements, OptionsJson.Options);

    public void Restaurer(string instantane) =>
        _elements = JsonSerializer.Deserialize<List<T>>(instantane, OptionsJson.Options) ?? new List<T>();
}
