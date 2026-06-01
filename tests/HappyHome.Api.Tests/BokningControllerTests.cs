using System.Net;
using System.Net.Http.Json;
using HappyHome.Core.Enums;
using HappyHome.Core.Models;
using HappyHome.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace HappyHome.Api.Tests;

// Täcker BokningController som säkerhetsnät inför refaktorering till service-lager.
// Affärsreglerna (dubbelbokning, samma dag, specialisering, avbokning) testas i
// ApiIntegrationTests.cs — här täcker vi GET-kontrakt, happy-path POST, övriga
// statustransitioner och autentisering.
public class BokningControllerTests : IClassFixture<HappyHomeApiFactory>
{
    private readonly HappyHomeApiFactory _factory;
    private readonly HttpClient _client;

    public BokningControllerTests(HappyHomeApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateSeededClient();
    }

    private async Task ÅterställAsync()
    {
        var r = await _client.DeleteAsync("/api/dev/reset");
        r.EnsureSuccessStatusCode();
    }

    // ── GET /api/Bokning/klient/{klientId} ──────────────────────────────────

    [Fact]
    public async Task ForKlient_InkluderarTidsluckaOchTerapeut_IResponsen()
    {
        // Klientvyn visar "hos vem och när" — utan navigationsdatan är listan
        // meningslös för klienten och frontend måste göra extraanrop.
        await ÅterställAsync();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HappyHomeDbContext>();
        var bokning = db.Bokningar.First();

        var lista = await _client.GetFromJsonAsync<List<BokningDto>>(
            $"/api/Bokning/klient/{bokning.KlientId}", ApiJson.Options);

        Assert.NotNull(lista);
        Assert.NotEmpty(lista);
        var b = lista.First();
        Assert.NotNull(b.Tidslucka);
        Assert.NotNull(b.Tidslucka!.Terapeut);
    }

    [Fact]
    public async Task ForKlient_SorterarNyasteFörst()
    {
        // En klient vill se sina kommande/senaste bokningar överst, inte en
        // godtycklig ordning som varierar beroende på insert-ordning i databasen.
        await ÅterställAsync();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HappyHomeDbContext>();
        var klientId = db.Bokningar.First().KlientId;

        var lista = await _client.GetFromJsonAsync<List<BokningDto>>(
            $"/api/Bokning/klient/{klientId}", ApiJson.Options);

        Assert.NotNull(lista);
        if (lista.Count > 1)
        {
            for (int i = 0; i < lista.Count - 1; i++)
                Assert.True(lista[i].Tidslucka!.Start >= lista[i + 1].Tidslucka!.Start,
                    "Bokningarna ska vara sorterade nyast-först (fallande start).");
        }
    }

    // ── GET /api/Bokning/terapeut/{terapeutId} ──────────────────────────────

    [Fact]
    public async Task ForTerapeut_ReturnerarEndastEgenTerapeutsBokningar()
    {
        // En terapeut ska bara se sin egen agenda, aldrig kollegornas patienter.
        // Sekretessen gäller även mellan anställda om de inte är direkt ansvariga.
        await ÅterställAsync();

        // Hämta terapeutId via Tidslucka-FK (int-kolumn) i stället för att gå
        // via Terapeut-tabellen. EF InMemory hanterar FK-värden tillförlitligt
        // men Terapeut-lookup via scope verkar ge ID-missmatch mot HTTP-servern.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HappyHomeDbContext>();
        var terapeutId = db.Bokningar
            .Join(db.Tidsluckor, b => b.TidsluckaId, tl => tl.Id, (b, tl) => tl.TerapeutId)
            .First();

        var lista = await _client.GetFromJsonAsync<List<BokningDto>>(
            $"/api/Bokning/terapeut/{terapeutId}", ApiJson.Options);

        Assert.NotNull(lista);
        Assert.NotEmpty(lista);
        Assert.All(lista, b =>
            Assert.Equal(terapeutId, b.Tidslucka!.TerapeutId));
    }

