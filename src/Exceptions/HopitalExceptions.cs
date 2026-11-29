namespace GestionHospitaliere.Exceptions;

// =====================================================================
//  Catalogue des exceptions du projet.
//
//  Toutes héritent de HopitalException : un seul « catch » générique dans
//  les contrôleurs suffit pour afficher le message à l'utilisateur sans
//  jamais interrompre le programme (règle RG-TRA-05).
//  Le message de chaque exception est destiné à l'utilisateur final.
// =====================================================================

/// <summary>Classe de base abstraite de toutes les exceptions métier du projet.</summary>
public abstract class HopitalException : Exception
{
    protected HopitalException(string message) : base(message) { }
    protected HopitalException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>Donnée invalide : champ obligatoire vide, format incorrect, valeur hors limites.</summary>
public class ValidationException : HopitalException
{
    public ValidationException(string message) : base(message) { }
}

/// <summary>Violation d'une contrainte d'unicité (nom d'utilisateur, email, matricule, doublon de patient...).</summary>
public class DoublonException : HopitalException
{
    public DoublonException(string message) : base(message) { }
}

/// <summary>Référence vers un élément inexistant, archivé ou inactif.</summary>
public class ElementIntrouvableException : HopitalException
{
    public ElementIntrouvableException(string message) : base(message) { }
}

/// <summary>Opération contraire à une règle métier (par exemple archiver un patient qui a un rendez-vous planifié).</summary>
public class OperationInterditeException : HopitalException
{
    public OperationInterditeException(string message) : base(message) { }
}

/// <summary>Le rôle de l'utilisateur connecté ne permet pas l'action demandée (RG-AUT-05).</summary>
public class AccesRefuseException : HopitalException
{
    public AccesRefuseException(string message = "Accès refusé : votre rôle ne vous permet pas cette action.")
        : base(message) { }
}

/// <summary>Nom d'utilisateur ou mot de passe incorrect (message volontairement identique dans les deux cas, RG-AUT-02).</summary>
public class IdentifiantsInvalidesException : HopitalException
{
    public IdentifiantsInvalidesException(string message = "Identifiants incorrects.") : base(message) { }
}

/// <summary>Tentative de connexion sur un compte désactivé (RG-AUT-03).</summary>
public class CompteDesactiveException : HopitalException
{
    public CompteDesactiveException(string message = "Ce compte est désactivé.") : base(message) { }
}

/// <summary>Compte verrouillé après cinq échecs de connexion consécutifs (RG-AUT-13).</summary>
public class CompteVerrouilleException : HopitalException
{
    public CompteVerrouilleException(string message) : base(message) { }
}

/// <summary>Créneau hors de la plage de travail du médecin ou en chevauchement (RG-RDV-04 à RG-RDV-06).</summary>
public class CreneauIndisponibleException : HopitalException
{
    public CreneauIndisponibleException(string message) : base(message) { }
}

/// <summary>Changement de statut non autorisé (RG-RDV-07).</summary>
public class TransitionStatutInvalideException : HopitalException
{
    public TransitionStatutInvalideException(string message) : base(message) { }
}

/// <summary>Quantité demandée supérieure au stock disponible (RG-PHA-05, RG-PHA-08).</summary>
public class StockInsuffisantException : HopitalException
{
    public StockInsuffisantException(string message) : base(message) { }
}

/// <summary>Tentative de délivrer un médicament périmé (RG-PHA-09).</summary>
public class MedicamentPerimeException : HopitalException
{
    public MedicamentPerimeException(string message) : base(message) { }
}

/// <summary>Ordonnance déjà délivrée ou annulée (RG-PHA-07).</summary>
public class OrdonnanceDejaDelivreeException : HopitalException
{
    public OrdonnanceDejaDelivreeException(string message = "Cette ordonnance est déjà délivrée ou annulée.")
        : base(message) { }
}

/// <summary>Échec de lecture ou d'écriture d'un fichier JSON (RG-TRA-02).</summary>
public class PersistanceException : HopitalException
{
    public PersistanceException(string message, Exception innerException) : base(message, innerException) { }
    public PersistanceException(string message) : base(message) { }
}

/// <summary>Fichier JSON illisible ou incohérent, détecté au démarrage (RG-TRA-04, RG-TRA-07).</summary>
public class DonneesCorrompuesException : HopitalException
{
    public DonneesCorrompuesException(string message) : base(message) { }
    public DonneesCorrompuesException(string message, Exception innerException) : base(message, innerException) { }
}
