# Sikkerhet – Utlånsprogram for velforeningen

Dette dokumentet beskriver hvilke sikkerhetstiltak appen har i dag, hvor de ligger i koden,
og hva som må endres før appen kan kjøres sikkert i en bedrift.

---

## 1. Sikkerhet i appen i dag

### Registrering og innlogging

| Tiltak | Hvor | Hvordan |
|---|---|---|
| Passord-hashing | ASP.NET Identity (innebygd) | `UserManager.CreateAsync` hasher passord med PBKDF2 + salt. Kun hashen lagres i `AspNetUsers.PasswordHash` – aldri klartekst. |
| Passordkrav | ASP.NET Identity (standard) | Minst 6 tegn, stor og liten bokstav, tall og spesialtegn. |
| Admin-godkjenning av nye brukere | `Areas/Identity/Pages/Account/Register.cshtml.cs` | Kontoen låses (`SetLockoutEndDateAsync(MaxValue)`) i det den opprettes. Ingen automatisk innlogging. |
| Godkjenne / deaktivere / aktivere | `Pages/Admin/Users.cshtml.cs` | Godkjenn fjerner sperren og lagrer `ApprovedAt`. Deaktiver sperrer kontoen igjen. |
| Utlogging ved deaktivering | `Pages/Admin/Users.cshtml.cs` | `UpdateSecurityStampAsync` gjør eksisterende innloggings-cookies ugyldige. |
| Innlogging avslører ikke kontoer | `Areas/Identity/Pages/Account/Login.cshtml.cs` | Feil e-post og feil passord gir samme melding. Status «venter / deaktivert» vises bare med riktig passord. |
| Personvernerklæring godtatt | `Register.cshtml.cs` + `Pages/Privacy.cshtml` | Må godtas aktivt før registrering. Tidspunktet lagres som claim `PrivacyAcceptedAt`. |
| Cookie-autentisering | `Program.cs` → `AddDefaultIdentity` | Identity lager en kryptert og signert cookie ved innlogging. |
| Utlogging | `Pages/Shared/_LoginPartial.cshtml` | Sletter innloggings-cookien. |

### Roller og tilgang

| Tiltak | Hvor | Hvordan |
|---|---|---|
| Roller: User, Admin, SuperAdmin | `Utlaan.Web/Data/Roles.cs` | Rollenavn samlet ett sted. |
| Nye brukere får rollen User | `Utlaan.Web/Data/AppUserManager.cs` | Overstyrer `CreateAsync` og legger til rollen automatisk. |
| SuperAdmin opprettes ved oppstart | `Utlaan.Web/Data/DbSeeder.cs` | Leser e-post og passord fra konfigurasjonen (`SeedAdmin`). |
| Bare Admin på adminsidene | `Program.cs` | Policy `AdminOnly` + `AuthorizeFolder("/Admin", "AdminOnly")`. |
| Innlogging kreves for å låne | `Program.cs` | `AuthorizeFolder("/Items")` og `AuthorizeFolder("/Loans")`. |
| Bare SuperAdmin endrer admin-roller | `Pages/Admin/EditUser.cshtml.cs` | `CanChangeAdmin` + `Forbid()` for vanlige admins. |
| Admin kan ikke låse seg selv ute | `Pages/Admin/EditUser.cshtml.cs`, `Users.cshtml.cs` | Kan ikke fjerne egen admin-rolle eller deaktivere seg selv; SuperAdmin må alltid være Admin. |

### Forretningsregler

| Tiltak | Hvor | Hvordan |
|---|---|---|
| Kan bare levere egne lån | `Utlaan.Core/LoanService.cs` → `ReturnAsync` | Sjekker at `loan.UserId` er innlogget bruker (admin kan levere alle). |
| Ingen dobbeltlån | `LoanService.cs` + `Data/ApplicationDbContext.cs` | Sjekk i koden **og** unik indeks på `Loans.ItemId` der `ReturnedAt IS NULL`. |
| E-post vises ikke til andre beboere | `Pages/Items/Index.cshtml` | Andre ser bare låners navn (dataminimering). |
| Regler er testet | `Utlaan.Tests/` | 14 enhetstester (utlån + datalagring), kjøres automatisk av GitHub Actions. |

### Datalagring (personvern)

| Tiltak | Hvor | Hvordan |
|---|---|---|
| Regelen for anonymisering | `Utlaan.Core/LoanRetention.cs` | Leverte lån eldre enn valgt periode får navnet byttet ut og koblingen til brukeren fjernet. Aktive lån røres aldri. |
| Innstillinger styrt av admin | `Data/RetentionSettings.cs` + `Pages/Admin/Retention` | Antall måneder (1–120) og automatisk av/på lagres i databasen – ingen kodeendring trengs. |
| Automatisk jobb | `Data/RetentionBackgroundService.cs` | Kjører ved oppstart og hver 24. time når automatikk er slått på. |
| Manuell kjøring og varsel | `Pages/Admin/Retention`, `Pages/Admin/Index` | Liste over lån som står for tur, knappen «Anonymiser nå», og varsel på adminsiden når automatikk er av. |
| Sletting av medlem | `Pages/Admin/Users.cshtml.cs` → `OnPostDeleteAsync` | Kun deaktiverte brukere uten aktive lån. Navnet byttes til «Tidligere medlem» på alle lån, deretter slettes kontoen. |
| Erklæringen stemmer med appen | `Pages/Shared/_PrivacyText.cshtml` | Lagringsperioden hentes fra innstillingene. |

### Beskyttelse mot vanlige angrep

