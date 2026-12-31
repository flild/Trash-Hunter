using System;
using System.Linq;

namespace TrashHunter
{
    internal enum ApplianceUse { Idle, Water, Tea, On, Low, High }

    public sealed partial class GameState
    {
        internal bool ToggleAppliancePlacement(HomeItem item)
        {
            if (!AtHome || Defeated || !HomeAppliance.SupportsStation(item.key) || item.placed) return false;
            var index = Array.IndexOf(current.home, item);
            if (index < 0) return false;
            var next = current.Copy();
            next.home = (HomeItem[])current.home.Clone();
            var selected = next.home[index];
            if (!selected.installed)
            {
                for (int i = 0; i < next.home.Length; i++)
                {
                    if (next.home[i].key != selected.key || !next.home[i].installed || next.home[i].placed) continue;
                    var old = next.home[i];
                    old.installed = false;
                    if (!old.HasLiquid) old.use = ApplianceUse.Idle;
                    next.home[i] = old;
                }
            }
            selected.installed = !selected.installed;
            if (!selected.installed && !selected.HasLiquid) selected.use = ApplianceUse.Idle;
            next.home[index] = selected;
            return Publish(next);
        }

        internal bool UseAppliance(string key, bool discard, out string message)
        {
            Error = null;
            message = "appliance.notInstalled";
            if (!AtHome || Defeated || !HomeAppliance.SupportsStation(key)) return false;
            var index = Array.FindIndex(current.home, item => item.installed && !item.placed && item.key == key);
            return UseApplianceAt(index, discard, out message);
        }

        internal bool UseAppliance(HomeItem selected, bool discard, out string message)
        {
            Error = null;
            message = "appliance.notInstalled";
            if (!AtHome || Defeated || !HomeAppliance.Supports(selected.key)) return false;
            return UseApplianceAt(Array.IndexOf(current.home, selected), discard, out message);
        }

        private bool UseApplianceAt(int index, bool discard, out string message)
        {
            message = "appliance.notInstalled";
            if (index < 0 || !current.home[index].installed) return false;
            var item = current.home[index];
            var next = current.Copy();
            if (discard)
            {
                if (!item.HasLiquid) return false;
                item.use = ApplianceUse.Idle;
                message = "appliance.emptied";
            }
            else if (!HomeAppliance.Working(item))
            {
                message = "appliance.broken";
                return false;
            }
            else if (item.key == HomeAppliance.Kettle)
            {
                if (item.use == ApplianceUse.Idle)
                {
                    if (!TakeIngredient(next, Survival.Water)) { message = "appliance.needWater"; return false; }
                    item.use = ApplianceUse.Water;
                    message = "appliance.filled";
                }
                else if (item.use == ApplianceUse.Water)
                {
                    if (next.homeRoom.HasFlag(HomeRoomState.PowerOff)) { message = "appliance.noPower"; return false; }
                    if (!TakeIngredient(next, Survival.Tea)) { message = "appliance.needTea"; return false; }
                    item.use = ApplianceUse.Tea;
                    next.teaBonusPending = true;
                    message = "appliance.brewed";
                }
                else
                {
                    var cup = Array.FindIndex(current.home, candidate => candidate.installed && candidate.key == HomeAppliance.Mug && !candidate.HasLiquid);
                    if (cup < 0) cup = Array.FindIndex(current.home, candidate => candidate.installed && candidate.key == HomeAppliance.Mug);
                    return PourTea(index, cup, out message);
                }
            }
            else if (item.key == HomeAppliance.Mug)
            {
                if (item.use == ApplianceUse.Idle)
                    return PourTea(Array.FindIndex(current.home, kettle => kettle.installed && kettle.key == HomeAppliance.Kettle && kettle.use == ApplianceUse.Tea), index, out message);
                Survival.Consume(next, Survival.Water);
                item.use = ApplianceUse.Idle;
                message = "appliance.drank";
            }
            else
            {
                if (item.key != HomeAppliance.Clock && next.homeRoom.HasFlag(HomeRoomState.PowerOff))
                { message = "appliance.noPower"; return false; }
                item.use = item.key == HomeAppliance.Fan ? item.use switch
                {
                    ApplianceUse.Idle => ApplianceUse.Low,
                    ApplianceUse.Low => ApplianceUse.High,
                    _ => ApplianceUse.Idle
                } : item.use == ApplianceUse.Idle ? ApplianceUse.On : ApplianceUse.Idle;
                message = HomeAppliance.StateLabel(item.use);
            }
            next.SetHomeItem(index, item);
            return Publish(next);
        }

        private bool PourTea(int kettleIndex, int mugIndex, out string message)
        {
            message = "appliance.needKettle";
            if (kettleIndex < 0 || current.home[kettleIndex].use != ApplianceUse.Tea) return false;
            message = "appliance.needMug";
            if (mugIndex < 0) return false;
            var kettle = current.home[kettleIndex];
            var mug = current.home[mugIndex];
            message = "appliance.mugFull";
            if (mug.HasLiquid) return false;
            var next = current.Copy();
            kettle.use = ApplianceUse.Idle;
            mug.use = ApplianceUse.Tea;
            next.SetHomeItem(kettleIndex, kettle);
            next.SetHomeItem(mugIndex, mug);
            message = "appliance.poured";
            return Publish(next);
        }

        private static bool TakeIngredient(RunSnapshot run, string id)
        {
            var index = Array.FindIndex(run.supplies, portion => portion.id == id && !portion.inCarrier);
            if (index < 0) return false;
            run.supplies = run.supplies.Where((_, i) => i != index).ToArray();
            return true;
        }
    }
}
