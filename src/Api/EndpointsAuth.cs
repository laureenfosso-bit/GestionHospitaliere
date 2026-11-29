using GestionHospitaliere.Controllers;
using GestionHospitaliere.Models;

namespace GestionHospitaliere.Api;

/// <summary>Endpoints du module 1 : authentification, mot de passe et gestion des comptes.</summary>
// Remarque : les gestionnaires qui n'ont que « http » en paramètre reçoivent aussi un CancellationToken (jamais utilisé).
// Sans cela, ASP.NET Core les prendrait pour de simples RequestDelegate et ignorerait le résultat (IResult) retourné.
public static class EndpointsAuth
{
    public static void Mapper(WebApplication app)
    {
        // ---------------------------------------------------------------
        //  Authentification
        // ---------------------------------------------------------------
        RouteGroupBuilder auth = app.MapGroup("/api/auth");

        // Connexion : les règles RG-AUT-01 à RG-AUT-04 et RG-AUT-13 sont celles du contrôleur.
        auth.MapPost("/connexion", (HttpContext http, ConnexionDemande d) => ApiServeur.Agir(http, u =>
        {
            Utilisateur utilisateur = u.Auth.SeConnecter(d.NomUtilisateur, d.MotDePasse);
            var (jeton, expire) = ApiServeur.Jetons.Emettre(utilisateur.Id);
            return new ConnexionReponse(jeton, expire, CompteDto.De(utilisateur));
        }, authentifie: false));

        // Création de l'administrateur initial : possible uniquement tant qu'aucun compte n'existe.
        auth.MapPost("/premier-administrateur", (HttpContext http, DonneesCompte d) => ApiServeur.Agir(http, u =>
            Results.Created("/api/auth/moi", CompteDto.De(u.Auth.CreerPremierAdministrateur(d))), authentifie: false));

        auth.MapPost("/deconnexion", (HttpContext http, CancellationToken annulation) => ApiServeur.Agir(http, _ =>
        {
            ApiServeur.Jetons.Revoquer(ApiServeur.JetonDe(http));
            return null;
        }));

        auth.MapGet("/moi", (HttpContext http, CancellationToken annulation) => ApiServeur.Agir(http, _ =>
            CompteDto.De(ApiServeur.Bd.Utilisateurs.Obtenir(
                ApiServeur.Jetons.Valider(ApiServeur.JetonDe(http))!.Value, "Utilisateur"))));

        // RG-AUT-12 : changement de mot de passe de l'utilisateur connecté
        auth.MapPut("/mot-de-passe", (HttpContext http, ChangementMotDePasseDemande d) => ApiServeur.Agir(http, u =>
        {
            u.Auth.ChangerMotDePasse(d.Ancien, d.Nouveau);
            return null;
        }));

        // ---------------------------------------------------------------
        //  Gestion des comptes (administrateur uniquement, RG-AUT-06)
        // ---------------------------------------------------------------
        RouteGroupBuilder comptes = app.MapGroup("/api/comptes");

        comptes.MapGet("/", (HttpContext http, CancellationToken annulation) => ApiServeur.Agir(http, u =>
            u.Auth.ListerComptes().Select(CompteDto.De).ToList()));

        comptes.MapPost("/", (HttpContext http, DonneesCompte d) => ApiServeur.Agir(http, u =>
        {
            Utilisateur cree = u.Auth.CreerCompte(d);
            return Results.Created($"/api/comptes/{cree.Id}", CompteDto.De(cree));
        }));

        comptes.MapPut("/{id:guid}", (HttpContext http, Guid id, ModificationCompteDemande d) => ApiServeur.Agir(http, u =>
        {
            u.Auth.ModifierCompte(id, d.Nom, d.Prenom, d.Email, d.Telephone);
            return null;
        }));

        comptes.MapPost("/{id:guid}/desactiver", (HttpContext http, Guid id) => ApiServeur.Agir(http, u =>
        {
            u.Auth.DesactiverCompte(id);
            return null;
        }));

        comptes.MapPut("/{id:guid}/role", (HttpContext http, Guid id, RoleDemande d) => ApiServeur.Agir(http, u =>
        {
            u.Auth.AttribuerRole(id, d.Role, d.Medecin);
            return null;
        }));
    }
}