| Angrep | Beskyttelse | Hvor |
|---|---|---|
| SQL-injeksjon | EF Core bruker alltid parametere | Alle databasekall |
| CSRF (falske skjema fra andre sider) | Anti-forgery-token på alle `<form method="post">` | Razor Pages (innebygd) |
| XSS (skadelig kode i tekst) | Razor HTML-koder all utdata med `@` automatisk | Alle `.cshtml`-filer |
| Ugyldig input | `[Required]`, `[EmailAddress]`, `[StringLength]`, `[Range]` + `ModelState.IsValid` | `InputModel` i alle skjemaer |
| Kartlegging av kontoer | Samme feilmelding for ukjent e-post og feil passord | `Login.cshtml.cs` |
| Avlytting | HTTPS + videresending fra http | `UseHttpsRedirection()` i `Program.cs` |
| Nedgradering til http | HSTS | `UseHsts()` i `Program.cs` (kun utenfor Development) |

---

## 2. Svakheter i dagens oppsett (kun ok lokalt)

| Svakhet | Hvor i dag | Risiko i produksjon |
|---|---|---|
| Database-passord i klartekst | `Utlaan.Web/appsettings.json` og `docker-compose.yaml` | Alle med tilgang til repoet kan lese det. |
| SuperAdmin-passord i klartekst | `Utlaan.Web/appsettings.Development.json` (`Admin123!`) | Svakt og offentlig kjent passord. |
| pgAdmin-passord | `docker-compose.yaml` (`admin`) | Full tilgang til databasen. |
| Utviklersertifikat | `dotnet dev-certs` | Gjelder bare `localhost` på én PC. |
| Database-port åpen | `docker-compose.yaml` (`5432:5432`) | Databasen kan nås direkte utenfra. |
| Ingen låsing ved mange feil passord | `Login.cshtml.cs` (`lockoutOnFailure: false`) | Åpner for gjetting av passord (brute force). |
| Glemt passord | Ingen e-posttjeneste | Brukeren må kontakte admin. |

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

`docker-compose.yaml` henter dem fra `.env`, og `.env` legges i `.gitignore`.

### 3.2 HTTPS med ekte sertifikat

- Bruk et ekte domene (f.eks. `utlan.firma.no`).
- Sett en **reverse proxy** foran appen – f.eks. **Traefik** eller **Caddy** – som henter og fornyer
  gratis sertifikater fra **Let's Encrypt** automatisk.
- Behold `UseHttpsRedirection()` og `UseHsts()`.

### 3.3 Database

- **Ikke åpne port 5432 mot internett.** Fjern `ports:` på `db` i compose; appen når databasen via Docker-nettverket (`Host=db`).
- Egen databasebruker for appen med bare de rettighetene den trenger.
- Automatisk **backup** av databasen, og test at gjenoppretting virker.
- pgAdmin skal **ikke** kjøre i produksjon (eller bare bak VPN).

### 3.4 E-post (valgfritt)

- En ekte e-posttjeneste (f.eks. SendGrid eller bedriftens SMTP) gjør det mulig å varsle brukeren
  når kontoen er godkjent, og å tilby «glemt passord».
- Implementer `IEmailSender` og registrer den i `Program.cs`. API-nøkkelen legges i hemmelighetene (3.1).

### 3.5 Innlogging

- Slå på **låsing etter mange feil passord** (`lockoutOnFailure: true` og `options.Lockout` i `Program.cs`).
  Merk: lockout brukes allerede til godkjenning, så midlertidig sperre må skilles fra «venter/deaktivert».
- Vurder **tofaktorautentisering** (2FA) for Admin og SuperAdmin – Identity støtter det.
- Strengere passordkrav (f.eks. minst 12 tegn).

### 3.6 Drift og overvåking

- **Logging** av innlogginger, feilede forsøk og admin-handlinger (godkjenning, deaktivering, rolleendringer).
- Ikke vis detaljerte feilmeldinger til brukere i produksjon (`UseExceptionHandler` – er satt opp utenfor Development).
- Hold .NET, NuGet-pakker og Docker-images **oppdatert**.
- Kjør med `ASPNETCORE_ENVIRONMENT=Production`.
- Bruk et Docker-image med tidssonedata (standard `aspnet`-image har det), ellers finner ikke appen `Europe/Oslo`.

---

## 4. Personvern (GDPR)

| Prinsipp | Status |
|---|---|
| Informasjon til brukeren | ✅ Personvernerklæring som må godtas før registrering |
| Dataminimering | ✅ Kun navn, e-post, passord-hash og lån. Andre beboere ser bare navn. |
| Dokumentasjon | ✅ Tidspunkt for godkjent erklæring og admin-godkjenning lagres |
| Lagringsbegrensning | ✅ Leverte lån anonymiseres etter perioden admin velger (automatisk eller manuelt) |
| Rett til sletting | ✅ Admin kan slette medlemmer som melder seg ut; navnet fjernes fra lånene |

---

## 5. Sjekkliste før produksjon

- [ ] Alle passord fjernet fra `appsettings*.json` og `docker-compose.yaml`
- [ ] Hemmeligheter i miljøvariabler / Key Vault, `.env` i `.gitignore`
- [ ] Alle passord som har vært i Git er byttet
- [ ] Ekte domene og HTTPS-sertifikat (Let's Encrypt via Traefik/Caddy)
- [ ] Port 5432 ikke åpen utad, pgAdmin ikke i produksjon
- [ ] Egen databasebruker med begrensede rettigheter
- [ ] Backup av database satt opp og testet
- [ ] Låsing ved mange feil passord, vurder 2FA for admin
- [ ] Sterkt passord på SuperAdmin
- [ ] Automatisk anonymisering slått på under **Admin → Datalagring** (eller fast rutine for manuell kjøring)
- [ ] `ASPNETCORE_ENVIRONMENT=Production`
- [ ] Logging av admin-handlinger og innlogginger
- [ ] Pakker og images oppdatert
