# Utlånsprogram for velforeningen

![CI](https://github.com/ronhr0626/velforening-utlaan/actions/workflows/ci.yml/badge.svg)

Webapp der beboere kan låne utstyr fra velforeningen (gressklipper, kajakk, biljardbord m.m.).
Laget i ASP.NET Core Razor Pages (.NET 10) med PostgreSQL i Docker. Hele brukergrensesnittet er på norsk.

## Funksjoner

**Registrering og innlogging**
- Registrering med fullt navn, e-post og passord
- Personvernerklæringen må leses og godtas før registrering (tidspunktet lagres)
- **Nye brukere må godkjennes av en administrator** før de får tilgang
- Passord hashes med ASP.NET Identity (aldri lagret i klartekst)
- Autentisering via cookie, utlogging
- Innloggingen avslører ikke hvilke kontoer som finnes
- Roller: **Bruker**, **Admin** og **SuperAdmin**
- Validering av alle skjemaer, HTTPS med automatisk videresending fra http

**Utlån**
- Trykk for å låne – gjenstanden vises som utlånt med låners navn, lånedato og eventuell frist
- En gjenstand kan ikke lånes av to samtidig (sjekk i `LoanService` + unik indeks i databasen)
- Låneperiode settes per gjenstand – ingen periode betyr ingen frist
- Levere tilbake, og se egne aktive lån
- Alle datoer vises i norsk tid (Europe/Oslo), uansett hvor serveren står

**Adminside**
- **Brukere:** godkjenne nye, deaktivere og aktivere, endre navn og e-post
- **Gjenstander:** legge til nye og endre navn, beskrivelse og låneperiode
- **Alle lån:** se alle lån (med status *Utlånt*, *For sent* eller *Levert*) og merke som levert
- **Datalagring:** velge hvor mange måneder leverte lån beholdes med navn, slå automatisk anonymisering av/på, se hvilke lån som står for tur og anonymisere manuelt
- **Slette medlemmer** som har meldt seg ut – navnet fjernes fra alle lånene deres
- Bare **SuperAdmin** kan gi eller fjerne admin-rollen

**Personvern og datalagring**
- Leverte lån anonymiseres etter en periode admin bestemmer (standard 12 måneder) – navnet fjernes, lånet blir stående som statistikk
- Automatisk jobb én gang i døgnet når admin har slått det på, ellers varsel på adminsiden
- Personvernerklæringen viser alltid den perioden som faktisk er valgt

## Brukerstatus

| Status | Betyr | Kan logge inn? |
|---|---|---|
| **Venter** | Har registrert seg, ikke godkjent ennå | Nei |
| **Aktiv** | Godkjent av admin | Ja |
| **Deaktivert** | Stengt ute av admin (lånehistorikk beholdes) | Nei |

Medlemmer som melder seg ut: **Deaktiver** først, deretter **Slett**. Kontoen slettes og navnet byttes til *«Tidligere medlem»* på lånene.

## Teknologi

| Del | Valg |
|---|---|
| Web | ASP.NET Core Razor Pages, .NET 10 |
| Innlogging | ASP.NET Identity (cookie, roller, lockout for godkjenning) |
| Database | PostgreSQL 17 i Docker, EF Core + Npgsql |
| Tester | xUnit |
| CI | GitHub Actions |

## Prosjektstruktur

```
Utlaan.Core    Modeller (Item, Loan), ILoanRepository, LoanService (utlånsreglene),
               LoanRetention (reglene for anonymisering)
Utlaan.Tests   Enhetstester av LoanService og LoanRetention
Utlaan.Web     Razor Pages, Identity (egne Register/Login-sider), EF Core, adminside,
               RetentionService + RetentionBackgroundService (datalagring)
docs           Excalidraw-diagrammer (.excalidraw + .png) og sikkerhetsdokument
.github        GitHub Actions (CI: bygg og test ved hver push)
```

## Arkitektur

![Arkitektur](docs/arkitektur.png)

## Flyt ved utlån

![Flyt ved utlån](docs/flyt-laan.png)

Dobbeltlån stoppes to steder: `LoanService` sjekker om gjenstanden er ledig (sjekk 1),
og en unik indeks i databasen stopper to lån som kommer i samme øyeblikk (sjekk 2).

## Flyt ved registrering

![Flyt ved registrering](docs/flyt-registrering.png)

Nye brukere opprettes låst og får tilgang først når en administrator godkjenner dem.

## Kom i gang

Krav: .NET 10 SDK og Docker Desktop.

```powershell
dotnet dev-certs https --trust
docker compose up -d
dotnet run --project Utlaan.Web --launch-profile https
```

Åpne https://localhost:7196. Tabeller, roller, SuperAdmin-kontoen, datalagringsinnstillingene og de 6 gjenstandene opprettes automatisk ved oppstart.

pgAdmin: http://localhost:5050 (admin@example.com / admin)

## Testbruker

| Rolle | E-post | Passord |
|---|---|---|
| SuperAdmin | admin@velforening.no | Admin123! |

Nye brukere registreres via **Registrer**. De må godkjennes under **Admin → Brukere** før de kan logge inn.

## Tester

```powershell
dotnet test
```

14 enhetstester:
- **Utlån (9):** låne med og uten frist, dobbeltlån avvises, ukjent gjenstand, levere, levere andres lån, admin leverer, allerede levert, egne aktive lån
- **Datalagring (5):** gammelt lån anonymiseres, nytt lån ikke, aktive lån aldri, allerede anonymiserte hoppes over, navn og bruker fjernes

## Kontinuerlig integrasjon (CI)

Ved hver `git push` og pull request kjører GitHub Actions automatisk (`.github/workflows/ci.yml`):

1. Installerer .NET 10 (versjon fra `global.json`)
2. `dotnet build` – sjekker at alle prosjektene kompilerer
3. `dotnet test` – kjører enhetstestene

Status vises som merket øverst i README og under fanen **Actions** på GitHub.
CI tester utlånsreglene og at koden bygger – ikke nettsidene eller databasen, som er testet manuelt.

## Før produksjon

Dette oppsettet er for lokal utvikling. I produksjon må man i tillegg ha:
- Ekte HTTPS-sertifikat (f.eks. Let's Encrypt via Traefik)
- Passord og connection string i miljøvariabler, ikke i `appsettings`
- Sterkt passord på SuperAdmin

Se [docs/SIKKERHET.md](docs/SIKKERHET.md) for full gjennomgang av sikkerheten.
