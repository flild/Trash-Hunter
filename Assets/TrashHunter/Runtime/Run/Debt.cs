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

    internal static class Debt
    {
        internal const long Principal = 5_000_000;
        internal const long InitialInstallment = 600;

        internal static long Overdue(RunSnapshot run) => run.debtArrears.Sum(payment => payment.amount) +
            ((long)run.expedition + 1 >= run.debtNextDue ? run.debtPayment : 0);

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
                run.debtStrikes = 0;
                run.debtBeaten = false;
                run.debtEncounterPending = false;
                run.debtDefeated = false;
            }
            else if (run.debtArrears.Length > 0)
                run.debtArrears = run.debtArrears.Skip(1).ToArray();
            else
                run.debtPayment = 0;
            if (Overdue(run) == 0) run.debtStrikes = 0;
        }

        internal static void Depart(RunSnapshot run)
        {
            if (run.debtRemaining == 0) return;
            if (run.expedition >= run.debtNextDue)
            {
                if (run.debtPayment > 0)
                    run.debtArrears = run.debtArrears.Append(new DebtInstallment
                    {
                        amount = run.debtPayment, due = run.debtNextDue
                    }).ToArray();
                run.debtRate = Math.Max(run.debtRate, run.debtRevenue / 2 + run.debtRevenue % 2);
                run.debtRevenue = 0;
                run.debtNextDue += 4;
                run.debtPayment = Math.Min(run.debtRate, run.debtRemaining - run.debtArrears.Sum(payment => payment.amount));
            }
            // The next payment has just moved forward; only matured installments count here.
            if (run.debtCollectors && run.debtArrears.Length > 0)
            {
                run.debtStrikes++;
                run.debtBeaten = run.debtStrikes == 1;
                run.debtEncounterPending = run.debtBeaten;
                run.debtDefeated = run.debtStrikes >= 2;
            }
        }

        internal static bool Validate(RunSnapshot run)
        {
            if (run.debtRemaining is < 0 or > Principal || run.debtRate < InitialInstallment || run.debtPayment < 0 ||
                run.debtRevenue < 0 || run.debtNextDue < 5 || (run.debtNextDue - 5) % 4 != 0 ||
                run.debtArrears == null || run.debtStrikes is < 0 or > 2 ||
                run.debtArrears.Any(payment => payment.amount is <= 0 or > Principal || payment.due < 5 ||
                    (payment.due - 5) % 4 != 0 || payment.due >= run.debtNextDue)) return false;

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
    }
}
