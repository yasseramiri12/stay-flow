# StayFlow — HotelReservation REST API

## Configuration (User Secrets)

`appsettings.json` contains placeholders only. Configure secrets locally with `dotnet user-secrets`:

```powershell
dotnet user-secrets init --project HotelReservation.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=hotel_reservation;User=root;Password=YOUR_PASSWORD;" --project HotelReservation.Web
dotnet user-secrets set "Jwt:Key" "YOUR_STRONG_RANDOM_SECRET_AT_LEAST_32_CHARS" --project HotelReservation.Web
dotnet user-secrets set "QrSecurity:SecretKey" "YOUR_STRONG_QR_HMAC_SECRET_AT_LEAST_16_CHARS" --project HotelReservation.Web
dotnet user-secrets set "Cors:AllowedOrigins:0" "http://localhost:3000" --project HotelReservation.Web
```

Swagger UI is enabled in `Development` only at `/swagger` with JWT Bearer **Authorize** support.

## Initial Admin Provisioning (`DatabaseSeeder`)

No hardcoded credentials exist in the codebase. To provision the very first `Admin` account on an empty database, set `BootstrapAdmin` via User Secrets (development) or environment variables (production):

```powershell
dotnet user-secrets set "BootstrapAdmin:Email" "admin@stayflow.local" --project HotelReservation.Web
dotnet user-secrets set "BootstrapAdmin:Password" "<STRONG_PASSWORD_MIN_12_CHARS>" --project HotelReservation.Web
```

Once an `Admin` account exists in the database, `DatabaseSeeder` never overwrites or resets it. Receptionist accounts are created by the administrator via `POST /api/gestion/employes` or the Admin UI.

---

## Endpoints

All dates use ISO 8601 (`yyyy-MM-dd`). All enums are serialized as strings.

