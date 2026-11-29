using GestionHospitaliere.Controllers;
using GestionHospitaliere.Models;

namespace GestionHospitaliere.Api;

/// <summary>Endpoints des modules 4 et 5 : consultations, ordonnances, médicaments et stock.</summary>
// Remarque : les gestionnaires qui n'ont que « http » en paramètre reçoivent aussi un CancellationToken (jamais utilisé).
// Sans cela, ASP.NET Core les prendrait pour de simples RequestDelegate et ignorerait le résultat (IResult) retourné.
public static class EndpointsConsultationsEtPharmacie
{
    public static void Mapper(WebApplication app)
    {
        // ---------------------------------------------------------------
        //  Consultations (médecin, RG-CON-01 à RG-CON-11)
        // ---------------------------------------------------------------
        RouteGroupBuilder consultations = app.MapGroup("/api/consultations");

        consultations.MapGet("/rendez-vous-du-jour", (HttpContext http, CancellationToken annulation) =>
            ApiServeur.Agir(http, u => u.Consultations.RendezVousDuJour()));

        // GET /api/consultations/mes?enCours=true pour ne lister que les consultations en cours
        consultations.MapGet("/mes", (HttpContext http, bool? enCours) =>
            ApiServeur.Agir(http, u => u.Consultations.MesConsultations(enCours ?? false)));

        consultations.MapPost("/", (HttpContext http, ConsultationDemande d) => ApiServeur.Agir(http, u =>
        {
            Consultation cree = u.Consultations.Demarrer(d.RendezVousId);
            return Results.Created($"/api/consultations/{cree.Id}", cree);
        }));

        consultations.MapPut("/{id:guid}/saisie", (HttpContext http, Guid id, DonneesConsultation d) => ApiServeur.Agir(http, u =>
        {
            u.Consultations.Saisir(id, d);
            return null;
        }));

        consultations.MapPost("/{id:guid}/terminer", (HttpContext http, Guid id) => ApiServeur.Agir(http, u =>
        {
            u.Consultations.Terminer(id);
            return null;
        }));

        // Rédaction d'une ordonnance : chaque ligne est validée comme dans le parcours console (RG-CON-08, RG-CON-09).
        // Une consultation peut produire plusieurs ordonnances ; chaque appel crée une nouvelle ordonnance.
        consultations.MapPost("/{id:guid}/ordonnances", (HttpContext http, Guid id, OrdonnanceDemande d) => ApiServeur.Agir(http, u =>
        {
            var lignes = new List<LigneOrdonnance>();
            foreach (LigneDemande l in d.Lignes ?? new List<LigneDemande>())
                lignes.Add(u.Consultations.ValiderLigne(l.MedicamentId, l.Quantite, l.Posologie, l.DureeJours, lignes));

            Ordonnance cree = u.Consultations.EmettreOrdonnance(id, lignes);
            return Results.Created($"/api/ordonnances/{cree.Id}", Presentateur.Ordonnance(ApiServeur.Bd, cree));
        }));

        // ---------------------------------------------------------------
        //  Ordonnances
        // ---------------------------------------------------------------
        RouteGroupBuilder ordonnances = app.MapGroup("/api/ordonnances");

        // Ordonnances émises par le médecin connecté et non encore délivrées
        ordonnances.MapGet("/mes-emises", (HttpContext http, CancellationToken annulation) => ApiServeur.Agir(http, u => u.Consultations.MesOrdonnancesEmises()));

        // Ordonnances en attente de délivrance (pharmacien)
        ordonnances.MapGet("/a-delivrer", (HttpContext http, CancellationToken annulation) => ApiServeur.Agir(http, u => u.Pharmacie.OrdonnancesEmises()));

        ordonnances.MapGet("/{id:guid}", (HttpContext http, Guid id) => ApiServeur.Agir(http, u => u.Pharmacie.ConsulterOrdonnance(id)));

        ordonnances.MapPost("/{id:guid}/annuler", (HttpContext http, Guid id) => ApiServeur.Agir(http, u =>
        {
            u.Consultations.AnnulerOrdonnance(id);
            return null;
        }));

        // Délivrance en tout ou rien (RG-PHA-07 à RG-PHA-10) ; la réponse contient les éventuelles alertes de stock.
        ordonnances.MapPost("/{id:guid}/delivrer", (HttpContext http, Guid id) => ApiServeur.Agir(http, u =>
            new { delivree = true, alertes = u.Pharmacie.Delivrer(id) }));

        // ---------------------------------------------------------------
        //  Médicaments et stock (pharmacien, RG-PHA-01 à RG-PHA-11)
        // ---------------------------------------------------------------
        RouteGroupBuilder medicaments = app.MapGroup("/api/medicaments");

        medicaments.MapGet("/", (HttpContext http, CancellationToken annulation) => ApiServeur.Agir(http, u => u.Pharmacie.ListerMedicaments()));

        // Médicaments actifs que le médecin peut prescrire
        medicaments.MapGet("/prescriptibles", (HttpContext http, CancellationToken annulation) =>
            ApiServeur.Agir(http, u => u.Consultations.MedicamentsPrescriptibles()));

        medicaments.MapGet("/alertes", (HttpContext http, CancellationToken annulation) => ApiServeur.Agir(http, u => u.Pharmacie.Alertes()));

        medicaments.MapPost("/", (HttpContext http, MedicamentDemande d) => ApiServeur.Agir(http, u =>
        {
            var donnees = new DonneesMedicament(d.Code, d.Nom, d.Forme, d.Dosage, d.SeuilAlerte, d.DatePeremption);
            Medicament cree = u.Pharmacie.AjouterMedicament(donnees, d.StockInitial);
            return Results.Created($"/api/medicaments/{cree.Id}", cree);
        }));

        medicaments.MapPost("/{id:guid}/entree", (HttpContext http, Guid id, EntreeDemande d) => ApiServeur.Agir(http, u =>
        {
            u.Pharmacie.EnregistrerEntree(id, d.Quantite, d.Motif);
            return null;
        }));

        medicaments.MapPost("/{id:guid}/correction", (HttpContext http, Guid id, CorrectionDemande d) => ApiServeur.Agir(http, u =>
        {
            u.Pharmacie.Corriger(id, d.Quantite, d.Motif);
            return null;
        }));

        medicaments.MapPost("/{id:guid}/desactiver", (HttpContext http, Guid id) => ApiServeur.Agir(http, u =>
        {
            u.Pharmacie.Desactiver(id);
            return null;
        }));
    }
}
