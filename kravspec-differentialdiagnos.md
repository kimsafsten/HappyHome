# Kravspecifikation — Differentialdiagnos (Happy Home)

**Feature:** Steg 2C utökning — AI-baserat differentialdiagnosstöd  
**Datum:** 2026-05-27  
**Status:** Planering  

---

## 1. Funktionsbeskrivning

### Syfte
Istället för att AI:n returnerar en enda diagnos ska systemet presentera **tre rankade diagnosförslag** med motivering. Syftet är att ge terapeuten ett bredare beslutsunderlag — inte att ersätta klinisk bedömning.

### Användarflöde (terapeutens perspektiv)

1. Terapeuten befinner sig i en pågående konsultation och har fyllt i symptom och bakgrund.
2. Terapeuten klickar på "Hämta AI-förslag" (eller liknande) i konsultationsvyn.
3. Systemet skickar konsultationsdata till AI-tjänsten.
4. Tre diagnosförslag visas, sorterade från högst till lägst sannolikhet.
5. Varje förslag visar: diagnosnamn, sannolikhetsprocent och en kort motivering.
6. En tydlig disclaimer visas: *"Detta är AI-baserat beslutsstöd. Terapeuten ansvarar alltid för diagnos och behandlingsbeslut."*
7. Terapeuten kan välja att spara förslagen kopplade till konsultationen, eller ignorera dem.

---

## 2. Kravspecifikation

### 2.1 Funktionella krav

**FR-01 — Tre diagnosförslag**  
Systemet ska alltid returnera exakt tre diagnosförslag per anrop. Om AI:n returnerar färre ska systemet fylla ut med platshållare eller visa ett felmeddelande.

**FR-02 — Sannolikhetsrankning**  
Förslagen ska rangordnas efter sannolikhet (högst först). Sannolikheten uttrycks som ett heltal 0–100 (procent).

**FR-03 — Motivering per förslag**  
Varje diagnosförslag ska innehålla en kort motivering (fritext, max ~200 tecken) som kopplar förslaget till de angivna symptomen/bakgrunden.

**FR-04 — Koppling till konsultation**  
DiagnosForslag-posterna sparas med en `KonsultationId`. Varje konsultation kan ha flera sparade förslag (ett anrop = tre nya poster).

**FR-05 — Terapeuten godkänner alltid**  
Ingen diagnos registreras automatiskt. Systemet sparar förslag enbart om terapeuten aktivt väljer att spara dem.

**FR-06 — Disclaimer synlig**  
UI:t ska alltid visa en tydlig disclaimer om att förslagen är AI-stöd och inte medicinsk diagnos. Disclaimern ska inte kunna stängas eller döljas.

**FR-07 — Historik**  
Terapeuten ska kunna se tidigare sparade DiagnosForslag för en konsultation.

---

### 2.2 Icke-funktionella krav

**NFR-01 — Svarstid**  
AI-anropet bör ge svar inom 5 sekunder under normala förhållanden. UI:t ska visa en laddningsindikator under väntetiden.

**NFR-02 — Säkerhet — ingen patientdata ut utan terapeut-autentisering**  
Endpointen som triggar AI-anropet ska kräva `[Authorize(Roles = "Terapeut,Admin")]`. Patientdata skickas aldrig från React direkt till ett externt AI-API — all AI-kommunikation sker server-side.

**NFR-03 — Spårbarhet**  
Varje anrop som genererar DiagnosForslag ska loggas (konsultationId, terapeutId, tidpunkt). Detta möjliggör revision om ett förslag ifrågasätts.

**NFR-04 — Graceful degradation**  
Om AI-tjänsten inte svarar eller returnerar ett fel ska systemet visa ett tydligt felmeddelande och låta terapeuten fortsätta konsultationen utan förslag.

**NFR-05 — Dataminimering**  
Endast nödvändig data skickas till AI-tjänsten: symptom, bakgrund och terapityp. Personnummer, namn och klientId skickas aldrig.

---

### 2.3 Begränsningar

- **Skoluppgift:** Ingen riktig AI-integration krävs — ett stubbat svar med tre fiktiva förslag räcker för demonstration.
- **Ingen ny modell:** `DiagnosForslag` finns redan i domänen. Modellen utökas minimalt (se dataflöde).
- **Ingen automatisk diagnossättning:** Systemet registrerar aldrig en diagnos utan explicit terapeutbeslut.
- **Ingen patientåtkomst till DiagnosForslag:** Klienter ser inte AI-förslag — bara sina signerade journalanteckningar.

