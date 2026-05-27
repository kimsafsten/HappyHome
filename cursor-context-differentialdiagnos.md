# Cursor-kontext — Differentialdiagnos (Happy Home)

Använd den här filen som kontext när du implementerar differentialdiagnos-featuren.

---

## Vad ska byggas

AI-stödet ska returnera **tre rankade diagnosförslag** (istället för ett) per konsultation, med sannolikhet och motivering. Terapeuten ser förslagen, väljer om de ska sparas, och ansvarar alltid själv för diagnos.

---

## Befintligt system att känna till

- **Stack:** ASP.NET Core Web API (.NET 8) + React 19 + Vite + Tailwind
- **Auth:** JWT, roller: `Klient | Terapeut | Admin`
- **Modellen `DiagnosForslag` finns redan** i `HappyHome.Core` och behöver inte ändras:
  - Fält: `Id`, `KonsultationId`, `Diagnos`, `Sannolikhet` (int 0–100), `Motivering`, `Rekommendation`, `Skapad`
- **`AiDiagnos.jsx` och `Konsultation.jsx` finns** i `HappyHome.Web/src/pages/terapeut/`
- **DbSet:** `DiagnosForslag` finns i `HappyHomeDbContext`
- **Befintlig namnkonvention:** Svenska modellnamn, engelska tekniska namn

---

## Vad som ska skapas/ändras

### Backend — två nya saker

**1. `IAiDiagnosService` + implementation**
- Interface med en metod: tar emot symptom + bakgrund + terapiTyp, returnerar lista med tre förslag
- I detta steg: stubba med hårdkodade/slumpmässiga förslag — **ingen riktig AI-tjänst**
- Registreras som `scoped` i `Program.cs`

**2. Endpoint i controller (ny eller utbyggd)**
- `POST /api/konsultationer/{id}/diagnosforslag`
  - Kräver `[Authorize(Roles = "Terapeut,Admin")]`
  - Hämtar konsultationen (symptom, bakgrund, terapiTyp)
  - Anropar `IAiDiagnosService`
  - Sparar tre `DiagnosForslag`-poster i databasen
  - Returnerar de tre förslagen
- `GET /api/konsultationer/{id}/diagnosforslag`
  - Returnerar sparade förslag för en konsultation, sorterade på `Sannolikhet` DESC

---

### Frontend — tre ändringar

**1. `api/diagnosforslag.js`** (ny eller uppdaterad fil)
- Axios-anrop mot de två nya endpointsen ovan

**2. `AiDiagnos.jsx`**
- Visa tre förslag som kort/lista
- Varje kort: diagnosnamn, sannolikhet (badge med %), motivering
- Alltid synlig disclaimer: *"AI-baserat beslutsstöd — terapeuten ansvarar för diagnos"*
- Knapp: "Spara förslag till konsultation"

**3. `Konsultation.jsx`**
- Knapp "Hämta AI-förslag" triggar POST-endpointen
- Laddningsindikator under anrop
- Felmeddelande om anropet misslyckas

---

## Dataflöde (kort)

```
Terapeut klickar → POST /api/konsultationer/{id}/diagnosforslag
  → Backend hämtar konsultation
  → IAiDiagnosService.HämtaFörslag(symptom, bakgrund, terapiTyp)
  → Returnerar lista<DiagnosFörslag> (3 st)
  → Sparas i DB
  → Returneras till React
  → Visas som tre kort med disclaimer
```

**AI-stubben tar emot** (ingen PII):
```json
{ "terapiTyp": "Individualterapi", "symptom": "...", "bakgrund": "..." }
```

**AI-stubben returnerar:**
```json
[
  { "diagnos": "...", "sannolikhet": 72, "motivering": "..." },
  { "diagnos": "...", "sannolikhet": 18, "motivering": "..." },
  { "diagnos": "...", "sannolikhet": 10, "motivering": "..." }
]
```

---

## Regler att respektera

- Tre förslag alltid — aldrig fler, aldrig färre
- Terapeuten måste aktivt spara — inga automatiska insättningar
- Endpointen kräver terapeut/admin-roll
- Personnummer och namn skickas **aldrig** till AI-tjänsten
- Disclaimer ska alltid synas — inte döljas
- Gamla `DiagnosForslag`-poster raderas inte om man kör ett nytt anrop — historiken bevaras

---

## Filer att titta på först

```
HappyHome.Core/Models/DiagnosForslag.cs
HappyHome.Infrastructure/HappyHomeDbContext.cs
HappyHome.Api/Controllers/         ← se hur befintliga controllers är strukturerade
HappyHome.Web/src/pages/terapeut/AiDiagnos.jsx
HappyHome.Web/src/pages/terapeut/Konsultation.jsx
HappyHome.Web/src/api/             ← se befintliga axios-moduler
```
