# Système de gestion hospitalière

Application console en **C#** qui informatise les opérations courantes d'un établissement de santé : accès des utilisateurs, patients, rendez-vous, consultations avec dossier médical, et pharmacie.

Projet de développement C# réalisé en groupe, sous l'encadrement de **Monsieur FONKOUA TATANG Noel Kevin** (IUC / 3IAC).

> **Statut** : la phase de conception est documentée dans le dossier [`docs/`](docs/) (cahier des charges, diagrammes UML, rapport de présentation). L'implémentation suit l'architecture décrite dans ce document.

---

## Table des matières

1. [Contexte et objectifs](#1-contexte-et-objectifs)
2. [Périmètre](#2-périmètre)
3. [Acteurs et droits](#3-acteurs-et-droits)
4. [Fonctionnalités par module](#4-fonctionnalités-par-module)
5. [Architecture MVC](#5-architecture-mvc)
6. [Structure du dépôt](#6-structure-du-dépôt)
7. [Modèle de données](#7-modèle-de-données)
8. [Persistance dans des fichiers JSON](#8-persistance-dans-des-fichiers-json)
9. [Règles de gestion essentielles](#9-règles-de-gestion-essentielles)
10. [Gestion des exceptions](#10-gestion-des-exceptions)
11. [Diagrammes UML](#11-diagrammes-uml)
12. [Installation et exécution](#12-installation-et-exécution)
13. [Documentation du projet](#13-documentation-du-projet)
14. [Livrables et délais](#14-livrables-et-délais)
15. [Perspectives](#15-perspectives)
16. [Équipe](#16-équipe)

---

## 1. Contexte et objectifs

La gestion d'un hôpital repose sur la circulation fiable d'informations très variées : identité des patients, rendez-vous des médecins, comptes rendus de consultation, ordonnances, stock de médicaments. Gérées sur papier ou de façon dispersée, ces informations se perdent ou se contredisent : un même créneau attribué deux fois, un dossier introuvable, un médicament absent au moment de la délivrance.

Ce projet vise à concevoir et développer une application capable de :

- contrôler l'accès des utilisateurs selon leur rôle ;
- enregistrer et retrouver les patients ;
- organiser les rendez-vous en évitant les conflits d'horaires ;
- suivre les consultations et conserver le dossier médical ;
- gérer le stock de médicaments et la délivrance des ordonnances.

C'est aussi l'occasion de mettre en pratique la modélisation **UML**, l'architecture **MVC**, la **gestion des exceptions** et la **persistance** des données sans base de données classique.

## 2. Périmètre

Cinq modules sont couverts :

1. Authentification et gestion des comptes
2. Gestion des patients
3. Gestion des rendez-vous
4. Consultations et dossier médical
5. Gestion de la pharmacie

Le module de **facturation et de paiement** est volontairement mis de côté pour cette phase. Il pourra être ajouté ultérieurement (voir [Perspectives](#15-perspectives)).

**Contraintes du projet**

- Langage C#, application **console**.
- Architecture **MVC**.
- Gestion des **exceptions** : le programme ne doit jamais planter.
- Pas de base de données classique : données en mémoire dans des listes, sauvegardées dans des **fichiers JSON** (approche de type NoSQL).
- Identifiants de type **UUID** (`Guid`).
- Respect de l'**intégrité**, de la **cohérence**, de l'**unicité** et de la **validité** des données.
- Dépôt GitHub **public**.

## 3. Acteurs et droits

Quatre rôles héritent d'un acteur abstrait **Utilisateur**, qui porte les fonctions communes : se connecter, se déconnecter, changer son mot de passe.

- **Administrateur** : gère uniquement les comptes (création, modification, désactivation) et attribue les rôles. Il n'a accès ni aux patients, ni aux rendez-vous, ni aux dossiers médicaux.
- **Réceptionniste** : enregistre et modifie les patients, gère les rendez-vous de tous les médecins. Il n'a pas accès aux diagnostics (secret médical).
- **Médecin** : consulte ses propres rendez-vous, mène les consultations, consulte les dossiers médicaux et rédige les ordonnances.
- **Pharmacien** : gère les médicaments et le stock, délivre les ordonnances. Il n'accède qu'aux ordonnances, pas au reste du dossier médical.

## 4. Fonctionnalités par module

### Module 1 : Authentification et gestion des comptes

- Se connecter, se déconnecter, changer son mot de passe.
- Verrouillage automatique du compte après **5 échecs** de connexion consécutifs, pendant **1 heure**.
- Créer, modifier et désactiver un compte (administrateur).
- Attribuer un rôle ; renseigner le profil médecin (spécialité, matricule, plage de travail) pour les comptes de rôle Médecin.
- Mots de passe stockés sous forme d'**empreinte avec sel**, jamais en clair.

### Module 2 : Gestion des patients

- Enregistrer un patient (identité, contacts, groupe sanguin, allergies, personne à prévenir).
- Rechercher par nom, prénom, numéro de dossier ou téléphone.
- Consulter la fiche, modifier, archiver ou supprimer (la suppression définitive n'est possible que sans historique rattaché).
- Numéro de dossier lisible généré automatiquement (par exemple `PAT-2026-0001`), unique et non modifiable.

### Module 3 : Gestion des rendez-vous

- Prendre un rendez-vous avec vérification de la **disponibilité du créneau** : plage de travail du médecin, absence de chevauchement pour le médecin **et** pour le patient.
- Consulter le planning d'un médecin (réceptionniste) ou ses propres rendez-vous (médecin).
- Reporter un rendez-vous (il est modifié, aucun nouveau rendez-vous n'est créé), l'annuler avec un motif obligatoire, le marquer comme honoré.
- Statuts : `Planifié`, `Honoré`, `Annulé`.

### Module 4 : Consultations et dossier médical

- Démarrer une consultation à partir d'un rendez-vous du jour.
- Saisir symptômes, constantes (poids, température, tension), diagnostic et notes.
- Rédiger une ou **plusieurs ordonnances** par consultation, y compris après la fin de la consultation (ordonnance supplémentaire par le même médecin).
- Terminer la consultation : le diagnostic est obligatoire et le rendez-vous passe automatiquement à `Honoré`.
- Consulter le dossier médical : le patient et l'ensemble de ses consultations et ordonnances.

### Module 5 : Gestion de la pharmacie

- Ajouter, désactiver un médicament ; mettre à jour le stock (entrée, correction).
- Chaque variation de stock passe par un **mouvement de stock** tracé.
- Alertes : stock inférieur ou égal au seuil d'alerte, médicament périmé ou **périmant dans 3 jours ou moins**.
- Délivrer une ordonnance en **tout ou rien** : si une seule ligne manque de stock ou est périmée, rien n'est délivré.

## 5. Architecture MVC

L'application sépare trois rôles, appuyés par deux couches de soutien.

- **Modèle** (`Models/`) : données et règles propres à chaque classe. Aucun affichage, aucune saisie.
- **Vue** (`Views/`) : menus, messages, saisies au clavier, affichage des listes et fiches. Aucune règle métier.
- **Contrôleur** (`Controllers/`) : un par module ; reçoit les saisies, applique les règles de gestion, modifie le modèle, demande à la vue d'afficher le résultat et intercepte les exceptions.
- **Dépôts** (`Data/`) : seuls à connaître le format de stockage ; lisent et écrivent les fichiers JSON.
- **Exceptions** (`Exceptions/`) : exceptions personnalisées levées par les contrôleurs et le modèle.

```mermaid
flowchart LR
    U([Utilisateur]) -->|saisie| V[Vue<br/>Views]
    V -->|affichage| U
    V -->|transmet| C[Contrôleur<br/>Controllers]
    C -->|résultat| V
    C -->|manipule| M[Modèle<br/>Models]
    C -->|demande / sauvegarde| D[Dépôts<br/>Data]
    D -->|lit / écrit| F[(Fichiers JSON)]
    D -.->|construit / sérialise| M
    C -.->|lève / intercepte| E[Exceptions]
```

**Avantages** : une règle métier n'existe qu'à un seul endroit, la présentation peut changer sans toucher au modèle, et chaque membre de l'équipe peut travailler sur un module ou une couche sans gêner les autres.

## 6. Structure du dépôt

```text
GestionHospitaliere/
|-- README.md
|-- Program.cs
|-- docs/
|   |-- cahier-des-charges/
|   |-- rapport-de-presentation/
|   `-- diagrammes-uml/
|       |-- png/
|       `-- plantuml/
`-- src/
    |-- Models/
    |-- Views/
    |-- Controllers/
    |-- Data/
    |-- Api
    `-- Exceptions/
```

- `Api/` : Contient les apis ASP.NET
- `Models/` : Patient, Medecin, RendezVous, Consultation, Ordonnance, LigneOrdonnance, Medicament, MouvementStock, Utilisateur, la classe abstraite `Entite` et les énumérations.
- `Views/` : tout ce qui touche l'écran et le clavier.
- `Controllers/` : un contrôleur par module (authentification, patients, rendez-vous, consultations, pharmacie).
- `Data/` : dépôts de lecture/écriture JSON et fichiers de données.
- `Exceptions/` : catalogue des exceptions du projet.
- `Program.cs` : point d'entrée ; charge et vérifie les données, démarre l'authentification, lance le menu principal.

## 7. Modèle de données

Toutes les classes héritent de **`Entite`**, qui porte :

- `Id` : UUID (`Guid`) généré par le système, jamais saisi ni modifié ;
- `DateCreation` et `DateModification`.

Éléments du modèle :

- **Utilisateur** : nom d'utilisateur, empreinte du mot de passe et sel, rôle, identité, email, téléphone, état actif, dernière connexion, nombre d'échecs de connexion, date de fin de verrouillage.
- **Medecin** : profil lié à un utilisateur de rôle Médecin (spécialité, matricule, plage de travail, durée de créneau).
- **Patient** : numéro de dossier, identité, date de naissance, sexe, téléphone, adresse, groupe sanguin, allergies, personne à prévenir, état archivé.
- **RendezVous** : patient, médecin, date et heure, durée, motif, statut, motif d'annulation, créateur.
- **Consultation** : rendez-vous associé, symptômes, diagnostic, notes, statut, constantes.
- **Ordonnance** et **LigneOrdonnance** : médicaments prescrits, avec quantité et posologie ; statut Émise, Délivrée ou Annulée.
- **Medicament** : code, nom, forme, dosage, stock, seuil d'alerte, date de péremption, état actif.
- **MouvementStock** : entrée, sortie ou correction, avec utilisateur, motif et ordonnance éventuelle.

**Principes**

- Un élément déjà référencé n'est jamais supprimé : il est **archivé** ou **désactivé**.
- Le dossier médical n'est pas une classe : c'est le patient et l'ensemble de ses consultations et ordonnances.
- La consultation ne stocke ni le patient ni le médecin : ils se déduisent du rendez-vous, pour éviter toute incohérence.

**Quatre familles de contraintes**

- **Intégrité** : toute référence pointe vers un élément existant.
- **Cohérence** : par exemple, le stock d'un médicament est toujours égal à la somme de ses mouvements.
- **Unicité** : nom d'utilisateur, email, matricule, numéro de dossier, code de médicament, identité d'un patient, absence de chevauchement de rendez-vous.
- **Validité** : champs obligatoires, formats, plages de valeurs, valeurs d'énumération autorisées.

## 8. Persistance dans des fichiers JSON

Les données vivent en mémoire dans des `List<T>` et sont sauvegardées dans huit fichiers du dossier `Data/` :

- `utilisateurs.json`
- `medecins.json`
- `patients.json`
- `medicaments.json`
- `rendez_vous.json`
- `consultations.json`
- `ordonnances.json` (avec les lignes d'ordonnance imbriquées dans un tableau `lignes`)
- `mouvements_stock.json`

**Conventions**

- Clés en `camelCase`, UUID en minuscules, dates en ISO 8601 UTC, énumérations en texte, valeur absente à `null`.

**Exemple (`rendez_vous.json`)**

```json
[
  {
    "id": "e2a9d6f1-4b73-4e08-9c5a-1f8b3d7e0a64",
    "dateCreation": "2026-11-24T09:20:00Z",
    "dateModification": "2026-11-26T09:40:00Z",
    "patientId": "b5e82f04-3a1d-4c69-8d7e-2a9f6c0b1e45",
    "medecinId": "1d7c3a58-6e94-4b2f-9a0c-8f5e2b7d4c61",
    "dateHeureDebut": "2026-11-26T09:00:00Z",
    "dureeMinutes": 30,
    "motif": "Fièvre persistante",
    "statut": "Honore",
    "motifAnnulation": null,
    "creeParId": "7a9d4e22-1c3b-4f6a-8e55-b2d90f1c3e77"
  }
]
```

**Chargement** : les fichiers sont lus dans l'ordre de leurs dépendances (utilisateurs, médecins, patients, médicaments, rendez-vous, consultations, ordonnances, mouvements de stock). Le système vérifie les références, les unicités, l'absence de chevauchement et l'égalité entre le stock de chaque médicament et la somme de ses mouvements.

**Écriture** : chaque collection est d'abord écrite dans un fichier temporaire qui remplace ensuite le fichier réel. Les opérations qui touchent plusieurs fichiers (fin de consultation, délivrance d'ordonnance) conservent une copie préalable et restaurent l'état précédent si une écriture échoue.

## 9. Règles de gestion essentielles

Les règles complètes sont dans le rapport de présentation (chapitre 3), avec un code par règle (`RG-AUT-01`, `RG-PAT-04`, etc.). Voici les plus structurantes :

- **Connexion** : 5 échecs consécutifs verrouillent le compte pendant 1 heure ; les messages d'erreur ne révèlent pas si c'est l'identifiant ou le mot de passe qui est faux.
- **Droits** : chaque action vérifie le rôle de l'utilisateur connecté.
- **Patients** : un doublon (mêmes nom, prénom, date de naissance et téléphone) est refusé ; un patient ayant un rendez-vous planifié ne peut pas être archivé.
- **Rendez-vous** : pas de chevauchement pour un même médecin ni pour un même patient ; transitions autorisées `Planifié` vers `Honoré` ou `Annulé`, définitives ensuite.
- **Consultation** : une seule consultation par rendez-vous, démarrable seulement par le médecin concerné le jour même ; une consultation terminée n'est plus modifiable.
- **Ordonnance** : au moins une ligne, médicaments actifs sans doublon ; une ordonnance émise n'est plus modifiable, seulement annulable par son médecin tant qu'elle n'est pas délivrée.
- **Pharmacie** : le stock ne devient jamais négatif ; il ne se modifie que par des mouvements tracés ; délivrance en tout ou rien.
- **Données** : écriture sécurisée, vérification d'intégrité au démarrage, dates en UTC.

## 10. Gestion des exceptions

Toutes les exceptions héritent de `HopitalException`. Les contrôleurs les interceptent et transmettent un message clair à la vue, de sorte que le programme ne plante jamais.

- `ValidationException` : donnée invalide.
- `DoublonException` : violation d'unicité.
- `ElementIntrouvableException` : référence vers un élément inexistant, archivé ou inactif.
- `OperationInterditeException` : opération contraire à une règle métier.
- `AccesRefuseException` : rôle insuffisant.
- `IdentifiantsInvalidesException` : identifiant ou mot de passe incorrect.
- `CompteDesactiveException` : compte désactivé.
- `CompteVerrouilleException` : compte verrouillé après 5 échecs.
- `CreneauIndisponibleException` : créneau hors plage ou en chevauchement.
- `TransitionStatutInvalideException` : changement de statut non autorisé.
- `StockInsuffisantException` : quantité demandée supérieure au stock.
- `MedicamentPerimeException` : médicament périmé.
- `OrdonnanceDejaDelivreeException` : ordonnance déjà délivrée ou annulée.
- `PersistanceException` : échec de lecture ou d'écriture JSON.
- `DonneesCorrompuesException` : fichier illisible ou incohérent au démarrage.

Principe d'utilisation dans un contrôleur :

```csharp
public void SeConnecter(string nomUtilisateur, string motDePasse)
{
    try
    {
        Utilisateur utilisateur = Authentifier(nomUtilisateur, motDePasse);
        _vue.AfficherMenu(utilisateur.Role);
    }
    catch (HopitalException ex)
    {
        _vue.AfficherErreur(ex.Message);
    }
}
```

## 11. Diagrammes UML

Les images sont dans [`docs/diagrammes-uml/png/`](docs/diagrammes-uml/png/) et les sources PlantUML dans [`docs/diagrammes-uml/plantuml/`](docs/diagrammes-uml/plantuml/).

### Cas d'utilisation

- [Authentification et gestion des comptes](docs/diagrammes-uml/png/d01a_uc_auth.png)
- [Patients et rendez-vous](docs/diagrammes-uml/png/d01b_uc_patients_rdv.png)
- [Consultation et dossier médical](docs/diagrammes-uml/png/d01c_uc_consultation.png)
- [Pharmacie](docs/diagrammes-uml/png/d01d_uc_pharmacie.png)

### Diagrammes de classes

- [Utilisateurs, patients, rendez-vous et consultations](docs/diagrammes-uml/png/d02a_classes_coeur.png)
- [Ordonnances et pharmacie](docs/diagrammes-uml/png/d02b_classes_pharmacie.png)

### Diagrammes de séquence

Ils s'appellent entre eux avec des fragments `ref` ; les exceptions sont tracées en rouge.

- Références : [Se connecter](docs/diagrammes-uml/png/s01_connexion.png), [Sauvegarder les données](docs/diagrammes-uml/png/s02_sauvegarde.png), [Sauvegarder plusieurs fichiers](docs/diagrammes-uml/png/s03_sauvegarde_multi.png)
- Rendez-vous : [Rechercher un patient](docs/diagrammes-uml/png/s04a_rechercher_patient.png), [Vérifier la disponibilité d'un créneau](docs/diagrammes-uml/png/s04b_verifier_creneau.png), [Prendre un rendez-vous](docs/diagrammes-uml/png/s04_prendre_rdv.png)
- Consultation : [vue d'ensemble](docs/diagrammes-uml/png/s05_consultation.png), [Démarrer](docs/diagrammes-uml/png/s05a_demarrer.png), [Saisir le diagnostic et les notes](docs/diagrammes-uml/png/s05b_saisir.png), [Rédiger une ordonnance](docs/diagrammes-uml/png/s05c_ordonnance.png), [Terminer](docs/diagrammes-uml/png/s05d_terminer.png)
- Pharmacie : [Vérifier la disponibilité du stock](docs/diagrammes-uml/png/s06a_verifier_stock.png), [Délivrer une ordonnance](docs/diagrammes-uml/png/s06_delivrer.png)

### Diagramme d'activités

- [Parcours d'un patient](docs/diagrammes-uml/png/a01_activites.png)

Aperçu du parcours d'un patient :

![Parcours d'un patient](docs/diagrammes-uml/png/a01_activites.png)

## 12. Installation et exécution

**Prérequis**

- [.NET SDK](https://dotnet.microsoft.com/download) installé (version à adapter à celle du projet).
- Git.

**Récupérer le projet**

```bash
git clone https://github.com/laureenfosso-bit/GestionHospitaliere.git
cd GestionHospitaliere
```

**Compiler et lancer**

```bash
dotnet build src
dotnet run --project src/HopitalApp
```

Au démarrage, l'application charge et vérifie les fichiers JSON du dossier `Data/`, puis affiche l'écran de connexion. Après connexion, le menu proposé dépend du rôle de l'utilisateur ; la navigation se fait par numéros de menu au clavier.

## 13. Documentation du projet

Le dossier [`docs/`](docs/) contient :

- le **cahier des charges** : besoins et périmètre du système ;
- le **rapport de présentation** : acteurs, cas d'utilisation, règles de gestion, modèle de données, architecture MVC, gestion des exceptions, structure JSON et diagrammes dynamiques ;
- les **diagrammes UML** (images et sources PlantUML).

Pour régénérer une image à partir d'une source PlantUML :

```bash
plantuml -charset UTF-8 -tpng docs/diagrammes-uml/plantuml/s01_connexion.puml
```

## 14. Livrables et délais

Trois livrables sont attendus :

- le cahier des charges ;
- le lien de ce dépôt GitHub public ;
- le rapport de présentation.

Le projet dispose de **deux semaines**, la semaine en cours comprise, à compter de la semaine du **23 novembre 2026**.

## 15. API REST ASP.NET Core

L'API expose les mêmes fonctionnalités que l'application console. Elle réutilise les mêmes contrôleurs, le même modèle et les mêmes fichiers JSON : toutes les règles de gestion (RG-xxx) s'appliquent à l'identique.

## Lancement

```bash
dotnet run api
```

Adresse par défaut : `http://localhost:5080` (modifiable avec `--urls`, par exemple `dotnet run api --urls http://localhost:6000`).
Au premier lancement, aucun compte n'existe : créez l'administrateur initial avec `POST /api/auth/premier-administrateur`.

## Authentification

1. `POST /api/auth/connexion` avec `{ "nomUtilisateur": "...", "motDePasse": "..." }` renvoie un `jeton`.
2. Les autres appels envoient l'en-tête `Authorization: Bearer <jeton>`.
3. Le jeton est valable 8 heures et disparaît à l'arrêt du serveur. `POST /api/auth/deconnexion` le révoque.

Les rôles sont contrôlés par les contrôleurs (RG-AUT-05) : un rôle insuffisant donne une réponse 403. Le verrouillage du compte après 5 échecs (RG-AUT-13) donne une réponse 423.

## Format des erreurs

Toute erreur est renvoyée en JSON : `{ "erreur": "<nom de l'exception>", "message": "...", "statut": 409 }`.

Correspondance entre les exceptions du projet et les codes HTTP :

- 400 : `ValidationException`
- 401 : `IdentifiantsInvalidesException`, jeton absent, invalide ou expiré
- 403 : `AccesRefuseException`, `CompteDesactiveException`
- 404 : `ElementIntrouvableException`
- 409 : `DoublonException`, `OperationInterditeException`, `CreneauIndisponibleException`, `TransitionStatutInvalideException`, `StockInsuffisantException`, `MedicamentPerimeException`, `OrdonnanceDejaDelivreeException`
- 423 : `CompteVerrouilleException`
- 500 : `PersistanceException`, `DonneesCorrompuesException`

## Conventions

- Clés JSON en camelCase, énumérations en texte (`"Planifie"`, `"Medecin"`...), identifiants UUID.
- Dates et heures au format ISO 8601, avec `Z` (UTC) ou un décalage horaire (`2026-12-01T09:00:00+01:00`).
- Les heures de travail d'un médecin s'écrivent `"08:00:00"`.
- Les requêtes sont traitées une par une, car les listes en mémoire ne sont pas prévues pour des accès simultanés.
- Les réponses sur les comptes n'incluent jamais l'empreinte du mot de passe ni le sel.

## Endpoints

### Authentification (`/api/auth`)

- `POST /api/auth/connexion` : se connecter (anonyme).
- `POST /api/auth/premier-administrateur` : créer l'administrateur initial, seulement tant qu'aucun compte n'existe (anonyme).
- `POST /api/auth/deconnexion` : révoquer le jeton.
- `GET /api/auth/moi` : compte de l'utilisateur connecté.
- `PUT /api/auth/mot-de-passe` : changer son mot de passe `{ "ancien", "nouveau" }`.

### Comptes (`/api/comptes`, administrateur)

- `GET /api/comptes` : lister les comptes.
- `POST /api/comptes` : créer un compte (le profil `medecin` est obligatoire pour le rôle Médecin).
- `PUT /api/comptes/{id}` : modifier nom, prénom, email, téléphone.
- `POST /api/comptes/{id}/desactiver` : désactiver un compte.
- `PUT /api/comptes/{id}/role` : attribuer un rôle `{ "role", "medecin" }`.

### Patients (`/api/patients`, réceptionniste ; médecin pour la recherche et le dossier)

- `GET /api/patients?q=critere` : rechercher (nom, prénom, numéro de dossier, téléphone). Réceptionniste et médecin.
- `POST /api/patients` : enregistrer un patient. Réceptionniste.
- `GET /api/patients/{id}` : fiche d'un patient. Réceptionniste et médecin.
- `PUT /api/patients/{id}` : modifier un patient.
- `POST /api/patients/{id}/archiver` : archiver un patient.
- `DELETE /api/patients/{id}` : supprimer un patient sans historique.
- `GET /api/patients/{id}/dossier-medical` : dossier médical. Médecin uniquement.

### Médecins et rendez-vous

- `GET /api/medecins` : médecins actifs (réceptionniste).
- `GET /api/medecins/{id}/planning` : planning d'un médecin (réceptionniste).
- `GET /api/rendez-vous/mes` : rendez-vous du médecin connecté.
- `POST /api/rendez-vous` : prendre un rendez-vous `{ "patientId", "medecinId", "dateHeureDebut", "motif" }` (réceptionniste).
- `POST /api/rendez-vous/{id}/reporter` : reporter `{ "nouvelleDateHeure" }`.
- `POST /api/rendez-vous/{id}/annuler` : annuler `{ "motif" }`.
- `POST /api/rendez-vous/{id}/honorer` : marquer comme honoré.

### Consultations (médecin)

- `GET /api/consultations/rendez-vous-du-jour` : rendez-vous planifiés du jour.
- `GET /api/consultations/mes?enCours=true` : consultations du médecin.
- `POST /api/consultations` : démarrer une consultation `{ "rendezVousId" }`.
- `PUT /api/consultations/{id}/saisie` : saisie médicale `{ "symptomes", "diagnostic", "notes", "poids", "temperature", "tension" }`.
- `POST /api/consultations/{id}/terminer` : terminer (le rendez-vous passe à Honoré).
- `POST /api/consultations/{id}/ordonnances` : rédiger une ordonnance `{ "lignes": [ { "medicamentId", "quantite", "posologie", "dureeJours" } ] }`. Possible aussi après la fin de la consultation ; chaque appel crée une nouvelle ordonnance.

### Ordonnances (`/api/ordonnances`)

- `GET /api/ordonnances/mes-emises` : ordonnances émises par le médecin connecté, non délivrées.
- `POST /api/ordonnances/{id}/annuler` : annuler une ordonnance non délivrée (médecin).
- `GET /api/ordonnances/a-delivrer` : ordonnances en attente (pharmacien).
- `GET /api/ordonnances/{id}` : consulter une ordonnance (pharmacien).
- `POST /api/ordonnances/{id}/delivrer` : délivrer en tout ou rien (pharmacien) ; la réponse contient les alertes de stock éventuelles.

### Médicaments et stock (`/api/medicaments`, pharmacien)

- `GET /api/medicaments` : lister les médicaments.
- `GET /api/medicaments/prescriptibles` : médicaments actifs (accessible au médecin).
- `GET /api/medicaments/alertes` : stock faible, périmés, péremption dans 3 jours ou moins.
- `POST /api/medicaments` : ajouter `{ "code", "nom", "forme", "dosage", "seuilAlerte", "datePeremption", "stockInitial" }`.
- `POST /api/medicaments/{id}/entree` : entrée de stock `{ "quantite", "motif" }`.
- `POST /api/medicaments/{id}/correction` : correction `{ "quantite", "motif" }` (positive ou négative, motif obligatoire).
- `POST /api/medicaments/{id}/desactiver` : désactiver un médicament.

## Exemple

```bash
curl -X POST http://localhost:5080/api/auth/connexion \
  -H "Content-Type: application/json" \
  -d '{"nomUtilisateur":"admin","motDePasse":"Admin123pass"}'

curl http://localhost:5080/api/comptes -H "Authorization: Bearer <jeton>"
```

## 16. Perspectives

- Ajout du module de **facturation et de paiement**, mis de côté pour cette phase, en s'appuyant sur la même architecture : une classe de facture rattachée aux consultations et un dépôt dédié, sans modifier les modules existants.

## 17. Équipe

Projet réalisé dans le cadre de la formation suivie à l'**IUC** et à **3IAC**.

- **NOUAHA Sheila** 
- **FOSSO Laureen**
- **TAKOUDJOU Idriss** : chef de groupe
- **NGOUNOU Joel**

**Encadrant** : Monsieur FONKOUA TATANG Noel Kevin
