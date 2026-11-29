using GestionHospitaliere.Models;

namespace GestionHospitaliere.Controllers;

//  Objets de transfert entre les vues et les contrôleurs
//
//  La vue récupère les saisies de l'utilisateur et les emballe dans ces
//  objets ; le contrôleur les valide (règles de gestion) puis construit
//  les objets du modèle. Ainsi, la vue ne connaît aucune règle métier
//  Les objets « Affichage » font le chemin inverse : le contrôleur y
//  prépare des données déjà assemblées (noms, libellés) pour la vue

// Saisie du profil médecin lors de la création d'un compte de rôle Médecin (RG-AUT-09)
public record DonneesMedecin(string Specialite, string Matricule, TimeSpan HeureDebut, TimeSpan HeureFin, int DureeCreneauMinutes);

// Saisie d'un nouveau compte utilisateur
public record DonneesCompte(string NomUtilisateur, string MotDePasse, Role Role, string Nom, string Prenom,
                            string Email, string Telephone, DonneesMedecin? Medecin);

// Saisie des informations d'un patient
public record DonneesPatient(string Nom, string Prenom, DateTime DateNaissance, Sexe Sexe, string Telephone,
                             string? Adresse, GroupeSanguin GroupeSanguin, List<string> Allergies,
                             string? PersonneAPrevenirNom, string? PersonneAPrevenirTelephone);

// Saisie médicale d'une consultation
public record DonneesConsultation(string? Symptomes, string? Diagnostic, string? Notes,
                                  double? Poids, double? Temperature, string? Tension);

// Saisie d'un nouveau médicament
public record DonneesMedicament(string Code, string Nom, string Forme, string Dosage, int SeuilAlerte, DateTime DatePeremption);

/// <summary>Rendez-vous accompagné des noms du patient et du médecin, prêt à être affiché.</summary>
public record RendezVousAffichage(RendezVous Rdv, string Patient, string Medecin);

// Ligne d'ordonnance avec le nom du médicament
public record LigneAffichage(string Medicament, int Quantite, string Posologie, int? DureeJours);

// Ordonnance avec le patient, le médecin et le détail de ses lignes
public record OrdonnanceAffichage(Ordonnance Ordonnance, string Patient, string Medecin, List<LigneAffichage> Lignes);

// Une consultation du dossier médical avec son rendez-vous, son médecin et ses ordonnances
public record EntreeDossier(Consultation Consultation, RendezVous Rdv, string Medecin, List<OrdonnanceAffichage> Ordonnances);

// Alerte de la pharmacie sur un médicament (RG-PHA-06)
public record AlerteStock(Medicament Medicament, bool StockFaible, bool Perime, bool PeremptionProche);

// Consultation accompagnée du nom du patient, pour les listes de choix
public record ConsultationAffichage(Consultation Consultation, RendezVous Rdv, string Patient);

// Médecin accompagné de son nom complet et de sa spécialité, pour les listes de choix
public record MedecinAffichage(Medecin Medecin, string Nom, string Specialite);