    [Fact]
    public async Task ForTerapeut_InkluderarKlientdata_IResponsen()
    {
        // Terapeuten behöver veta vem som kommer — namn och bokningsanledning —
        // för att förbereda sig. Utan klientdata är agendan en lista med anonyma
        // bokningar.
        await ÅterställAsync();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HappyHomeDbContext>();
        var terapeutId = db.Bokningar
            .Join(db.Tidsluckor, b => b.TidsluckaId, tl => tl.Id, (b, tl) => tl.TerapeutId)
            .First();

        var lista = await _client.GetFromJsonAsync<List<BokningDto>>(
            $"/api/Bokning/terapeut/{terapeutId}", ApiJson.Options);

        Assert.NotNull(lista);
        Assert.NotEmpty(lista);
        Assert.All(lista, b => Assert.NotNull(b.Klient));
    }

    [Fact]
    public async Task ForTerapeut_SorterarKronologiskt()
    {
        // Terapeutens agenda visas i tidsordning — nästa möte överst.
        // Omvänd ordning (nyast-först) passar klienthistorik men inte en dagbok.
        await ÅterställAsync();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HappyHomeDbContext>();
        var terapeutId = db.Bokningar
            .Join(db.Tidsluckor, b => b.TidsluckaId, tl => tl.Id, (b, tl) => tl.TerapeutId)
            .First();

        var lista = await _client.GetFromJsonAsync<List<BokningDto>>(
            $"/api/Bokning/terapeut/{terapeutId}", ApiJson.Options);

        Assert.NotNull(lista);
        Assert.True(lista.Count > 1, "Terapeuten borde ha fler än en bokning i seedat läge.");
        for (int i = 0; i < lista.Count - 1; i++)
            Assert.True(lista[i].Tidslucka!.Start <= lista[i + 1].Tidslucka!.Start,
                "Terapeutens bokningar ska vara sorterade kronologiskt (stigande start).");
    }

    // ── GET /api/Bokning/{id} ────────────────────────────────────────────────

    [Fact]
    public async Task GetEn_ReturnerarKorrektBokning_ForKandId()
    {
        // Enkel kontrakt-kontroll: id:t i URL:en ska matcha id:t i svaret.
        // Om dessa skiljer sig har controller-koden en bugg i sin routing.
        await ÅterställAsync();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HappyHomeDbContext>();
        var känd = db.Bokningar.First();

        var b = await _client.GetFromJsonAsync<BokningDto>(
            $"/api/Bokning/{känd.Id}", ApiJson.Options);

        Assert.NotNull(b);
        Assert.Equal(känd.Id, b!.Id);
        Assert.Equal(känd.KlientId, b.KlientId);
    }

