# Cursor-prompts — Saknade förutsättningar (kör dessa FÖRE steg 2a)

Analysen visade att DiagnosForslag inte finns som entitet i koden ännu.
Dessa tre prompts måste köras i ordning innan implementationen kan fortsätta.

---

## Steg 1b — Skapa domänmodellen DiagnosForslag

**Syfte:** Skapa C#-klassen som representerar ett AI-diagnosförslag. 
Inget annat ändras i detta steg.

**Cursor ska:**
- Skapa `DiagnosForslag.cs` i `HappyHome.Core/Models/`
- Följa samma stil som befintliga modeller (t.ex. `Konsultation.cs`)

**Cursor ska INTE:**
- Ändra `HappyHomeDbContext`
- Skapa migrations
- Ändra `Konsultation.cs` eller ta bort fältet `Diagnosförslag` som redan finns

---

### 📋 Prompt 1b — Skapa DiagnosForslag.cs

```
Läs ett par befintliga modeller i HappyHome.Core/Models/ 
(t.ex. Konsultation.cs och ett till) för att förstå konventionerna.

Skapa sedan HappyHome.Core/Models/DiagnosForslag.cs med följande fält:
- Id (int)
- KonsultationId (int) — foreign key till Konsultation
- Diagnos (string) — diagnosnamnet
- Sannolikhet (int) — heltal 0–100
- Motivering (string) — kort fritext
- Rekommendation (string, nullable) — valfritt fält
- Skapad (DateTime)

Inkludera en navigation property tillbaka till Konsultation (Konsultation? Konsultation).

Följ exakt samma kodstil (using-statements, namespace, property-syntax) 
som de befintliga modellerna du läser.

Ändra INGA andra filer.
Visa hur en befintlig modell ser ut och hur din nya fil kommer följa samma mönster 
innan du skriver koden.
```

---

## Steg 1c — Lägg till DiagnosForslag i DbContext

**Syfte:** Registrera den nya entiteten i EF Core så att databasen vet om den.

**Cursor ska:**
- Lägga till `DbSet<DiagnosForslag>` i `HappyHomeDbContext`
- Konfigurera relationen Konsultation → många DiagnosForslag i `OnModelCreating`
- Följa samma konfigurationsstil som övriga relationer i filen

**Cursor ska INTE:**
- Ta bort eller ändra befintliga DbSet eller konfigurationer
- Skapa migrationen (det är nästa steg)
- Ändra `Konsultation.cs` — vi lägger INTE till en navigation collection där om det inte redan finns

---

### 📋 Prompt 1c — Uppdatera HappyHomeDbContext

```
Läs HappyHomeDbContext.cs noggrant, särskilt hur befintliga relationer 
konfigureras i OnModelCreating.

Gör sedan två avgränsade tillägg:

1. Lägg till ett nytt DbSet efter de befintliga:
   public DbSet<DiagnosForslag> DiagnosForslag => Set<DiagnosForslag>();

2. Konfigurera relationen i OnModelCreating:
   - En Konsultation kan ha många DiagnosForslag
   - Foreign key: DiagnosForslag.KonsultationId
   - Vid radering av Konsultation: Restrict (ingen cascade delete — vi raderar aldrig data)
   - Sätt en maxlängd på Diagnos (t.ex. 200 tecken) och Motivering (t.ex. 500 tecken)
     — följ hur andra strängar begränsas i filen

Visa exakt vilka rader du lägger till och var i filen de placeras.
Ändra INGENTING annat i filen.
```

---

## Steg 1d — Skapa EF-migration

**Syfte:** Generera och applicera en databasmigration för den nya tabellen.

**Cursor ska:**
- Ge kommandot för att skapa migrationen
- Ge kommandot för att applicera den mot LocalDB
- Förklara vad migrationen förväntas innehålla

**Cursor ska INTE:**
- Redigera migrations-filen manuellt
- Ändra seed-data
- Göra något med frontend

---

### 📋 Prompt 1d — Skapa och kör migration

```
DbContext är uppdaterad med DiagnosForslag. 
Nu ska vi skapa och köra en EF Core-migration.

Skriv INGEN kod — ge mig istället de exakta kommandona att köra i terminalen.

Jag behöver:
1. Kommandot för att skapa migrationen med namnet "AddDiagnosForslagEntity"
   (kör från projektets rot eller ange rätt --project och --startup-project)
2. Kommandot för att applicera migrationen mot databasen
3. En beskrivning av vad du förväntar dig att migrations-filen ska innehålla 
   (vilken tabell, vilka kolumner, vilken foreign key)

Avsluta med: "Bekräfta att migrationen skapades utan fel 
och att dotnet ef database update gick igenom innan du fortsätter."
```

---

## Uppdaterad stegordning

Kör i denna ordning:

| Steg | Prompt | Status |
|------|--------|--------|
| 1 | Analys | ✅ Klar |
| **1b** | **Skapa DiagnosForslag.cs** | ← Härnäst |
| **1c** | **Uppdatera DbContext** | ← Efter 1b |
| **1d** | **Skapa + kör migration** | ← Efter 1c |
| 2a | Interface + result-klass | (original) |
| 2b | Stub-implementation | (original) |
| 3 | Registrering DI | (original) |
| 4a | POST-endpoint | (original) |
| 4b | GET-endpoint | (original) |
| 5 | Manuellt test backend | (original) |
| 6 | API-modul React | (original) |
| 7a | AiDiagnos.jsx | (original) |
| 7b | Konsultation.jsx | (original) |
| 8 | Verifiering | (original) |
