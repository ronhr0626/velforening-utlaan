# Sikkerhet – Utlånsprogram for velforeningen

Dette dokumentet beskriver hvilke sikkerhetstiltak appen har i dag, hvor de ligger i koden,
og hva som må endres før appen kan kjøres sikkert i en bedrift.

---

## 1. Sikkerhet i appen i dag

### Innlogging og passord

| Tiltak | Hvor | Hvordan |
|---|---|---|
| Passord-hashing | ASP.NET Identity (innebygd) | `UserManager.CreateAsync` hasher passord med PBKDF2 + salt. Kun hashen lagres i `AspNetUsers.PasswordHash` – aldri klartekst. |
| Passordkrav | ASP.NET Identity (standard) | Minst 6 tegn, stor og liten bokstav, tall og spesialtegn. |
| E-postbekreftelse | `Utlaan.Web/Program.cs` | `options.SignIn.RequireConfirmedAccount = true` – ubekreftede kontoer kan ikke logge inn. |
| Cookie-autentisering | `Program.cs` → `AddDefaultIdentity` | Identity lager en kryptert og signert cookie ved innlogging. |
| Utlogging | Identity UI (`/Identity/Account/Logout`) | Sletter innloggings-cookien. |

### Roller og tilgang

| Tiltak | Hvor | Hvordan |
|---|---|---|
| Roller: User, Admin, SuperAdmin | `Utlaan.Web/Data/Roles.cs` | Rollenavn samlet ett sted. |
| Nye brukere får rollen User | `Utlaan.Web/Data/AppUserManager.cs` | Overstyrer `CreateAsync` og legger til rollen automatisk. |
| SuperAdmin opprettes ved oppstart | `Utlaan.Web/Data/DbSeeder.cs` | Leser e-post og passord fra konfigurasjonen (`SeedAdmin`). |
| Bare Admin på adminsidene | `Program.cs` | Policy `AdminOnly` + `AuthorizeFolder("/Admin", "AdminOnly")`. |
| Innlogging kreves for å låne | `Program.cs` | `AuthorizeFolder("/Items")` og `AuthorizeFolder("/Loans")`. |
| Bare SuperAdmin endrer admin-roller | `Pages/Admin/EditUser.cshtml.cs` | `CanChangeAdmin` + `Forbid()` for vanlige admins. |
| Admin kan ikke låse seg selv ute | `Pages/Admin/EditUser.cshtml.cs` | Kan ikke fjerne egen admin-rolle; SuperAdmin må alltid være Admin. |

### Forretningsregler

| Tiltak | Hvor | Hvordan |
|---|---|---|
| Kan bare levere egne lån | `Utlaan.Core/LoanService.cs` → `ReturnAsync` | Sjekker at `loan.UserId` er innlogget bruker (admin kan levere alle). |
| Ingen dobbeltlån | `LoanService.cs` + `Data/ApplicationDbContext.cs` | Sjekk i koden **og** unik indeks på `Loans.ItemId` der `ReturnedAt IS NULL`. |
| Regler er testet | `Utlaan.Tests/LoanServiceTests.cs` | 8 enhetstester. |

### Beskyttelse mot vanlige angrep

| Angrep | Beskyttelse | Hvor |
|---|---|---|
| SQL-injeksjon | EF Core bruker alltid parametere | Alle databasekall |
| CSRF (falske skjema fra andre sider) | Anti-forgery-token på alle `<form method="post">` | Razor Pages (innebygd) |
| XSS (skadelig kode i tekst) | Razor HTML-koder all utdata med `@` automatisk | Alle `.cshtml`-filer |
| Ugyldig input | `[Required]`, `[EmailAddress]`, `[StringLength]` + `ModelState.IsValid` | `InputModel` i `EditUser` og `Admin/Items` |
| Avlytting | HTTPS + videresending fra http | `UseHttpsRedirection()` i `Program.cs` |
| Nedgradering til http | HSTS | `UseHsts()` i `Program.cs` (kun utenfor Development) |

---

## 2. Svakheter i dagens oppsett (kun ok lokalt)

| Svakhet | Hvor i dag | Risiko i produksjon |
|---|---|---|
| Database-passord i klartekst | `Utlaan.Web/appsettings.json` og `docker-compose.yaml` | Alle med tilgang til repoet kan lese det. |
| SuperAdmin-passord i klartekst | `Utlaan.Web/appsettings.Development.json` (`Admin123!`) | Svakt og offentlig kjent passord. |
| pgAdmin-passord | `docker-compose.yaml` (`admin`) | Full tilgang til databasen. |
| Simulert e-post | Identity UI viser bekreftelseslenken direkte | Hvem som helst kan bekrefte en hvilken som helst e-post. |
| Utviklersertifikat | `dotnet dev-certs` | Gjelder bare `localhost` på én PC. |
| Database-port åpen | `docker-compose.yaml` (`5432:5432`) | Databasen kan nås direkte utenfra. |
| Ingen låsing ved feil passord | Identity-standard ikke slått på for innlogging | Åpner for gjetting av passord (brute force). |

