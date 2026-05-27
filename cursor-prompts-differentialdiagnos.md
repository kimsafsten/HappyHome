# Cursor-prompts — Differentialdiagnos (Happy Home)

Klistra in en prompt i taget. Vänta tills Cursor är klar och du har granskat resultatet innan du går vidare.

---

## Steg 1 — Projektanalys

**Syfte:** Låt Cursor läsa in sig på koden innan den rör någonting. Inga ändringar görs i detta steg.

**Cursor ska:**
- Läsa relevanta befintliga filer
- Sammanfatta sin förståelse av systemet
- Identifiera exakt var featuren ska koppla in

**Cursor ska INTE:**
- Skriva någon kod
- Föreslå refactoring av befintlig kod
- Göra antaganden utan att ha läst filerna

---

### 📋 Prompt 1 — Läs in systemet

```
Läs följande filer och ge en kort sammanfattning av varje. 
Skriv INGEN kod — detta är ett analyssteg.

Filer att läsa:
- HappyHome.Core/Models/DiagnosForslag.cs
- HappyHome.Infrastructure/HappyHomeDbContext.cs
- HappyHome.Api/Controllers/ (lista filer och läs en befintlig controller som exempel på struktur)
- HappyHome.Web/src/pages/terapeut/AiDiagnos.jsx
- HappyHome.Web/src/pages/terapeut/Konsultation.jsx
- HappyHome.Web/src/api/ (lista filer och läs en befintlig api-modul som exempel)

För varje fil, svara på:
1. Vad gör den?
2. Vad är relevant för differentialdiagnos-featuren?

Avsluta med: "Jag är redo att implementera. Väntar på nästa instruktion."
```

---

## Steg 2 — Service-lager (backend)

**Syfte:** Skapa ett tunt abstraktionslager för AI-logiken. Interface + stub-implementation. Ingen controller-kod ännu.

**Cursor ska:**
- Skapa ett interface `IAiDiagnosService` i `HappyHome.Core`
- Skapa en stub-implementation `StubAiDiagnosService` i `HappyHome.Api` (eller `HappyHome.Infrastructure`)
- Stubben ska returnera tre hårdkodade/deterministiska förslag

**Cursor ska INTE:**
- Registrera servicen i `Program.cs` (det är steg 3)
- Skapa controllers (det är steg 4)
- Använda något externt API
- Inkludera personnummer, namn eller klientId i inputmodellen

---

### 📋 Prompt 2a — Skapa interface

```
Vi implementerar differentialdiagnos-stöd i Happy Home.

Skapa ett interface IAiDiagnosService i HappyHome.Core.
Placera det i en lämplig mapp (t.ex. Interfaces/ eller Services/).

Interfacet ska ha EN metod:
- Tar emot: terapiTyp (TerapiTyp enum), symptom (string), bakgrund (string)
- Returnerar: en lista med DiagnoskForslagResultat — en ny enkel record/klass med tre fält: 
  Diagnos (string), Sannolikhet (int, 0–100), Motivering (string)
- Metoden ska vara async och returnera Task<List<DiagnosForslagResultat>>

DiagnosForslagResultat ska också skapas i HappyHome.Core (t.ex. i en Models/ eller DTOs/-mapp).

Visa din plan innan du skriver koden.
Skriv INTE implementationen ännu — bara interfacet och result-klassen.
```

---

### 📋 Prompt 2b — Skapa stub-implementation

```
Nu ska vi skapa stub-implementationen av IAiDiagnosService.

Skapa klassen StubAiDiagnosService i HappyHome.Api/Services/ (skapa mappen om den inte finns).

Krav:
- Implementerar IAiDiagnosService
- Returnerar alltid exakt tre DiagnosForslagResultat
- Förslagen ska vara rimliga och variera beroende på vilket TerapiTyp som skickas in
  (t.ex. olika förslag för Individualterapi vs Familjeterapi vs Beroendetrapi)
- Sannolikheterna ska summera till ungefär 100 och vara sorterade fallande
- Ingen slumpmässighet — deterministiska svar gör det enklare att testa manuellt
- Metoden är async men behöver inte göra något faktiskt async-arbete 
  (använd Task.FromResult eller await Task.CompletedTask)

Visa din plan och de förslag du tänker hårdkoda för varje terapityp 
innan du skriver koden. Vänta på godkännande.
```

