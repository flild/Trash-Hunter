using System;
using System.Linq;

namespace TrashHunter
{
    [Serializable]
    internal struct DebtInstallment
    {
        public long amount;
        public long due;
    }

    internal enum DebtNotice { Hidden, Pending, Read }
    internal enum DebtCall { None, Incoming, Answered }

    internal static class Debt
    {
        internal const long Principal = 5_000_000;
        internal const long InitialInstallment = EconomyPrices.FirstPayment;
        internal const int IncidentReturn = 5;
        internal const int FirstDue = 10;
        internal const int InstallmentInterval = 4;
        internal const int CollectorsReturn = 14;
        private const int MaxCallDelay = 120;

        internal static float CallDelay(int seed)
        {
            // Separate stream from yard events, leads and loot.
            var random = new Random(seed ^ 0x4C59140);
            return random.Next(100) < 5 ? random.Next(15, MaxCallDelay + 1) : 0;
        }

        internal static long Overdue(RunSnapshot run) => run.debtNotice == DebtNotice.Read
            ? run.debtArrears.Sum(payment => payment.amount) +
                ((long)run.expedition + 1 >= run.debtNextDue ? run.debtPayment : 0)
            : 0;

        internal static long Payment(RunSnapshot run) => run.debtArrears.Length > 0
            ? run.debtArrears[0].amount : run.debtPayment;

        internal static long PaymentDue(RunSnapshot run) => run.debtArrears.Length > 0
            ? run.debtArrears[0].due : run.debtNextDue;

        internal static void Pay(RunSnapshot run, bool full)
        {
            var amount = full ? run.debtRemaining : Payment(run);
            run.cash -= amount;
            run.debtRemaining -= amount;
            if (run.debtRemaining == 0)
            {
                run.debtArrears = Array.Empty<DebtInstallment>();
                run.debtPayment = 0;
                run.debtRevenue = 0;
                run.debtCollectors = false;
                run.debtCallSeconds = 0;
                run.debtCall = DebtCall.None;
                run.debtStrikes = 0;
                run.debtBeaten = false;
                run.debtEncounterPending = false;
                run.debtDefeated = false;
            }
            else if (run.debtArrears.Length > 0)
                run.debtArrears = run.debtArrears.Skip(1).ToArray();
            else
                run.debtPayment = 0;
            if (run.debtArrears.Length == 0) run.debtStrikes = 0;
        }

        internal static void ReturnHome(RunSnapshot run)
        {
            if (run.expedition == IncidentReturn)
                run.debtNotice = DebtNotice.Pending;
            if (run.expedition == CollectorsReturn && run.debtNotice == DebtNotice.Read && run.debtRemaining > 0)
            {
                run.debtCollectors = true;
                run.debtCall = DebtCall.Incoming;
            }
            run.debtBeaten = false;
            run.debtEncounterPending = false;
        }

        internal static void Depart(RunSnapshot run)
        {
            if (run.debtNotice != DebtNotice.Read || run.debtRemaining == 0) return;
            if (run.expedition >= run.debtNextDue)
            {
                if (run.debtPayment > 0)
                    run.debtArrears = run.debtArrears.Append(new DebtInstallment
                    {
                        amount = run.debtPayment, due = run.debtNextDue
                    }).ToArray();
                run.debtRate = Math.Max(run.debtRate, run.debtRevenue / 2 + run.debtRevenue % 2);
                run.debtRevenue = 0;
                run.debtNextDue += InstallmentInterval;
                run.debtPayment = Math.Min(run.debtRate, run.debtRemaining - run.debtArrears.Sum(payment => payment.amount));
            }
            // The next payment has just moved forward; only matured installments count here.
            if (run.debtCollectors && run.debtArrears.Length > 0)
            {
                run.debtStrikes++;
                run.debtBeaten = run.debtStrikes == 1;
                run.debtEncounterPending = run.debtBeaten;
                run.debtDefeated = run.debtStrikes >= 2;
                if (run.debtDefeated) run.debtCallSeconds = 0;
            }
        }

        internal static bool Validate(RunSnapshot run)
        {
            if (!float.IsFinite(run.debtCallSeconds) || run.debtCallSeconds is < 0 or > MaxCallDelay ||
                run.debtCall is not (DebtCall.None or DebtCall.Incoming or DebtCall.Answered) ||
                (run.debtCallSeconds > 0 || run.debtCall != DebtCall.None) &&
                    (!run.debtCollectors || run.debtDefeated || run.expedition < CollectorsReturn) ||
                run.debtCall != DebtCall.None && (run.debtCallSeconds > 0 || run.debtEncounterPending))
                return false;

            if (run.debtNotice is not (DebtNotice.Hidden or DebtNotice.Pending or DebtNotice.Read) ||
                run.debtNotice == DebtNotice.Pending &&
                    (run.expedition != IncidentReturn || run.location != RunLocation.Home || !run.needsSleep))
                return false;

            if (run.debtRemaining is < 0 or > Principal || run.debtRate < InitialInstallment || run.debtPayment < 0 ||
                run.debtRevenue < 0 || !IsInstallmentDay(run.debtNextDue) ||
                run.debtArrears == null || run.debtStrikes is < 0 or > 2 ||
                run.debtArrears.Any(payment => payment.amount is <= 0 or > Principal ||
                    !IsInstallmentDay(payment.due) || payment.due >= run.debtNextDue)) return false;

            if (run.debtNotice != DebtNotice.Read && (run.debtRemaining != Principal || run.debtRate != InitialInstallment ||
                    run.debtPayment != InitialInstallment || run.debtNextDue != FirstDue || run.debtRevenue != 0 ||
                    run.debtArrears.Length != 0 || run.debtCollectors))
                return false;

            long arrears = 0;
            var previousDue = 0L;
            foreach (var payment in run.debtArrears)
            {
                if (payment.due <= previousDue || arrears > run.debtRemaining - payment.amount)
                    return false;
                previousDue = payment.due;
                arrears += payment.amount;
            }

            if (run.debtPayment > run.debtRate || run.debtPayment > run.debtRemaining - arrears)
                return false;
            if (run.debtRemaining == 0 && (run.debtPayment != 0 || run.debtRevenue != 0 || run.debtArrears.Length != 0 ||
                    run.debtCollectors || run.debtStrikes != 0 || run.debtBeaten || run.debtEncounterPending || run.debtDefeated))
                return false;
            if (!run.debtCollectors && (run.debtStrikes != 0 || run.debtBeaten || run.debtDefeated) ||
                run.debtEncounterPending && !run.debtBeaten)
                return false;
            return (run.debtDefeated == (run.debtStrikes == 2)) &&
                (!run.debtDefeated || run.location == RunLocation.Home) &&
                (!run.debtBeaten || run.debtStrikes == 1 && run.location == RunLocation.Search);
        }

        private static bool IsInstallmentDay(long day) =>
            day >= FirstDue && (day - FirstDue) % InstallmentInterval == 0;
    }
}
