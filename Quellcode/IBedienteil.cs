using DV.Simulation.Cars;

namespace PzbMod
{
    /// <summary>Alles, womit eine PZB bedient wird: das Bedienteil aus dem Shop oder eine fest eingebaute PZB.</summary>
    internal interface IBedienteil
    {
        bool HatStrom { get; }
        bool Wachsam { get; }
        bool Frei { get; }
        bool Befehl { get; }
        BaseControlsOverrider Controls { get; }
    }
}