---

### 2.4 Risker

| Risk | Sannolikhet | Konsekvens | Hantering |
|------|-------------|------------|-----------|
| Terapeuten litar blint på AI-förslag | Medel | Hög — patientsäkerhet | Tydlig disclaimer + terapeuten godkänner aktivt |
| AI-tjänsten är nere | Hög (stub/dev) | Låg | Graceful degradation, konsultationen fortsätter |
| Känslig patientdata läcker i AI-anrop | Låg | Mycket hög | Dataminimering, server-side-anrop, aldrig från React |
| Studenter feltolkar förslag som diagnos | Medel | Medel | Tydlig märkning och terminologi i UI |

---

## 3. Dataflöde

### 3.1 Input till AI-tjänsten

AI-tjänsten tar emot ett strukturerat objekt — **inga personidentifierare**:

```
{
  terapiTyp: "Individualterapi",   // enum-värde
  symptom: "...",                  // fritext från konsultationen
  bakgrund: "..."                  // fritext från konsultationen
}
```

### 3.2 Förväntad output från AI-tjänsten

AI-tjänsten returnerar en lista med tre förslag:

```
[
  {
    diagnos: "Generaliserat ångestsyndrom (GAD)",
    sannolikhet: 72,
    motivering: "Kronisk oro och sömnstörning stämmer väl med GAD-kriterierna."
  },
  {
    diagnos: "Egentlig depression",
    sannolikhet: 18,
    motivering: "Nedstämdhet och energibrist kan indikera depression, men saknar fler kärnkriterier."
  },
  {
    diagnos: "Stressreaktion/utmattning",
    sannolikhet: 10,
    motivering: "Yttre belastningsfaktorer nämns men är inte tillräckliga för primärdiagnos."
  }
]
```

### 3.3 Lagring

Varje förslag sparas som en `DiagnosForslag`-post i databasen:

| Fält | Innehåll |
|------|----------|
| KonsultationId | Kopplad konsultation |
| Diagnos | Diagnosnamn (sträng) |
| Sannolikhet | 0–100 (int) |
| Motivering | Kort fritext |
| Rekommendation | Kan lämnas tom i detta steg |
| Skapad | Tidsstämpel |

Modellen `DiagnosForslag` är redan definierad i systemet och behöver **inte ändras**.

---

## 4. Arkitektur — vad påverkas

### Backend

| Komponent | Förändring |
|-----------|------------|
| `DiagnosForslagController` (ny eller utbyggd) | Ny endpoint: `POST /api/konsultationer/{id}/diagnosforslag` — tar emot konsultationsId, hämtar konsultationsdata, anropar AI-stub, sparar och returnerar tre förslag |
| `IAiDiagnosService` (ny interface + implementation) | Ansvarar för att bygga AI-prompt och tolka svar. I detta steg: returnerar stubbed data. Gör det enkelt att byta till riktigt API senare |
| `DiagnosForslagController` GET | `GET /api/konsultationer/{id}/diagnosforslag` — returnerar sparade förslag för en konsultation |

### Frontend

| Komponent | Förändring |
|-----------|------------|
| `AiDiagnos.jsx` (finns redan) | Uppdateras för att visa tre kort istället för ett. Varje kort: diagnosnamn, sannolikhetsbadge, motiveringstext |
| `Konsultation.jsx` (finns redan) | Knapp för att trigga AI-förslag kopplas till ny endpoint |
| Ny komponent: `DiagnoskortLista` | Renderar de tre förslagen med ranking och disclaimer |
| `api/diagnosforslag.js` (ny eller utbyggd) | Axios-anrop mot ny backend-endpoint |

### Inga förändringar behövs i
- Domänmodellen `DiagnosForslag` (befintlig räcker)
- Auth-flödet
- Journalmodulen
- Klientvyer

---

## 5. Acceptanskriterier (definition of done)

- [ ] Terapeuten kan klicka "Hämta AI-förslag" i konsultationsvyn
- [ ] Tre förslag visas, sorterade efter sannolikhet
- [ ] Varje förslag har diagnosnamn, procent och motivering
- [ ] Disclaimer är alltid synlig i UI
- [ ] Förslagen sparas i databasen vid bekräftelse
- [ ] Tidigare sparade förslag kan visas
- [ ] Om AI-tjänsten fallerar visas ett vänligt felmeddelande
- [ ] Endpointen kräver terapeut- eller admin-roll
- [ ] Ingen patientidentifierbar data ingår i AI-anropet