| Method & Path | Role | Request Body / Query | Response | Error Codes |
| :--- | :--- | :--- | :--- | :--- |
| `POST /api/auth/register` | Public | `{ nom, prenom, email, motDePasse, telephone, pays }` | `201` `AuthLoginResponse` | `400`, `409` |
| `POST /api/auth/login` | Public | `{ email, motDePasse }` | `200` `AuthLoginResponse` | `401` |
| `GET /api/types-chambre` | Public | — | `200` `TypeChambreDto[]` | — |
| `GET /api/disponibilites` | Public | `?arrivee=&depart=&personnes=&pointsFidelite=` | `200` `DisponibiliteTypeDto[]` | `400` |
| `GET /api/planning` | `Receptionniste`, `Admin` | `?debut=&fin=` | `200` `PlanningChambreDto[]` | `400`, `401`, `403` |
| `GET /api/client/profil` | `Client` | — | `200` `ClientDto` | `401`, `403`, `404` |
| `PUT /api/client/profil` | `Client` | `{ nom, prenom, telephone, pays }` | `204` | `400`, `401`, `403`, `404` |
| `POST /api/reservations` | `Client` (own), `Receptionniste`, `Admin` | `{ clientId, typeChambreId, dateArrivee, dateDepart, nbPersonnes }` | `201` `ReservationResultat` | `400`, `401`, `403`, `404`, `409` |
| `GET /api/reservations` | `Receptionniste`, `Admin` | `?statut=&du=&au=` | `200` `ReservationResumeDto[]` | `401`, `403` |
| `GET /api/reservations/mes` | `Client` | — | `200` `ReservationResumeDto[]` | `401`, `403` |
| `GET /api/reservations/{id}` | `Client` (own), `Receptionniste`, `Admin` | — | `200` `ReservationDetailDto` | `401`, `403`, `404` |
| `POST /api/reservations/{id}/confirmer` | `Receptionniste`, `Admin` | — | `200` `{ message }` | `401`, `403`, `404`, `409` |
| `POST /api/reservations/{id}/annuler` | `Client` (own), `Receptionniste`, `Admin` | — | `204` | `401`, `403`, `404`, `409` |
| `GET /api/reservations/{id}/bon` | `Client` (own), `Receptionniste`, `Admin` | — | `200` `application/pdf` | `401`, `403`, `404` |
| `POST /api/reservations/{id}/check-in` | `Receptionniste`, `Admin` | — | `204` | `401`, `403`, `404`, `409` |
| `POST /api/sejour/check-in-qr` | `Receptionniste`, `Admin` | `{ jetonQr }` | `200` `{ reservationId }` | `401`, `403`, `404`, `409` |
| `POST /api/reservations/{id}/check-out` | `Receptionniste`, `Admin` | — | `204` | `401`, `403`, `404`, `409` |
| `POST /api/reservations/{id}/paiements` | `Receptionniste`, `Admin` | `{ montant, mode }` | `200` `{ soldeRestant }` | `400`, `401`, `403`, `404`, `409` |
| `POST /api/paiements/{id}/rembourser` | `Admin` | — | `204` | `401`, `403`, `404`, `409` |
| `GET /api/alertes` | `Receptionniste`, `Admin` | `?nonLuesSeulement=true` | `200` `AlerteDto[]` | `401`, `403` |
| `POST /api/alertes/{id}/lue` | `Receptionniste`, `Admin` | — | `204` | `401`, `403`, `404` |
| `GET /api/gestion/tableau-de-bord` | `Receptionniste`, `Admin` | — | `200` `TableauDeBordDto` | `401`, `403` |
| `GET /api/gestion/paiements` | `Receptionniste`, `Admin` | — | `200` `PaiementListeDto[]` | `401`, `403` |
| `GET /api/gestion/regles` | `Receptionniste`, `Admin` | — | `200` `RegleTarifaireDto[]` | `401`, `403` |
| `GET /api/gestion/types-chambre` | `Receptionniste`, `Admin` | — | `200` `TypeChambreDto[]` | `401`, `403` |
| `POST /api/gestion/types-chambre` | `Admin` | `{ nom, description, capacite, prixBase, equipements }` | `201` `TypeChambreDto` | `400`, `401`, `403` |
| `PUT /api/gestion/types-chambre/{id}` | `Admin` | `{ nom, description, capacite, prixBase, equipements }` | `204` | `400`, `401`, `403`, `404` |
| `DELETE /api/gestion/types-chambre/{id}` | `Admin` | — | `204` | `401`, `403` |
| `POST /api/gestion/types-chambre/{typeId}/regles` | `Admin` | `{ nom, type, coefficient, dateDebut, dateFin }` | `201` `RegleTarifaireDto` | `400`, `401`, `403`, `404` |
| `PUT /api/gestion/regles/{id}` | `Admin` | `{ nom, type, coefficient, dateDebut, dateFin }` | `204` | `400`, `401`, `403`, `404` |
| `DELETE /api/gestion/regles/{id}` | `Admin` | — | `204` | `401`, `403` |
| `GET /api/gestion/chambres` | `Receptionniste`, `Admin` | — | `200` `ChambreDto[]` | `401`, `403` |
| `POST /api/gestion/chambres` | `Admin` | `{ numero, etage, typeChambreId }` | `201` `ChambreDto` | `400`, `401`, `403`, `404`, `409` |
| `PUT /api/gestion/chambres/{id}` | `Admin` | `{ numero, etage, typeChambreId }` | `204` | `400`, `401`, `403`, `404`, `409` |
| `POST /api/gestion/chambres/{id}/disponible` | `Admin` | — | `204` | `401`, `403`, `404`, `409` |
| `POST /api/gestion/chambres/{id}/hors-service` | `Admin` | — | `204` | `401`, `403`, `404`, `409` |
| `POST /api/gestion/chambres/{id}/bloquer-nuit` | `Admin` | `{ date }` | `204` | `401`, `403`, `404`, `409` |
| `POST /api/gestion/chambres/{id}/debloquer-nuit` | `Admin` | `{ date }` | `204` | `401`, `403`, `404`, `409` |
| `DELETE /api/gestion/chambres/{id}` | `Admin` | — | `204` | `401`, `403` |
| `GET /api/gestion/clients` | `Admin` | — | `200` `ClientDto[]` | `401`, `403` |
| `GET /api/gestion/clients/{id}` | `Admin` | — | `200` `ClientDto` | `401`, `403`, `404` |
| `PUT /api/gestion/clients/{id}` | `Admin` | `{ nom, prenom, telephone, pays }` | `204` | `400`, `401`, `403`, `404` |
| `POST /api/gestion/clients/{id}/points` | `Admin` | `{ points }` | `204` | `400`, `401`, `403`, `404` |
| `POST /api/gestion/clients/{id}/activer` | `Admin` | — | `204` | `401`, `403`, `404` |
| `POST /api/gestion/clients/{id}/desactiver` | `Admin` | — | `204` | `401`, `403`, `404` |
| `GET /api/gestion/employes` | `Admin` | — | `200` `EmployeDto[]` | `401`, `403` |
| `GET /api/gestion/employes/{id}` | `Admin` | — | `200` `EmployeDto` | `401`, `403`, `404` |
| `POST /api/gestion/employes` | `Admin` | `{ poste, role, dateEmbauche, email, motDePasse }` | `201` `EmployeDto` | `400`, `401`, `403`, `409` |
| `PUT /api/gestion/employes/{id}` | `Admin` | `{ poste, role }` | `204` | `400`, `401`, `403`, `404` |
| `POST /api/gestion/employes/{id}/activer` | `Admin` | — | `204` | `401`, `403`, `404` |
| `POST /api/gestion/employes/{id}/desactiver` | `Admin` | — | `204` | `401`, `403`, `404` |
