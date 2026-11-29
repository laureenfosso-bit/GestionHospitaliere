# API REST ASP.NET Core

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
