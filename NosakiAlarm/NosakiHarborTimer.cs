using System;
using System.Collections.Generic;

namespace Sakuno.KanColle.Amatsukaze.Plugin.NosakiAlarm
{
    /// <summary>
    /// A small, UI-independent snapshot of a fleet used by the Nosaki
    /// eligibility rules. It mirrors the harborTimer.ts rules:
    /// flagship is Nosaki/Nosaki Kai, flagship is undamaged above 75% HP,
    /// condition at least 30, full fuel/ammo, not in a repair dock, and at
    /// least one undocked escort below 54 condition.
    /// </summary>
    internal sealed class NosakiHarborShip
    {
        internal string Name = string.Empty;
        internal int HpCurrent;
        internal int HpMaximum;
        internal int Condition;
        internal int FuelCurrent;
        internal int FuelMaximum;
        internal int AmmoCurrent;
        internal int AmmoMaximum;
        internal bool InRepairDock;
    }

    internal sealed class NosakiHarborFleet
    {
        internal int DeckID;
        internal bool IsAway;
        internal readonly List<NosakiHarborShip> Ships = new List<NosakiHarborShip>();
    }

    internal static class NosakiHarborEligibility
    {
        internal const int FirstStageMinutes = 15;
        internal const int SecondStageMinutes = 30;
        internal const int ConditionCap = 54;
        internal const int ConditionStep = 3;

        internal static bool IsNosakiFlagshipName(string name)
        {
            return string.Equals(name, "野埼", StringComparison.Ordinal) ||
                string.Equals(name, "野埼改", StringComparison.Ordinal);
        }

        internal static bool IsEligible(NosakiHarborFleet fleet, int fuelAvailable)
        {
            if (fleet == null || fleet.IsAway || fleet.Ships == null || fleet.Ships.Count == 0)
                return false;
            if (fuelAvailable <= 0)
                return false;

            var flagship = fleet.Ships[0];
            if (flagship == null)
                return false;
            if (!IsNosakiFlagshipName(flagship.Name))
                return false;
            if (flagship.InRepairDock)
                return false;
            if (flagship.HpMaximum <= 0)
                return false;

            // The reference rejects HP ratios at or below 75%.
            if ((long)flagship.HpCurrent * 4L <= (long)flagship.HpMaximum * 3L)
                return false;
            if (flagship.Condition < 30)
                return false;
            if (flagship.FuelMaximum <= 0 || flagship.AmmoMaximum <= 0)
                return false;
            if (flagship.FuelCurrent < flagship.FuelMaximum)
                return false;
            if (flagship.AmmoCurrent < flagship.AmmoMaximum)
                return false;

            for (var i = 1; i < fleet.Ships.Count; i++)
            {
                var ship = fleet.Ships[i];
                if (ship == null || ship.InRepairDock)
                    continue;
                if (ship.Condition < ConditionCap)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Number of 15-minute recovery rounds needed before every undocked
        /// escort reaches the 54 condition cap. 51+ needs one round, so the
        /// 30-minute countdown is unnecessary there. Docked ships do not
        /// receive the harbor effect and are ignored.
        /// </summary>
        internal static int GetMaxRecipientRounds(NosakiHarborFleet fleet)
        {
            if (fleet == null || fleet.Ships == null || fleet.Ships.Count <= 1)
                return 0;

            var maximum = 0;
            for (var i = 1; i < fleet.Ships.Count; i++)
            {
                var ship = fleet.Ships[i];
                if (ship == null || ship.InRepairDock || ship.Condition >= ConditionCap)
                    continue;

                var rounds = (ConditionCap - ship.Condition + ConditionStep - 1) / ConditionStep;
                if (rounds > maximum)
                    maximum = rounds;
            }
            return maximum;
        }
    }

    /// <summary>
    /// Shared Nosaki supply clock. A single clock is shared by every eligible
    /// Nosaki fleet, matching the shared game timer in KantaiHomo.
    /// </summary>
    internal sealed class NosakiHarborClock
    {
        readonly object _sync = new object();
        DateTimeOffset? _startedAt;

        internal DateTimeOffset? StartedAt
        {
            get
            {
                lock (_sync)
                    return _startedAt;
            }
        }

        internal void Observe(bool anyEligible, DateTimeOffset now)
        {
            lock (_sync)
            {
                if (anyEligible && !_startedAt.HasValue)
                    _startedAt = now;
                else if (_startedAt.HasValue && _startedAt.Value > now)
                    _startedAt = now;
            }
        }

        internal void Reset(DateTimeOffset now)
        {
            lock (_sync)
                _startedAt = now;
        }

        /// <summary>
        /// A port return after the first threshold starts the next round,
        /// even when the recipients have already reached 54 and are no longer
        /// eligible. An early port return does not reset the shared clock.
        /// </summary>
        internal void OnPort(DateTimeOffset now)
        {
            lock (_sync)
            {
                if (!_startedAt.HasValue)
                    return;
                if (now >= _startedAt.Value.AddMinutes(NosakiHarborEligibility.FirstStageMinutes))
                    _startedAt = now;
            }
        }

        internal bool TryGetRemaining(DateTimeOffset now, out TimeSpan first, out TimeSpan second)
        {
            lock (_sync)
            {
                if (!_startedAt.HasValue)
                {
                    first = TimeSpan.Zero;
                    second = TimeSpan.Zero;
                    return false;
                }

                first = Remaining(_startedAt.Value.AddMinutes(NosakiHarborEligibility.FirstStageMinutes), now);
                second = Remaining(_startedAt.Value.AddMinutes(NosakiHarborEligibility.SecondStageMinutes), now);
                return true;
            }
        }

        static TimeSpan Remaining(DateTimeOffset dueAt, DateTimeOffset now)
        {
            var remaining = dueAt - now;
            return remaining < TimeSpan.Zero ? TimeSpan.Zero : remaining;
        }
    }
}