> **Viktig:** Alt som en gang har ligget i Git, ligger i historikken for alltid.
> Passord som har vært i repoet må derfor regnes som lekket og byttes før produksjon.

---

## 3. Slik skal det gjøres i en bedrift

### 3.1 Passord og hemmeligheter – aldri i koden

Koden trenger **ingen endring**. `builder.Configuration` leser fra flere kilder, og den siste vinner.
Man fjerner bare passordene fra `appsettings` og legger dem et sikrere sted:

| Miljø | Hvor hemmelighetene ligger |
|---|---|
| Utvikling (egen PC) | **User Secrets** – fil i brukermappen, utenfor prosjektet |
| Server med Docker | **Miljøvariabler** fra en `.env`-fil som bare finnes på serveren, eller **Docker secrets** |
| Sky (Azure o.l.) | **Key Vault** – kryptert, tilgangsstyrt og logget |

**Utvikling – User Secrets:**

```powershell
dotnet user-secrets init --project Utlaan.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=utlaan;Username=utlaan;Password=..." --project Utlaan.Web
dotnet user-secrets set "SeedAdmin:Email" "admin@firma.no" --project Utlaan.Web
dotnet user-secrets set "SeedAdmin:Password" "..." --project Utlaan.Web
```

**Server – miljøvariabler** (`:` skrives som `__`):

```
ConnectionStrings__DefaultConnection=Host=db;Database=utlaan;Username=utlaan_app;Password=...
SeedAdmin__Email=admin@firma.no
SeedAdmin__Password=...
POSTGRES_PASSWORD=...
```

`docker-compose.yaml` henter dem fra `.env`:

```yaml
services:
  web:
    env_file: .env
  db:
    environment:
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
```

Og `.env` legges i `.gitignore`:

```
.env
```

### 3.2 HTTPS med ekte sertifikat

- Bruk et ekte domene (f.eks. `utlan.firma.no`).
- Sett en **reverse proxy** foran appen – f.eks. **Traefik** eller **Caddy** – som henter og fornyer
  gratis sertifikater fra **Let's Encrypt** automatisk.
- Alternativt: skytjeneste (f.eks. Azure App Service) som ordner HTTPS for domenet.
- Behold `UseHttpsRedirection()` og `UseHsts()`.

### 3.3 Database

- **Ikke åpne port 5432 mot internett.** Fjern `ports:` på `db` i compose; appen når databasen via Docker-nettverket (`Host=db`).
- Egen databasebruker for appen (`utlaan_app`) med bare de rettighetene den trenger – ikke superbruker.
- Sterkt, unikt passord per miljø.
- Automatisk **backup** av databasen, og test at gjenoppretting virker.
- pgAdmin skal **ikke** kjøre i produksjon (eller bare bak VPN/innlogging).

### 3.4 E-post

- Bytt simulert bekreftelse med en ekte e-posttjeneste (f.eks. SendGrid, Mailgun eller bedriftens SMTP).
- Implementer `IEmailSender` og registrer den i `Program.cs`. Da forsvinner den direkte bekreftelseslenken.
- Legg API-nøkkelen til e-posttjenesten i hemmelighetene (punkt 3.1), ikke i koden.

### 3.5 Innlogging

- Slå på **låsing etter feil passord** (`lockoutOnFailure: true` i Login, og `options.Lockout` i `Program.cs`).
- Vurder **tofaktorautentisering** (2FA) for Admin og SuperAdmin – Identity støtter det.
- Strengere passordkrav (f.eks. minst 12 tegn).
- SuperAdmin-kontoen skal ha et langt, unikt passord som bare få kjenner.

### 3.6 Drift og overvåking

- **Logging** av innlogginger, feilede forsøk og admin-handlinger (hvem endret hva, når).
- Ikke vis detaljerte feilmeldinger til brukere i produksjon (`UseExceptionHandler` – er allerede satt opp utenfor Development).
- Hold .NET, NuGet-pakker og Docker-images **oppdatert** (sikkerhetsfikser).
- Kjør med `ASPNETCORE_ENVIRONMENT=Production`.

---

## 4. Sjekkliste før produksjon

- [ ] Alle passord fjernet fra `appsettings*.json` og `docker-compose.yaml`
- [ ] Hemmeligheter i miljøvariabler / Key Vault, `.env` i `.gitignore`
- [ ] Alle passord som har vært i Git er byttet
- [ ] Ekte domene og HTTPS-sertifikat (Let's Encrypt via Traefik/Caddy)
- [ ] Port 5432 ikke åpen utad, pgAdmin ikke i produksjon
- [ ] Egen databasebruker med begrensede rettigheter
- [ ] Backup av database satt opp og testet
- [ ] Ekte e-posttjeneste for bekreftelse
- [ ] Låsing ved feil passord slått på, vurder 2FA for admin
- [ ] Sterkt passord på SuperAdmin
- [ ] `ASPNETCORE_ENVIRONMENT=Production`
- [ ] Logging av admin-handlinger og innlogginger
- [ ] Pakker og images oppdatert
