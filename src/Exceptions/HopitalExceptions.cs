namespace GestionHospitaliere.Exceptions;

//  Catalogue des exceptions du projet.
//
//  Toutes héritent de HopitalException : un seul « catch » générique dans
//  les contrôleurs suffit pour afficher le message à l'utilisateur sans
//  jamais interrompre le programme (règle RG-TRA-05).
//  Le message de chaque exception est destiné à l'utilisateur final

// Classe de base abstraite de toutes les exceptions métier du projet
public abstract class HopitalException : Exception
{
    protected HopitalException(string message) : base(message) { }
    protected HopitalException(string message, Exception innerException) : base(message, innerException) { }
}

// Donnée invalide : champ obligatoire vide, format incorrect, valeur hors limites
public class ValidationException : HopitalException
{
    public ValidationException(string message) : base(message) { }
}

// Violation d'une contrainte d'unicité (nom d'utilisateur, email, matricule, doublon de patient...)
public class DoublonException : HopitalException
{
    public DoublonException(string message) : base(message) { }
}

// Référence vers un élément inexistant, archivé ou inactif
public class ElementIntrouvableException : HopitalException
{
    public ElementIntrouvableException(string message) : base(message) { }
}

// Opération contraire à une règle métier (par exemple archiver un patient qui a un rendez-vous planifié)
public class OperationInterditeException : HopitalException
{
    public OperationInterditeException(string message) : base(message) { }
}

// Le rôle de l'utilisateur connecté ne permet pas l'action demandée (RG-AUT-05)
public class AccesRefuseException : HopitalException
{
    public AccesRefuseException(string message = "Accès refusé : votre rôle ne vous permet pas cette action.")
        : base(message) { }
}

// Nom d'utilisateur ou mot de passe incorrect (message volontairement identique dans les deux cas, RG-AUT-02)
public class IdentifiantsInvalidesException : HopitalException
{
    public IdentifiantsInvalidesException(string message = "Identifiants incorrects.") : base(message) { }
}

// Tentative de connexion sur un compte désactivé (RG-AUT-03)
public class CompteDesactiveException : HopitalException
{
    public CompteDesactiveException(string message = "Ce compte est désactivé.") : base(message) { }
}

// Compte verrouillé après cinq échecs de connexion consécutifs (RG-AUT-13)
public class CompteVerrouilleException : HopitalException
{
    public CompteVerrouilleException(string message) : base(message) { }
}

// Créneau hors de la plage de travail du médecin ou en chevauchement (RG-RDV-04 à RG-RDV-06)
public class CreneauIndisponibleException : HopitalException
{
    public CreneauIndisponibleException(string message) : base(message) { }
}

// Changement de statut non autorisé (RG-RDV-07)
public class TransitionStatutInvalideException : HopitalException
{
    public TransitionStatutInvalideException(string message) : base(message) { }
}

// Quantité demandée supérieure au stock disponible (RG-PHA-05, RG-PHA-08)
public class StockInsuffisantException : HopitalException
{
    public StockInsuffisantException(string message) : base(message) { }
}

// Tentative de délivrer un médicament périmé (RG-PHA-09)
public class MedicamentPerimeException : HopitalException
{
    public MedicamentPerimeException(string message) : base(message) { }
}

// <summary>Ordonnance déjà délivrée ou annulée (RG-PHA-07).</summary>
public class OrdonnanceDejaDelivreeException : HopitalException
{
    public OrdonnanceDejaDelivreeException(string message = "Cette ordonnance est déjà délivrée ou annulée.")
        : base(message) { }
}

// Échec de lecture ou d'écriture d'un fichier JSON (RG-TRA-02)
public class PersistanceException : HopitalException
{
    public PersistanceException(string message, Exception innerException) : base(message, innerException) { }
    public PersistanceException(string message) : base(message) { }
}

// Fichier JSON illisible ou incohérent, détecté au démarrage (RG-TRA-04, RG-TRA-07)
public class DonneesCorrompuesException : HopitalException
{
    public DonneesCorrompuesException(string message) : base(message) { }
    public DonneesCorrompuesException(string message, Exception innerException) : base(message, innerException) { }
}
