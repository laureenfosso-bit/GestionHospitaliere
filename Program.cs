using System.Text;
using GestionHospitaliere.Api;
using GestionHospitaliere.Controllers;
using GestionHospitaliere.Data;
using GestionHospitaliere.Exceptions;
using GestionHospitaliere.Views;

// =====================================================================
//  Point d'entrée de l'application « Système de gestion hospitalière ».
//
//  Architecture MVC : Program ne contient aucune logique métier.
//  Il charge les données, puis confie la main à ApplicationControleur.
//
//  Lancement :
//    dotnet run                 application console (par défaut)
//    dotnet run avec « api »    API REST ASP.NET Core (voir src/Api)
//  Les deux modes partagent le même modèle, les mêmes contrôleurs et les mêmes fichiers JSON.
// =====================================================================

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

// Mode API : « dotnet run api » (l'argument « api » est retiré avant de passer la main à ASP.NET Core).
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
