using HappyHome.Core.DTOs;
using HappyHome.Core.Enums;

namespace HappyHome.Core.Interfaces;

public interface IAiDiagnosService
{
    Task<List<DiagnosForslagResultat>> GenereraForslagAsync(
        TerapiTyp terapiTyp,
        string symptom,
        string bakgrund);
}
