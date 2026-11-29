using System.Globalization;
using System.Text;

namespace GestionHospitaliere.Views;

/// <summary>
/// Levée quand la saisie est terminée (fin du flux d'entrée, par exemple Ctrl+D).
/// Ce n'est pas une erreur métier : Program l'intercepte pour quitter proprement.
/// </summary>
public class FinDeSaisieException : Exception
{
    public FinDeSaisieException() : base("Fin de la saisie.") { }
}

/// <summary>
/// Boîte à outils de la console : affichage coloré, saisies sécurisées (entiers, dates, heures,
/// mot de passe masqué), menus numérotés. Les vues s'appuient dessus et ne parlent jamais
/// directement à Console. Elle ne contient aucune règle métier : elle ne fait que lire et afficher.
/// </summary>
public static class Ecran
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("fr-FR");

    // ------------------------------------------------------------------
    //  Affichage
    // ------------------------------------------------------------------

    public static void Titre(string texte)
    {
        Console.WriteLine();
        Colorer(ConsoleColor.Cyan, $"==== {texte} ====");
    }

    public static void SousTitre(string texte) => Colorer(ConsoleColor.DarkCyan, $"-- {texte} --");
    public static void Ligne(string texte = "") => Console.WriteLine(texte);
    public static void Info(string texte) => Colorer(ConsoleColor.Gray, texte);
    public static void Succes(string texte) => Colorer(ConsoleColor.Green, "[OK] " + texte);
    public static void Erreur(string texte) => Colorer(ConsoleColor.Red, "[Erreur] " + texte);
    public static void Alerte(string texte) => Colorer(ConsoleColor.Yellow, "[Alerte] " + texte);

    private static void Colorer(ConsoleColor couleur, string texte)
    {
        Console.ForegroundColor = couleur;
        Console.WriteLine(texte);
        Console.ResetColor();
    }

    /// <summary>Formate une date UTC en date locale (jj/mm/aaaa).</summary>
    public static string Date(DateTime utc) => utc.ToLocalTime().ToString("dd/MM/yyyy", Culture);

    /// <summary>Formate une date UTC en date et heure locales (jj/mm/aaaa hh:mm).</summary>
    public static string DateHeure(DateTime utc) => utc.ToLocalTime().ToString("dd/MM/yyyy HH:mm", Culture);

    // ------------------------------------------------------------------
    //  Saisies
    // ------------------------------------------------------------------

    /// <summary>Lit une ligne ; lève FinDeSaisieException si le flux d'entrée est terminé.</summary>
    public static string Lire()
    {
        string? ligne = Console.ReadLine();
        if (ligne == null) throw new FinDeSaisieException();
        return ligne.Trim();
    }

    /// <summary>Lit un texte, éventuellement vide (la validation est faite par le contrôleur).</summary>
    public static string LireTexte(string libelle)
    {
        Console.Write($"{libelle} : ");
        return Lire();
    }

    /// <summary>Lit un texte facultatif : retourne null si la saisie est vide.</summary>
    public static string? LireTexteFacultatif(string libelle)
    {
        Console.Write($"{libelle} (facultatif) : ");
        string saisie = Lire();
        return saisie.Length == 0 ? null : saisie;
    }

    /// <summary>Lit un entier, en redemandant tant que la saisie n'est pas un nombre.</summary>
    public static int LireEntier(string libelle)
    {
        while (true)
        {
            Console.Write($"{libelle} : ");
            if (int.TryParse(Lire(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int valeur)) return valeur;
            Erreur("Saisissez un nombre entier.");
        }
    }

    /// <summary>Lit un entier facultatif (vide = null), en redemandant si la saisie n'est pas un nombre.</summary>
    public static int? LireEntierFacultatif(string libelle)
    {
        while (true)
        {
            Console.Write($"{libelle} (facultatif) : ");
            string saisie = Lire();
            if (saisie.Length == 0) return null;
            if (int.TryParse(saisie, NumberStyles.Integer, CultureInfo.InvariantCulture, out int valeur)) return valeur;
            Erreur("Saisissez un nombre entier ou laissez vide.");
        }
    }

    /// <summary>Lit un nombre décimal facultatif (virgule ou point acceptés).</summary>
    public static double? LireDecimalFacultatif(string libelle)
    {
        while (true)
        {
            Console.Write($"{libelle} (facultatif) : ");
            string saisie = Lire().Replace(',', '.');
            if (saisie.Length == 0) return null;
            if (double.TryParse(saisie, NumberStyles.Float, CultureInfo.InvariantCulture, out double valeur)) return valeur;
            Erreur("Saisissez un nombre ou laissez vide.");
        }
    }

    /// <summary>Lit une date au format jj/mm/aaaa (date locale, heure non précisée).</summary>
    public static DateTime LireDate(string libelle)
    {
        while (true)
        {
            Console.Write($"{libelle} (jj/mm/aaaa) : ");
            if (DateTime.TryParseExact(Lire(), "dd/MM/yyyy", Culture, DateTimeStyles.None, out DateTime date)) return date;
            Erreur("Date invalide, utilisez le format jj/mm/aaaa.");
        }
    }

    /// <summary>Lit une date facultative au format jj/mm/aaaa (vide = null).</summary>
    public static DateTime? LireDateFacultative(string libelle)
    {
        while (true)
        {
            Console.Write($"{libelle} (jj/mm/aaaa, vide pour conserver) : ");
            string saisie = Lire();
            if (saisie.Length == 0) return null;
            if (DateTime.TryParseExact(saisie, "dd/MM/yyyy", Culture, DateTimeStyles.None, out DateTime date)) return date;
            Erreur("Date invalide, utilisez le format jj/mm/aaaa.");
        }
    }

    /// <summary>Lit une date et une heure au format jj/mm/aaaa hh:mm (heure locale).</summary>
    public static DateTime LireDateHeure(string libelle)
    {
        while (true)
        {
            Console.Write($"{libelle} (jj/mm/aaaa hh:mm) : ");
            if (DateTime.TryParseExact(Lire(), "dd/MM/yyyy HH:mm", Culture, DateTimeStyles.None, out DateTime date)) return date;
            Erreur("Date et heure invalides, utilisez le format jj/mm/aaaa hh:mm.");
        }
    }

    /// <summary>Lit une heure au format hh:mm.</summary>
    public static TimeSpan LireHeure(string libelle)
    {
        while (true)
        {
            Console.Write($"{libelle} (hh:mm) : ");
            if (TimeSpan.TryParseExact(Lire(), @"hh\:mm", Culture, out TimeSpan heure)) return heure;
            Erreur("Heure invalide, utilisez le format hh:mm.");
        }
    }

    /// <summary>Lit un mot de passe en masquant les caractères tapés (lecture normale si l'entrée est redirigée).</summary>
    public static string LireMotDePasse(string libelle)
    {
        Console.Write($"{libelle} : ");
        if (Console.IsInputRedirected) return Lire();

        var saisie = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo touche = Console.ReadKey(intercept: true);
            if (touche.Key == ConsoleKey.Enter) { Console.WriteLine(); return saisie.ToString(); }
            if (touche.Key == ConsoleKey.Backspace) { if (saisie.Length > 0) saisie.Length--; }
            else if (!char.IsControl(touche.KeyChar)) saisie.Append(touche.KeyChar);
        }
    }

    /// <summary>Pose une question fermée (o/n).</summary>
    public static bool Confirmer(string question)
    {
        while (true)
        {
            Console.Write($"{question} (o/n) : ");
            string reponse = Lire().ToLowerInvariant();
            if (reponse is "o" or "oui") return true;
            if (reponse is "n" or "non") return false;
            Erreur("Répondez par o ou n.");
        }
    }

    // ------------------------------------------------------------------
    //  Menus et choix
    // ------------------------------------------------------------------

    /// <summary>
    /// Affiche un menu numéroté et retourne le choix (de 1 à n), ou 0 pour le dernier choix « Retour ».
    /// </summary>
    public static int Menu(string titre, IList<string> options, string libelleRetour)
    {
        Titre(titre);
        for (int i = 0; i < options.Count; i++) Console.WriteLine($"  {i + 1}. {options[i]}");
        Console.WriteLine($"  0. {libelleRetour}");

        while (true)
        {
            Console.Write("Votre choix : ");
            if (int.TryParse(Lire(), out int choix) && choix >= 0 && choix <= options.Count) return choix;
            Erreur("Choix invalide.");
        }
    }

    /// <summary>Affiche une liste numérotée et retourne l'élément choisi, ou null si l'utilisateur annule (0).</summary>
    public static T? ChoisirDansListe<T>(string libelle, IList<T> elements, Func<T, string> formater) where T : class
    {
        if (elements.Count == 0)
        {
            Info("Aucun élément à choisir.");
            return null;
        }

        SousTitre(libelle);
        for (int i = 0; i < elements.Count; i++) Console.WriteLine($"  {i + 1}. {formater(elements[i])}");
        Console.WriteLine("  0. Annuler");

        while (true)
        {
            Console.Write("Votre choix : ");
            if (int.TryParse(Lire(), out int choix) && choix >= 0 && choix <= elements.Count)
                return choix == 0 ? null : elements[choix - 1];
            Erreur("Choix invalide.");
        }
    }

    /// <summary>Affiche les valeurs d'une énumération et retourne celle choisie, ou null si l'utilisateur renonce (0).</summary>
    public static T? ChoisirEnum<T>(string titre, string libelleRetour, Func<T, string>? formater = null) where T : struct, Enum
    {
        T[] valeurs = Enum.GetValues<T>();
        formater ??= v => v.ToString();
        int choix = Menu(titre, valeurs.Select(formater).ToList(), libelleRetour);
        return choix == 0 ? null : valeurs[choix - 1];
    }

    /// <summary>Marque une pause avant de revenir au menu.</summary>
    public static void Pause()
    {
        Console.Write("\n(Entrée pour continuer) ");
        Lire();
    }
}
