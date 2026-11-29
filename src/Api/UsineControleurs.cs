using GestionHospitaliere.Controllers;
using GestionHospitaliere.Data;
using GestionHospitaliere.Views;

namespace GestionHospitaliere.Api;

/// <summary>
/// Assemble, pour une requête, les mêmes contrôleurs que l'application console, autour de la session de
/// l'utilisateur authentifié. L'API réutilise ainsi à l'identique toutes les règles de gestion
/// (RG-xxx), les contrôles de rôle et la gestion des exceptions : aucune règle n'est dupliquée.
/// Les vues sont créées mais jamais utilisées en mode API.
/// </summary>
public class UsineControleurs
{
    public AuthControleur Auth { get; }
    public PatientControleur Patients { get; }
    public RendezVousControleur RendezVous { get; }
    public ConsultationControleur Consultations { get; }
    public PharmacieControleur Pharmacie { get; }

    public UsineControleurs(BaseDeDonnees bd, Session session)
    {
        Auth = new AuthControleur(bd, session, new ConnexionVue(), new CompteVue());
        Patients = new PatientControleur(bd, session, new PatientVue());
        RendezVous = new RendezVousControleur(bd, session, new RendezVousVue(), Patients);
        Consultations = new ConsultationControleur(bd, session, new ConsultationVue(), Patients);
        Pharmacie = new PharmacieControleur(bd, session, new PharmacieVue());
    }
}
