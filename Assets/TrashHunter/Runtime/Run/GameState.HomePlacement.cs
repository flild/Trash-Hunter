using System;
using UnityEngine;

namespace TrashHunter
{
    public sealed partial class GameState
    {
        internal int HomeExpansionPrice => current.homeExpansion switch
        {
            0 => EconomyPrices.Shelf,
            1 => EconomyPrices.Room,
            _ => 0
        };

        internal bool BuyHomeExpansion()
        {
            var price = HomeExpansionPrice;
            if (!AtHome || Defeated || price <= 0 || Balance < price) return false;
            var next = current.Copy();
            next.cash -= price;
            next.homeExpansion++;
            return Publish(next);
        }

        internal bool PlaceHomeItem(HomeItem selected, Vector3 position, int quarterTurns)
        {
            if (!AtHome || Defeated) return false;
            var index = Array.IndexOf(current.home, selected);
            if (index < 0) return false;
            var item = current.home[index];
            if (item.IsScrapped || TapeLoaded(item)) return false;
            item.placed = item.installed = true;
            item.homePosition = position;
            item.homeQuarterTurns = quarterTurns;
            if (!ValidHomePlacement(item, current.homeExpansion)) return false;
            var next = current.Copy();
            next.SetHomeItem(index, item);
            return Publish(next);
        }

        internal bool RemoveHomePlacement(HomeItem selected)
        {
            if (!AtHome || Defeated) return false;
            var index = Array.IndexOf(current.home, selected);
            if (index < 0 || !current.home[index].installed) return false;
            var item = current.home[index];
            item.placed = item.installed = false;
            item.tapeExpedition = item.tapeFrame = 0;
            item.homePosition = default;
            item.homeQuarterTurns = 0;
            if (!item.HasLiquid) item.use = ApplianceUse.Idle;
            var next = current.Copy();
            next.SetHomeItem(index, item);
            return Publish(next);
        }

        private static bool ValidHomePlacement(HomeItem item, int expansion)
        {
            if (!item.placed) return item.homePosition == Vector3.zero && item.homeQuarterTurns == 0;
            var p = item.homePosition;
            return item.installed && item.homeQuarterTurns is >= 0 and < 4 &&
                p.x >= -3.9f && p.x <= 3.9f && p.y >= 0 && p.y <= 3.15f &&
                p.z >= -4.9f - 5f * expansion && p.z <= 4.9f;
        }
    }
}
