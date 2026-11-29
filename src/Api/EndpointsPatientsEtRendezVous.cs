using GestionHospitaliere.Controllers;

namespace GestionHospitaliere.Api;

/// <summary>Endpoints des modules 2 et 3 : patients et rendez-vous.</summary>
// Remarque : les gestionnaires qui n'ont que « http » en paramètre reçoivent aussi un CancellationToken (jamais utilisé).
// Sans cela, ASP.NET Core les prendrait pour de simples RequestDelegate et ignorerait le résultat (IResult) retourné.
public static class EndpointsPatientsEtRendezVous
{
    public static void Mapper(WebApplication app)
    {
        // ---------------------------------------------------------------
        //  Patients (RG-PAT-01 à RG-PAT-08)
        // ---------------------------------------------------------------
        RouteGroupBuilder patients = app.MapGroup("/api/patients");

        // Recherche par nom, prénom, numéro de dossier ou téléphone : GET /api/patients?q=ndongo
        patients.MapGet("/", (HttpContext http, string? q) => ApiServeur.Agir(http, u => u.Patients.Rechercher(q)));

        patients.MapPost("/", (HttpContext http, DonneesPatient d) => ApiServeur.Agir(http, u =>
        {
            var cree = u.Patients.Enregistrer(d);
            return Results.Created($"/api/patients/{cree.Id}", cree);
        }));

        patients.MapGet("/{id:guid}", (HttpContext http, Guid id) => ApiServeur.Agir(http, u => u.Patients.ObtenirFiche(id)));

        patients.MapPut("/{id:guid}", (HttpContext http, Guid id, DonneesPatient d) => ApiServeur.Agir(http, u =>
        {
            u.Patients.Modifier(id, d);
            return null;
        }));

        patients.MapPost("/{id:guid}/archiver", (HttpContext http, Guid id) => ApiServeur.Agir(http, u =>
        {
            u.Patients.Archiver(id);
            return null;
        }));

        patients.MapDelete("/{id:guid}", (HttpContext http, Guid id) => ApiServeur.Agir(http, u =>
        {
            u.Patients.Supprimer(id);
            return null;
        }));

        // Dossier médical : réservé au médecin (RG-CON-07)
        patients.MapGet("/{id:guid}/dossier-medical", (HttpContext http, Guid id) =>
            ApiServeur.Agir(http, u => u.Consultations.DossierMedical(id)));

        // ---------------------------------------------------------------
        //  Médecins et rendez-vous (RG-RDV-01 à RG-RDV-11)
        // ---------------------------------------------------------------
        app.MapGet("/api/medecins", (HttpContext http, CancellationToken annulation) => ApiServeur.Agir(http, u => u.RendezVous.ListerMedecinsActifs()));

        app.MapGet("/api/medecins/{id:guid}/planning", (HttpContext http, Guid id) =>
            ApiServeur.Agir(http, u => u.RendezVous.PlanningMedecin(id)));

        RouteGroupBuilder rdv = app.MapGroup("/api/rendez-vous");

        // Rendez-vous du médecin connecté
        rdv.MapGet("/mes", (HttpContext http, CancellationToken annulation) => ApiServeur.Agir(http, u => u.RendezVous.MesRendezVous()));

        // La date et l'heure sont au format ISO 8601 (par exemple 2026-12-01T09:00:00Z, ou avec décalage horaire)
        rdv.MapPost("/", (HttpContext http, RendezVousDemande d) => ApiServeur.Agir(http, u =>
        {
            var cree = u.RendezVous.Prendre(d.PatientId, d.MedecinId, d.DateHeureDebut, d.Motif);
            return Results.Created($"/api/rendez-vous/{cree.Id}", cree);
        }));

        rdv.MapPost("/{id:guid}/reporter", (HttpContext http, Guid id, ReportDemande d) => ApiServeur.Agir(http, u =>
        {
            u.RendezVous.Reporter(id, d.NouvelleDateHeure);
            return null;
        }));

        rdv.MapPost("/{id:guid}/annuler", (HttpContext http, Guid id, AnnulationDemande d) => ApiServeur.Agir(http, u =>
        {
            u.RendezVous.Annuler(id, d.Motif);
            return null;
        }));

        rdv.MapPost("/{id:guid}/honorer", (HttpContext http, Guid id) => ApiServeur.Agir(http, u =>
        {
            u.RendezVous.MarquerHonore(id);
            return null;
        }));
    }
}
