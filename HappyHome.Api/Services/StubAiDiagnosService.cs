using HappyHome.Core.DTOs;
using HappyHome.Core.Enums;
using HappyHome.Core.Interfaces;

namespace HappyHome.Api.Services;

public class StubAiDiagnosService : IAiDiagnosService
{
    public Task<List<DiagnosForslagResultat>> GenereraForslagAsync(
        TerapiTyp terapiTyp,
        string symptom,
        string bakgrund)
    {
        _ = symptom;
        _ = bakgrund;

        var forslag = terapiTyp switch
        {
            TerapiTyp.Individuell => IndividuellaForslag,
            TerapiTyp.Par => ParForslag,
            TerapiTyp.Familj => FamiljForslag,
            TerapiTyp.Grupp => GruppForslag,
            TerapiTyp.Kris => KrisForslag,
            TerapiTyp.Beroende => BeroendeForslag,
            _ => IndividuellaForslag
        };

        return Task.FromResult(forslag);
    }

    private static readonly List<DiagnosForslagResultat> IndividuellaForslag =
    [
        new("Generaliserat ångestsyndrom", 45,
            "Nedstämdhet, oro och spänning i vardagen passar individuell KBT/ACT."),
        new("Egna depression", 35,
            "Låg energi, sömnstörning och minskat intresse talar för depressiv episod."),
        new("Anpassningsstörning med nedstämdhet", 20,
            "Nyligen livsförändring; symtom verkar situationsbundna.")
    ];

    private static readonly List<DiagnosForslagResultat> ParForslag =
    [
        new("Relationskonflikt", 50,
            "Återkommande konflikter och svårighet att nå varandra i parrelationen."),
        new("Kommunikationsstörning i parrelation", 30,
            "Missförstånd och eskalation tyder på bristande kommunikationsmönster."),
        new("Tillitsproblem i nära relation", 20,
            "Misstro och distans efter tidigare svek eller gränssättning.")
    ];

    private static readonly List<DiagnosForslagResultat> FamiljForslag =
    [
        new("Familjekonflikt", 45,
            "Spänningar mellan familjemedlemmar påverkar hela systemet."),
        new("Föräldraskapsstress", 35,
            "Utmaningar kring gränser, ansvar och samspel barn–förälder."),
        new("Anpassningsproblem hos barn/ungdom", 20,
            "Barnets beteende/symtom i familjekontext behöver systemisk bedömning.")
    ];

    private static readonly List<DiagnosForslagResultat> GruppForslag =
    [
        new("Social ångest", 50,
            "Rädsla för att bli bedömd i sociala sammanhang; grupp kan vara exponering."),
        new("Ensamhet och social isolering", 30,
            "Begränsat socialt nätverk; symtom förbättras ofta av gruppsammanhang."),
        new("Låg självkänsla", 20,
            "Negativ självbild påverkar deltagande och relationer i grupp.")
    ];

    private static readonly List<DiagnosForslagResultat> KrisForslag =
    [
        new("Akut stressreaktion", 55,
            "Nyligen överväldigande händelse med akuta reaktioner."),
        new("Krisreaktion efter traumatisk händelse", 30,
            "Symtom i direkt anslutning till krisande livshändelse."),
        new("Förhöjd självskaderisk", 15,
            "Uppgivna tankar eller impulsivt beteende kräver akut säkerhetsbedömning.")
    ];

    private static readonly List<DiagnosForslagResultat> BeroendeForslag =
    [
        new("Alkoholberoende", 50,
            "Upprepat bruk trots negativa konsekvenser; abstinens/craving."),
        new("Substansbrukssyndrom", 35,
            "Andra droger eller blandbruk med tydlig kontrollförlust."),
        new("Spelberoende", 15,
            "Tvångsmässigt spelande med ekonomiska och relationella följder.")
    ];
}
