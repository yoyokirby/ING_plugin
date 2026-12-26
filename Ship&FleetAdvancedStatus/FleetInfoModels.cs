using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.ShipAndFleetAdvancedStatus
{
    internal sealed class FleetContactRate
    {
        internal int AirState { get; set; }
        internal double StartRatePercent { get; set; }
        internal double Contact120Percent { get; set; }
        internal double Contact117Percent { get; set; }
        internal double Contact112Percent { get; set; }
        internal double TotalRatePercent { get; set; }
    }

    internal sealed class FleetNightContactShipRate
    {
        internal int ShipID { get; set; }
        internal string ShipName { get; set; }
        internal double RatePercent { get; set; }
    }

    internal sealed class FleetNightContactResult
    {
        internal bool HasNightScout { get; set; }
        internal double RatePercent { get; set; }
        internal IList<FleetNightContactShipRate> ShipRates { get; set; }

        internal FleetNightContactResult()
        {
            ShipRates = new List<FleetNightContactShipRate>();
        }
    }

    internal sealed class FleetSmokeResult
    {
        internal bool HasSmoke { get; set; }
        internal double TotalRatePercent { get; set; }
        internal double[] LayerRatePercents { get; set; }

        internal FleetSmokeResult()
        {
            LayerRatePercents = new double[3];
        }
    }

    internal sealed class FleetTransportPowerResult
    {
        internal double Tp { get; set; }
        internal int TpA { get; set; }
        internal int Tp2 { get; set; }
        internal int Tp2A { get; set; }
    }

    internal sealed class FleetAntiAirCutInRow
    {
        internal int ShipID { get; set; }
        internal string ShipName { get; set; }
        internal int CutInID { get; set; }
        internal int Fixed { get; set; }
        internal double Variable { get; set; }
        internal double RatePercent { get; set; }
        internal int PriorityIndex { get; set; }
        internal int Sequence { get; set; }
    }

    internal sealed class FleetAntiAirCutInResult
    {
        internal IList<FleetAntiAirCutInRow> Rows { get; set; }
        internal double TotalRatePercent { get; set; }

        internal FleetAntiAirCutInResult()
        {
            Rows = new List<FleetAntiAirCutInRow>();
        }

        internal bool HasAntiAirCutIn
        {
            get { return Rows != null && Rows.Count > 0; }
        }
    }
}
