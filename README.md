# Utlånsprogram for velforeningen

![CI](https://github.com/ronhr0626/velforening-utlaan/actions/workflows/ci.yml/badge.svg)

Webapp der beboere kan låne utstyr fra velforeningen (gressklipper, kajakk, biljardbord m.m.).
Laget i ASP.NET Core Razor Pages (.NET 10) med PostgreSQL i Docker.

## Funksjoner

**Innlogging**
- Registrering og innlogging med ASP.NET Identity
- Simulert e-postbekreftelse – kontoen kan ikke brukes før den er bekreftet
- Passord hashes (aldri lagret i klartekst)
- Autentisering via cookie, utlogging
- Roller: **Bruker**, **Admin** og **SuperAdmin**
- Validering av alle skjemaer, HTTPS med automatisk videresending fra http

**Utlån**
- Trykk for å låne – gjenstanden vises som utlånt med låners navn og frist
- En gjenstand kan ikke lånes av to samtidig (sjekk i `LoanService` + unik indeks i databasen)
- Utlånsdato og frist (14 dager) lagres
- Levere tilbake, og se egne aktive lån

**Adminside**
- Endre brukere (e-post, bekreftelse)
- Legge til nye gjenstander
- Se alle lån og merke dem som levert
- Bare **SuperAdmin** kan gi eller fjerne admin-rollen

## Teknologi

| Del | Valg |
|---|---|
| Web | ASP.NET Core Razor Pages, .NET 10 |
| Innlogging | ASP.NET Identity (cookie) |
| Database | PostgreSQL 17 i Docker, EF Core + Npgsql |
| Tester | xUnit |
| CI | GitHub Actions |

## Prosjektstruktur

```
Utlaan.Core    Modeller (Item, Loan), ILoanRepository, LoanService (utlånsreglene)
Utlaan.Tests   Enhetstester av LoanService med FakeLoanRepository
Utlaan.Web     Razor Pages, Identity, EF Core (EfLoanRepository), adminside
docs           Excalidraw-diagrammer (.excalidraw + .png) og sikkerhetsdokument
.github        GitHub Actions (CI: bygg og test ved hver push)
```

## Arkitektur

![Arkitektur](docs/arkitektur.png)

## Flyt ved utlån

![Flyt ved utlån](docs/flyt-laan.png)

Dobbeltlån stoppes to steder: `LoanService` sjekker om gjenstanden er ledig (sjekk 1),
og en unik indeks i databasen stopper to lån som kommer i samme øyeblikk (sjekk 2).

## Kom i gang

Krav: .NET 10 SDK og Docker Desktop.

```powershell
dotnet dev-certs https --trust
docker compose up -d
dotnet run --project Utlaan.Web --launch-profile https
```

Åpne https://localhost:7196. Tabeller og de 6 gjenstandene opprettes automatisk ved oppstart.

pgAdmin: http://localhost:5050 (admin@example.com / admin)

## Testbruker

| Rolle | E-post | Passord |
|---|---|---|
| SuperAdmin | admin@velforening.no | Admin123! |

Vanlige brukere registreres via **Register**. Trykk på bekreftelseslenken (simulert e-post) før innlogging.

## Tester

```powershell
dotnet test
```

8 enhetstester for utlånsreglene: låne, dobbeltlån avvises, ukjent gjenstand, levere, levere andres lån, admin leverer, allerede levert, egne aktive lån.

## Kontinuerlig integrasjon (CI)

Ved hver `git push` og pull request kjører GitHub Actions automatisk (`.github/workflows/ci.yml`):

1. Installerer .NET 10 (versjon fra `global.json`)
2. `dotnet build` – sjekker at alle prosjektene kompilerer
3. `dotnet test` – kjører de 8 enhetstestene

Status vises som merket øverst i README og under fanen **Actions** på GitHub.
CI tester utlånsreglene og at koden bygger – ikke nettsidene eller databasen, som er testet manuelt.

## Før produksjon

Dette oppsettet er for lokal utvikling. I produksjon må man i tillegg ha:
- Ekte HTTPS-sertifikat (f.eks. Let's Encrypt via Traefik)
- Ekte e-posttjeneste i stedet for simulert bekreftelse
- Passord og connection string i miljøvariabler, ikke i `appsettings`
- Sterkt passord på SuperAdmin

Se [docs/SIKKERHET.md](docs/SIKKERHET.md) for full gjennomgang av sikkerheten.