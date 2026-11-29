using System.Text;
using GestionHospitaliere.Api;
using GestionHospitaliere.Controllers;
using GestionHospitaliere.Data;
using GestionHospitaliere.Exceptions;
using GestionHospitaliere.Views;

//  Point d'entrée de l'application

Console.OutputEncoding = Encoding.UTF8;

// Les fichiers JSON sont stockés dans le dossier src/Data du dépôt.
var baseDeDonnees = new BaseDeDonnees(BaseDeDonnees.TrouverDossierDonnees());

try
{
    // Chargement des huit fichiers JSON et vérification d'intégrité (RG-TRA-04, RG-TRA-07).
    baseDeDonnees.ChargerTout();
}
catch (HopitalException ex)
{
    Ecran.Erreur($"Démarrage impossible : {ex.Message}");
    Ecran.Info($"Vérifiez les fichiers JSON du dossier : {baseDeDonnees.Dossier}");
    return 1;
}

// apis Asp.Net

if (args.Contains("api"))
{
    ApiServeur.Lancer(args.Where(a => a != "api").ToArray(), baseDeDonnees);
    return 0;
}

try
{
    new ApplicationControleur(baseDeDonnees).Demarrer();
}
catch (FinDeSaisieException)
{
    // Flux d'entrée fermé 
}

Ecran.Info("Au revoir.");
return 0;
