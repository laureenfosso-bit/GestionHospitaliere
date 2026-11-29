using GestionHospitaliere.Data;
using GestionHospitaliere.Exceptions;
using GestionHospitaliere.Views;

namespace GestionHospitaliere.Controllers;

/// <summary>
/// Socle commun des contrôleurs : accès aux données, à la session et à la vue du module,
/// et exécution protégée des actions (RG-TRA-05).
/// </summary>
public abstract class ControleurBase<TVue> where TVue : VueBase
{
    protected readonly BaseDeDonnees Bd;
    protected readonly Session Session;
    protected readonly TVue Vue;

    protected ControleurBase(BaseDeDonnees bd, Session session, TVue vue)
    {
        Bd = bd;
        Session = session;
        Vue = vue;
    }

    /// <summary>
    /// Exécute une action de menu en interceptant toutes les exceptions : la vue affiche un message
    /// clair et le programme continue, il ne plante jamais (RG-TRA-05).
    /// </summary>
    protected void Executer(Action action)
    {
        try
        {
            action();
        }
        catch (HopitalException ex)
        {
            Vue.AfficherErreur(ex.Message);
        }
        catch (OperationCanceledException)
        {
            Vue.AfficherInfo("Opération annulée.");
        }
        catch (Exception ex) when (ex is not FinDeSaisieException)
        {
            // Filet de sécurité : une erreur imprévue ne doit pas arrêter l'application.
            Vue.AfficherErreur($"Erreur inattendue : {ex.Message}");
        }
    }
}
