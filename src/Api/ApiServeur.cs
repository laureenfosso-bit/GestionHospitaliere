using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using GestionHospitaliere.Controllers;
using GestionHospitaliere.Data;
using GestionHospitaliere.Exceptions;
using GestionHospitaliere.Models;
using Microsoft.OpenApi.Models;

namespace GestionHospitaliere.Api;

/// <summary>
/// API REST ASP.NET Core (minimal APIs) du système de gestion hospitalière.
/// </summary>
public static class ApiServeur
{
    private static readonly SemaphoreSlim Verrou = new(1, 1);
    internal static BaseDeDonnees Bd = null!;
    internal static readonly JetonsApi Jetons = new();

    /// <summary>Erreur d'authentification de l'API : réponse 401.</summary>
    private sealed class NonAuthentifieException : Exception
    {
        public NonAuthentifieException(string message) : base(message) { }
    }

    public static void Lancer(string[] args, BaseDeDonnees bd)
    {
        Bd = bd;

        var builder = WebApplication.CreateBuilder(args);

        // Configuration JSON
        builder.Services.ConfigureHttpJsonOptions(o =>
        {
            o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
            o.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
        });

        // Configuration Swagger
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Gestion Hospitalière API",
                Version = "v1",
                Description = "API REST du système de gestion hospitalière."
            });

            // Authentification Bearer
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Entrer le jeton obtenu via POST /api/auth/connexion."
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

        // Adresse par défaut
        if (builder.Configuration["urls"] == null)
            builder.WebHost.UseUrls("http://localhost:5080");

        WebApplication app = builder.Build();

        // Activation Swagger
        app.UseSwagger();
        app.UseSwaggerUI();

        // Endpoint d'accueil
        app.MapGet("/api", () => Results.Ok(new
        {
            application = "Système de gestion hospitalière demarrer avec succes sur le port 5000"
        }));

        // Enregistrement des endpoints
        EndpointsAuth.Mapper(app);
        EndpointsPatientsEtRendezVous.Mapper(app);
        EndpointsConsultationsEtPharmacie.Mapper(app);

        app.Run();
    }

    // ------------------------------------------------------------------
    // Exécution d'une requête
    // ------------------------------------------------------------------

    internal static async Task<IResult> Agir(
        HttpContext http,
        Func<UsineControleurs, object?> action,
        bool authentifie = true)
    {
        await Verrou.WaitAsync();

        try
        {
            var session = new Session(Bd);

            if (authentifie)
                session.Ouvrir(Authentifier(http));

            object? resultat = action(new UsineControleurs(Bd, session));

            return resultat switch
            {
                null => Results.NoContent(),
                IResult direct => direct,
                _ => Results.Ok(resultat)
            };
        }
        catch (NonAuthentifieException ex)
        {
            return Erreur(StatusCodes.Status401Unauthorized, "NonAuthentifie", ex.Message);
        }
        catch (HopitalException ex)
        {
            return Erreur(CodeHttp(ex), ex.GetType().Name, ex.Message);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[API] Erreur interne : {ex}");

            return Erreur(
                StatusCodes.Status500InternalServerError,
                "ErreurInterne",
                "Une erreur interne est survenue.");
        }
        finally
        {
            Verrou.Release();
        }
    }

    /// <summary>Authentifie l'utilisateur via le jeton Bearer.</summary>
    private static Utilisateur Authentifier(HttpContext http)
    {
        Guid? id = Jetons.Valider(JetonDe(http));

        Utilisateur? utilisateur = id == null
            ? null
            : Bd.Utilisateurs.Trouver(id.Value);

        if (utilisateur == null || !utilisateur.EstActif)
            throw new NonAuthentifieException(
                "Authentification requise : jeton absent, invalide ou expiré.");

        return utilisateur;
    }

    internal static string? JetonDe(HttpContext http)
    {
        string? en = http.Request.Headers.Authorization.ToString();

        const string prefixe = "Bearer ";

        return !string.IsNullOrEmpty(en)
            && en.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase)
                ? en[prefixe.Length..].Trim()
                : null;
    }

    private static IResult Erreur(int statut, string type, string message) =>
        Results.Json(new { erreur = type, message, statut }, statusCode: statut);

    /// <summary>Correspondance entre les exceptions et les codes HTTP.</summary>
    private static int CodeHttp(HopitalException ex) => ex switch
    {
        ValidationException => StatusCodes.Status400BadRequest,
        IdentifiantsInvalidesException => StatusCodes.Status401Unauthorized,
        AccesRefuseException => StatusCodes.Status403Forbidden,
        CompteDesactiveException => StatusCodes.Status403Forbidden,
        ElementIntrouvableException => StatusCodes.Status404NotFound,
        CompteVerrouilleException => StatusCodes.Status423Locked,
        DoublonException => StatusCodes.Status409Conflict,
        OperationInterditeException => StatusCodes.Status409Conflict,
        CreneauIndisponibleException => StatusCodes.Status409Conflict,
        TransitionStatutInvalideException => StatusCodes.Status409Conflict,
        StockInsuffisantException => StatusCodes.Status409Conflict,
        MedicamentPerimeException => StatusCodes.Status409Conflict,
        OrdonnanceDejaDelivreeException => StatusCodes.Status409Conflict,
        PersistanceException => StatusCodes.Status500InternalServerError,
        DonneesCorrompuesException => StatusCodes.Status500InternalServerError,
        _ => StatusCodes.Status400BadRequest
    };
}