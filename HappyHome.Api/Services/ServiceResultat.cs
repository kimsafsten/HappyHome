namespace HappyHome.Api.Services;

public enum ServiceFelTyp { Inget, EjHittad, UgiltInput, Konflikt, Otillåten }

public record ServiceResultat<T>(T? Value, string? Fel, ServiceFelTyp FelTyp = ServiceFelTyp.Inget)
{
    public bool Lyckades => FelTyp == ServiceFelTyp.Inget;

    public static ServiceResultat<T> Ok(T value) => new(value, null);
    public static ServiceResultat<T> EjHittad(string fel) => new(default, fel, ServiceFelTyp.EjHittad);
    public static ServiceResultat<T> UgiltInput(string fel) => new(default, fel, ServiceFelTyp.UgiltInput);
    public static ServiceResultat<T> Konflikt(string fel) => new(default, fel, ServiceFelTyp.Konflikt);
    public static ServiceResultat<T> Otillåten(string fel) => new(default, fel, ServiceFelTyp.Otillåten);
}
