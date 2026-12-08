namespace GestionHospitaliere.Views;

// Socle commun des vues : messages standards (succès, erreur, information, alerte) et menus.
// Une vue n'applique aucune règle métier : elle affiche et récupère des saisies
public abstract class VueBase
{
    public void AfficherSucces(string message) => Ecran.Succes(message);
    public void AfficherErreur(string message) => Ecran.Erreur(message);
    public void AfficherInfo(string message) => Ecran.Info(message);
    public void AfficherAlerte(string message) => Ecran.Alerte(message);

    // Affiche un menu et retourne le choix (0 = retour)
    public int ChoisirMenu(string titre, IList<string> options, string libelleRetour = "Retour") =>
        Ecran.Menu(titre, options, libelleRetour);

    public bool Confirmer(string question) => Ecran.Confirmer(question);
    public void Pause() => Ecran.Pause();
}