    [Fact]
    public async Task GetEn_ReturnerarNotFound_ForOkantId()
    {
        // 404 i stället för 500 eller tomt svar är ett medvetet kontrakt —
        // frontend kan skilja "finns inte" från ett serverfel.
        var response = await _client.GetAsync("/api/Bokning/99999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ── POST /api/Bokning (happy path) ───────────────────────────────────────

    [Fact]
    public async Task Skapa_GerCreated_OchSatterTidsluckanSomBokad()
    {
        // Grundkontraktet: en lyckad bokning ska returnera 201 Created och
        // tidsluckan ska omedelbart markeras som Bokad i databasen. Om någon av
        // dessa effekter saknas har refaktoreringen brutit det centrala flödet.
        await ÅterställAsync();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HappyHomeDbContext>();

        var terapeut = db.Terapeuter.First(t => t.Aktiv);
        // Alla 10 klienter har en seedad bokning (klient[i%10]), men den är på
        // annan dag (NästaMåndag) — luckan vi skapar är 30 dagar fram, så
        // "max en bokning per dag"-regeln triggar inte.
        var klient = db.Klienter.First();
        var spec = terapeut.Specialiseringar.First();
        var lucka = NyLedigLucka(terapeut.Id, DateTime.Today.AddDays(30).AddHours(9));
        db.Tidsluckor.Add(lucka);
        db.SaveChanges();

        var response = await _client.PostAsJsonAsync("/api/Bokning", new
        {
            KlientId = klient.Id,
            TidsluckaId = lucka.Id,
            TerapiTyp = spec,
            AnledningTillBesok = "Inledande samtal"
        }, ApiJson.Options);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var skapad = await response.Content.ReadFromJsonAsync<BokningDto>(ApiJson.Options);
        Assert.NotNull(skapad);
        Assert.Equal(BokningStatus.Bokad, skapad!.Status);

        using var verify = _factory.Services.CreateScope();
        var dbVerify = verify.ServiceProvider.GetRequiredService<HappyHomeDbContext>();
        var luckaEfter = dbVerify.Tidsluckor.Find(lucka.Id);
        Assert.Equal(TidsluckaStatus.Bokad, luckaEfter!.Status);
    }

    [Fact]
    public async Task Skapa_MisslyckasOm_TerapeutenArInaktiv()
    {
        // En inaktiverad terapeut tar inte längre emot patienter. Att tillåta
        // bokning hos en inaktiv terapeut skapar ett möte som aldrig kan
        // genomföras, vilket drabbar klienten.
        await ÅterställAsync();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HappyHomeDbContext>();

        var terapeut = db.Terapeuter.First(t => t.Aktiv);
        var klient = db.Klienter.First();
        var spec = terapeut.Specialiseringar.First();

        // Skapa luckan medan terapeuten är aktiv, inaktivera sedan.
        var lucka = NyLedigLucka(terapeut.Id, DateTime.Today.AddDays(35).AddHours(10));
        db.Tidsluckor.Add(lucka);
        terapeut.Aktiv = false;
        db.SaveChanges();

        var response = await _client.PostAsJsonAsync("/api/Bokning", new
        {
            KlientId = klient.Id,
            TidsluckaId = lucka.Id,
            TerapiTyp = spec,
            AnledningTillBesok = "Försöker boka inaktiv terapeut"
        }, ApiJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Skapa_MisslyckasOm_KlientenInteFinnns()
    {
        // 400 i stället för ett undantag: tydlig felkod när frontend skickar
        // ett klient-id som inte existerar i systemet.
        await ÅterställAsync();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HappyHomeDbContext>();
        var terapeut = db.Terapeuter.First(t => t.Aktiv);
        var lucka = NyLedigLucka(terapeut.Id, DateTime.Today.AddDays(40).AddHours(11));
        db.Tidsluckor.Add(lucka);
        db.SaveChanges();

        var response = await _client.PostAsJsonAsync("/api/Bokning", new
        {
            KlientId = 99999,
            TidsluckaId = lucka.Id,
            TerapiTyp = terapeut.Specialiseringar.First(),
            AnledningTillBesok = "Okänd klient"
        }, ApiJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ── PUT /api/Bokning/{id}/status ─────────────────────────────────────────

    [Fact]
    public async Task Statusandring_Genomford_FrigorInteTimdluckan()
    {
        // "Genomförd" betyder att mötet ägde rum — tidsluckan är förbrukad och
        // ska förbli markerad som Bokad (inte Ledig). Att frigöra den vore
        // fel data och kan orsaka dubbelbokningar i efterhand.
        await ÅterställAsync();

        using var setup = _factory.Services.CreateScope();
        var db = setup.ServiceProvider.GetRequiredService<HappyHomeDbContext>();
        var terapeut = db.Terapeuter.First(t => t.Aktiv);
        var klient = db.Klienter.First();
        var spec = terapeut.Specialiseringar.First();
        var lucka = NyLedigLucka(terapeut.Id, DateTime.Today.AddDays(45).AddHours(9));
        db.Tidsluckor.Add(lucka);
        db.SaveChanges();

        var skapaSvar = await _client.PostAsJsonAsync("/api/Bokning", new
        {
            KlientId = klient.Id,
            TidsluckaId = lucka.Id,
            TerapiTyp = spec,
            AnledningTillBesok = "Test genomförd"
        }, ApiJson.Options);
        skapaSvar.EnsureSuccessStatusCode();
        var bokning = await skapaSvar.Content.ReadFromJsonAsync<BokningDto>(ApiJson.Options);

        var svar = await _client.PutAsJsonAsync(
            $"/api/Bokning/{bokning!.Id}/status",
            new { Status = BokningStatus.Genomförd },
            ApiJson.Options);
        svar.EnsureSuccessStatusCode();

        using var verify = _factory.Services.CreateScope();
        var dbV = verify.ServiceProvider.GetRequiredService<HappyHomeDbContext>();
        var luckaEfter = dbV.Tidsluckor.Find(lucka.Id);
        Assert.Equal(TidsluckaStatus.Bokad, luckaEfter!.Status);
    }

    [Fact]
    public async Task Statusandring_Uteblev_FrigorInteTimdluckan()
    {
        // "Uteblev" liknar "Genomförd" — mötet är passerat och luckan ska inte
        // återanvändas. Frigöring här vore en bugg av samma slag.
        await ÅterställAsync();

        using var setup = _factory.Services.CreateScope();
        var db = setup.ServiceProvider.GetRequiredService<HappyHomeDbContext>();
        var terapeut = db.Terapeuter.First(t => t.Aktiv);
        var klient = db.Klienter.First();
        var spec = terapeut.Specialiseringar.First();
        var lucka = NyLedigLucka(terapeut.Id, DateTime.Today.AddDays(50).AddHours(14));
        db.Tidsluckor.Add(lucka);
        db.SaveChanges();

        var skapaSvar = await _client.PostAsJsonAsync("/api/Bokning", new
        {
            KlientId = klient.Id,
            TidsluckaId = lucka.Id,
            TerapiTyp = spec,
            AnledningTillBesok = "Test uteblev"
        }, ApiJson.Options);
        skapaSvar.EnsureSuccessStatusCode();
        var bokning = await skapaSvar.Content.ReadFromJsonAsync<BokningDto>(ApiJson.Options);

        var svar = await _client.PutAsJsonAsync(
            $"/api/Bokning/{bokning!.Id}/status",
            new { Status = BokningStatus.Uteblev },
            ApiJson.Options);
        svar.EnsureSuccessStatusCode();

        using var verify = _factory.Services.CreateScope();
        var dbV = verify.ServiceProvider.GetRequiredService<HappyHomeDbContext>();
        var luckaEfter = dbV.Tidsluckor.Find(lucka.Id);
        Assert.Equal(TidsluckaStatus.Bokad, luckaEfter!.Status);
    }

    [Fact]
    public async Task Statusandring_OkantBokningId_GerNotFound()
    {
        // Controller måste hantera okända id:n explicit — ett undantag från
        // EF Core utan 404-retur är ett läckande implementationsdetalj.
        var svar = await _client.PutAsJsonAsync(
            "/api/Bokning/99999/status",
            new { Status = BokningStatus.Avbokad },
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.NotFound, svar.StatusCode);
    }

    // ── Autentisering ────────────────────────────────────────────────────────

    [Fact]
    public async Task Bokning_AnonymtAnrop_Ger401()
    {
        // Alla bokningsendpoints kräver inloggning. En anonym klient ska aldrig
        // kunna läsa eller skapa bokningar — det är patientdata.
        var anonym = _factory.CreateAnonymousClient();
        var response = await anonym.GetAsync("/api/Bokning/1");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ── Hjälpmetoder ─────────────────────────────────────────────────────────

    private static Tidslucka NyLedigLucka(int terapeutId, DateTime start) => new()
    {
        TerapeutId = terapeutId,
        Start = start,
        Slut = start.AddHours(1),
        Status = TidsluckaStatus.Ledig,
        Skapad = DateTime.UtcNow
    };

    // Minimal DTO för deserialisering — speglar vad controllern faktiskt skickar.
    private sealed record BokningDto(
        int Id,
        int KlientId,
        int TidsluckaId,
        TerapiTyp TerapiTyp,
        string AnledningTillBesok,
        BokningStatus Status,
        DateTime Skapad,
        TidsluckaDto? Tidslucka,
        Klient? Klient);

    private sealed record TidsluckaDto(
        int Id,
        int TerapeutId,
        DateTime Start,
        DateTime Slut,
        TidsluckaStatus Status,
        Terapeut? Terapeut);
}