---

## Steg 3 — Registrering i Program.cs

**Syfte:** Koppla in den nya servicen i dependency injection-containern. Liten och avgränsad ändring.

**Cursor ska:**
- Registrera `StubAiDiagnosService` som implementation av `IAiDiagnosService`
- Välja rätt lifetime (Scoped eller Transient passar för en stub)

**Cursor ska INTE:**
- Ändra något annat i `Program.cs`
- Röra CORS, auth eller andra middleware-inställningar

---

### 📋 Prompt 3 — Registrera service

```
Registrera den nya IAiDiagnosService i Program.cs i HappyHome.Api.

Läs Program.cs först och hitta den sektion där andra services registreras.
Lägg till registreringen på ett ställe som är konsekvent med hur befintliga services registreras.

Använd Scoped lifetime: builder.Services.AddScoped<IAiDiagnosService, StubAiDiagnosService>();

Ändra INGENTING annat i filen.
Visa exakt vilken rad du lägger till och precis var i filen innan du gör ändringen.
```

---

## Steg 4 — Controller och endpoints (backend)

**Syfte:** Exponera två endpoints: en POST som genererar och sparar tre förslag, en GET som hämtar sparade förslag för en konsultation.

**Cursor ska:**
- Skapa en ny controller (eller utöka befintlig om en `DiagnosForslagController` redan finns)
- Implementera `POST /api/konsultationer/{id}/diagnosforslag`
- Implementera `GET /api/konsultationer/{id}/diagnosforslag`
- Använda `[Authorize(Roles = "Terapeut,Admin")]` på båda
- Mappa `DiagnosForslagResultat` → `DiagnosForslag`-entitet och spara alla tre i databasen

**Cursor ska INTE:**
- Ändra `DiagnosForslag`-modellen
- Skapa nya tabeller eller migreringar
- Lägga till logik i `Program.cs`
- Returnera patientens namn, personnummer eller klientId i svaret

---

### 📋 Prompt 4a — Skapa POST-endpoint

```
Vi ska skapa en ny endpoint i Happy Home-backendet.

Uppgift: Skapa POST /api/konsultationer/{id}/diagnosforslag

Läs först:
- Den befintliga konsultation-controllern (eller hur Konsultation hanteras i API:t)
- HappyHome.Core/Models/DiagnosForslag.cs
- HappyHome.Infrastructure/HappyHomeDbContext.cs

Endpointen ska:
1. Ta emot konsultationens id som route-parameter
2. Hämta konsultationen från databasen (behöver symptom, bakgrund och terapiTyp)
3. Returnera 404 om konsultationen inte finns
4. Anropa IAiDiagnosService med symptom, bakgrund och terapiTyp
5. Mappa de tre resultaten till DiagnosForslag-entiteter med rätt KonsultationId
6. Spara alla tre till databasen via DbContext
7. Returnera de tre sparade förslagen som JSON

Säkerhet:
- [Authorize(Roles = "Terapeut,Admin")] på endpointen
- Returnera INTE personnummer, klientens namn eller andra personuppgifter i svaret

Visa din plan och hur du tänker mappa DiagnosForslagResultat → DiagnosForslag 
innan du skriver koden. Vänta på godkännande.
```

---

### 📋 Prompt 4b — Skapa GET-endpoint

```
Lägg till en GET-endpoint i samma controller som POST-endpointen vi just skapade.

Uppgift: GET /api/konsultationer/{id}/diagnosforslag

Endpointen ska:
1. Ta emot konsultationens id som route-parameter
2. Hämta alla DiagnosForslag för den konsultationen från databasen
3. Returnera dem sorterade på Sannolikhet fallande (högst sannolikhet först)
4. Returnera tom lista (200 OK) om inga förslag finns — inte 404

Säkerhet:
- [Authorize(Roles = "Terapeut,Admin")] 

Ändra INGENTING annat i controllern.
Visa vilken kod du lägger till och var.
```

---

## Steg 5 — Manuellt test av backend

**Syfte:** Verifiera att backend fungerar innan vi rör frontend. Fånga upp fel tidigt.

**Cursor ska:**
- Ge instruktioner för hur du testar med ett HTTP-verktyg (Swagger, REST Client eller curl)
- Visa exakt vilka anrop att göra och vad förväntat svar är

