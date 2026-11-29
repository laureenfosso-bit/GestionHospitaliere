using GestionHospitaliere.Data;
using GestionHospitaliere.Exceptions;
using GestionHospitaliere.Models;

namespace GestionHospitaliere.Controllers;

// Session de l'utilisateur connecté. Elle ne mémorise que son identifiant : l'utilisateur est relu
// dans les données à chaque accès, pour ne jamais conserver un objet périmé après un retour arrière
public class Session
{
    private readonly BaseDeDonnees _bd;
    private Guid? _utilisateurId;

    public Session(BaseDeDonnees bd) => _bd = bd;

    public bool EstConnecte => _utilisateurId.HasValue;

    //  Utilisateur connecté (lève AccesRefuseException si aucune session n'est ouverte)
    public Utilisateur Utilisateur =>
        _utilisateurId.HasValue
            ? _bd.Utilisateurs.Obtenir(_utilisateurId.Value, "Utilisateur connecté")
            : throw new AccesRefuseException("Aucune session ouverte.");

    public void Ouvrir(Utilisateur utilisateur) => _utilisateurId = utilisateur.Id;

    public void Fermer() => _utilisateurId = null;

    //  Vérifie que le rôle de l'utilisateur connecté fait partie des rôles autorisés (RG-AUT-05)
    public void ExigerRole(params Role[] rolesAutorises)
    {
        if (!rolesAutorises.Contains(Utilisateur.Role))
            throw new AccesRefuseException();
    }
}