**Cursor ska INTE:**
- Skriva några automatiserade tester (det är ett separat beslut)
- Ändra något i koden

---

### 📋 Prompt 5 — Testinstruktioner för backend

```
Backendens nya endpoints är på plats. Hjälp mig verifiera dem manuellt.

Skriv INGEN kod. Ge mig istället steg-för-steg-instruktioner för att testa med Swagger 
(http://localhost:5189/swagger) eller ett valfritt HTTP-verktyg.

Jag behöver:
1. Hur jag loggar in och får en JWT-token som terapeut (epost: terapeut@happyhome.se, lösen: Demo123!)
2. Hur jag anropar POST /api/konsultationer/{id}/diagnosforslag
   — vilket konsultations-id ska jag använda? (tips: återställ databasen med dev/reset och kolla vad som finns)
3. Vad jag förväntar mig se i svaret (antal förslag, fälten)
4. Hur jag anropar GET /api/konsultationer/{id}/diagnosforslag och verifierar att de sparades
5. Vad som ska hända om jag anropar utan token (ska ge 401)

Håll instruktionerna enkla och konkreta.
```

---

## Steg 6 — Frontend: API-lager

**Syfte:** Skapa axios-anropen mot de nya endpointsen. Håll det tunt — ingen UI-logik här.

**Cursor ska:**
- Skapa eller utöka en fil i `HappyHome.Web/src/api/`
- Exportera två funktioner: en för POST och en för GET
- Följa samma mönster som befintliga api-moduler i projektet

**Cursor ska INTE:**
- Ändra några React-komponenter ännu
- Lägga till felhantering utöver det som är standard i projektet
- Skapa egna axios-instanser (använd den befintliga)

---

### 📋 Prompt 6 — Skapa API-modul i frontend

```
Vi ska lägga till axios-anrop för differentialdiagnos i React-appen.

Läs först alla filer i HappyHome.Web/src/api/ för att förstå hur befintliga moduler är strukturerade 
(namnkonventioner, hur axios-instansen används, hur funktioner exporteras).

Skapa sedan en ny fil: HappyHome.Web/src/api/diagnosforslag.js

Filen ska exportera två funktioner som följer samma mönster som resten av api/-mappen:

1. hämtaDiagnosforslag(konsultationId) 
   → GET /api/konsultationer/{konsultationId}/diagnosforslag

2. genereraDiagnosforslag(konsultationId)
   → POST /api/konsultationer/{konsultationId}/diagnosforslag
   → Ingen request body behövs

Ändra INGENTING i befintliga filer.
Visa hur de andra api-modulerna ser ut och hur din nya fil kommer följa samma mönster 
innan du skriver koden.
```

---

## Steg 7 — Frontend: UI-komponenter

**Syfte:** Uppdatera React-vyerna så terapeuten kan se och trigga AI-förslag.

> ⚠️ Detta är det steg med störst risk för oönskade ändringar. Var extra tydlig med vad som INTE ska röras.

Dela upp i två separata prompts: en för `AiDiagnos.jsx` och en för `Konsultation.jsx`.

**Cursor ska:**
- Uppdatera `AiDiagnos.jsx` för att visa tre förslag med sannolikhet och motivering
- Lägga till en tydlig disclaimer-text i `AiDiagnos.jsx`
- Lägga till en knapp i `Konsultation.jsx` som triggar POST-anropet

**Cursor ska INTE:**
- Ändra routing i `App.jsx`
- Ändra `AuthContext` eller autentiseringsflödet
- Refactorera befintlig layout eller styling
- Lägga till nya npm-paket
- Röra andra sidor eller komponenter

---

### 📋 Prompt 7a — Uppdatera AiDiagnos.jsx

```
Vi ska uppdatera AiDiagnos.jsx för att visa differentialdiagnos-förslag.

Läs AiDiagnos.jsx och beskriv vad den gör idag innan du föreslår ändringar.

Sedan vill jag att du uppdaterar komponenten så att den:
1. Tar emot en lista med diagnosförslag som prop (eller hämtar dem via React Query/useEffect — 
   välj det mönster som redan används i projektet)
2. Visar tre kort, ett per förslag, med:
   - Diagnosnamn
   - Sannolikhet i procent (t.ex. som en badge)
   - Motiveringstext
   - Korten ska sorteras med högst sannolikhet först
3. Alltid visar en disclaimer-text (synlig, inte döljas):
   "OBS: Detta är AI-baserat beslutsstöd. Terapeuten ansvarar alltid för diagnos och behandlingsbeslut."
4. Visar ett laddningstillstånd medan data hämtas
5. Visar ett felmeddelande om hämtningen misslyckas

Ändra INTE:
- Filens routing eller hur den länkas in
- Andra komponenter
- Tailwind-klasser som inte hör till de nya elementen

Visa din plan för hur komponenten kommer se ut (gärna som pseudokod eller beskrivning) 
och exakt vilka rader du ändrar/lägger till, innan du skriver koden.
```

---

### 📋 Prompt 7b — Uppdatera Konsultation.jsx

```
Vi ska lägga till en knapp i Konsultation.jsx som låter terapeuten hämta AI-diagnosförslag.

Läs Konsultation.jsx och beskriv vad den gör idag innan du föreslår ändringar.

Lägg sedan till:
1. En knapp med texten "Hämta AI-förslag" (eller liknande)
   - Knappen ska anropa genereraDiagnosforslag(konsultationId) från api/diagnosforslag.js
   - Knappen ska visa "Hämtar..." och vara inaktiv medan anropet pågår
   - Vid fel: visa ett enkelt felmeddelande intill knappen
   - Vid lyckat anrop: uppdatera state så att förslagen visas (antingen via AiDiagnos-komponenten 
     eller direkt i denna komponent — välj det som passar bäst med nuvarande struktur)

2. Placera knappen på ett logiskt ställe i formuläret — efter symptom/bakgrund-fälten, 
   innan (eller intill) en eventuell spara-knapp

Ändra INTE:
- Befintliga formulärfält
- Befintlig sparlogik för konsultationen
- Routing eller navigation
- Andra komponenter

Visa exakt vilka rader du lägger till och var de placeras, innan du skriver koden.
```

---

## Steg 8 — Verifiering end-to-end

**Syfte:** Gå igenom hela flödet som terapeut och bekräfta att allt hänger ihop.

**Cursor ska:**
- Ge en checklista för manuell testning
- Identifiera potentiella edge cases att kontrollera

**Cursor ska INTE:**
- Ändra någon kod i detta steg

---

### 📋 Prompt 8 — Verifieringschecklista

```
Implementationen är klar. Hjälp mig verifiera allt end-to-end.

Skriv INGEN kod. Ge mig en konkret checklista att bocka av manuellt i webbläsaren.

Checklistan ska täcka:

Förberedelse:
- Återställ databasen (dev/reset)
- Starta API på localhost:5189 och React på localhost:5173

Gå igenom som terapeut (terapeut@happyhome.se / Demo123!):
- Kan logga in
- Kan navigera till en konsultation
- Kan se "Hämta AI-förslag"-knappen
- Knappen visar laddningstillstånd när den klickas
- Tre förslag visas efter anropet
- Varje förslag har diagnosnamn, sannolikhet och motivering
- Förslagen är sorterade med högst sannolikhet först
- Disclaimer-texten syns alltid

Edge cases:
- Vad händer om API:t är nere? (stäng av dotnet run och testa)
- Kan man klicka knappen flera gånger? Vad händer?
- Vad händer om man besöker sidan som klient istället för terapeut?

Avsluta med: "Finns det något i implementationen du vill att jag ska förbättra?"
```

---

## Snabbreferens — steg och ordning

| Steg | Vad | Filer som påverkas |
|------|-----|--------------------|
| 1 | Analys — ingen kod | (läsning) |
| 2a | Interface + result-klass | `HappyHome.Core` |
| 2b | Stub-implementation | `HappyHome.Api/Services/` |
| 3 | Registrering DI | `HappyHome.Api/Program.cs` |
| 4a | POST-endpoint | Controller i `HappyHome.Api` |
| 4b | GET-endpoint | Controller i `HappyHome.Api` |
| 5 | Manuellt test backend | — |
| 6 | API-modul React | `HappyHome.Web/src/api/diagnosforslag.js` |
| 7a | UI — AiDiagnos.jsx | `HappyHome.Web/src/pages/terapeut/AiDiagnos.jsx` |
| 7b | UI — Konsultation.jsx | `HappyHome.Web/src/pages/terapeut/Konsultation.jsx` |
| 8 | Verifiering — ingen kod | — |
