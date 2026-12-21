"""Recalculate D-091/D-094 paper parties with C-156 catalog footprints."""
from functools import lru_cache
from itertools import combinations
import argparse
import json
from pathlib import Path

CATALOG = json.loads((Path(__file__).resolve().parents[2] /
    'Assets/TrashHunter/Resources/LootCatalog.json').read_text(encoding='utf-8'))
ENTRIES = {entry['id']: entry for entry in CATALOG['items']}

# Letter order and prices are from the design tables, including the absent item in
# a lucky party. Placeholder (w, h) shapes are still paper-only goods/supplies.
START = ['lamp-a', 'motor-a', 'radio-a', 'dial-a', 'plug-a', 'bell-a', 'vhs-tape-a', 'wrench-a', 'lamp-intact', 'adapter-a', 'typewriter-a']
LARGE = ['vhs-camcorder-a', 'power-drill-a', 'desktop-computer-a', 'portable-cassette-player-a', 'wrench-a', 'strip-a', 'pack-a', 'radio-a', 'plug-a', 'bell-a', 'dial-a', 'tv-remote-a', 'toaster-a', 'crt-monitor-a', 'typewriter-a']
WORKSHOP = [(1, 2), (1, 2), (1, 1), (1, 1), (1, 1), (2, 1), 'lamp-a', 'portable-cassette-player-a', 'power-drill-a', (2, 2), (1, 2), (2, 4)]
PARTIES = {
    'Start poor': (START, [12,4,9,7,2,2,3,5,6,5,None]),
    'Start ordinary': (START, [20,12,9,7,4,3,5,8,14,10,None]),
    'Start lucky': (START, [None,13,15,12,6,4,8,10,35,14,78]),
    'Large poor': (LARGE, [17,20,27,15,12,14,18,10,5,4,6,13,19,24,None]),
    'Large ordinary': (LARGE, [32,23,61,20,12,17,32,12,5,6,7,19,42,48,None]),
    'Large lucky': (LARGE, [56,31,None,23,14,22,42,19,7,8,9,26,52,69,110]),
    'Workshop poor': (WORKSHOP, [12,7,6,4,1,9,4,7,9,10,13,3]),
    'Workshop ordinary': (WORKSHOP, [14,12,6,5,7,13,14,25,24,14,22,7]),
    'Workshop lucky': (WORKSHOP, [16,14,6,8,5,22,17,34,36,30,29,18]),
}


def shape(item, shaped):
    if isinstance(item, tuple):
        w, h = item
    else:
        entry = ENTRIES[item]
        if shaped and 'packingShape' in entry:
            return tuple(entry['packingShape'])
        w, h = entry['size']['x'], entry['size']['y']
    return ('#' * (2 * w),) * (2 * h)


def orientations(rows):
    seen = set()
    for _ in range(4):
        if rows not in seen:
            seen.add(rows)
            yield rows
        rows = tuple(''.join(col) for col in zip(*rows[::-1]))


def placements(rows, width, height):
    result = set()
    for rotated in orientations(rows):
        cells = [(x, y) for y, row in enumerate(rotated) for x, cell in enumerate(row) if cell == '#']
        for dy in range(height - len(rotated) + 1):
            for dx in range(width - len(rotated[0]) + 1):
                result.add(sum(1 << ((y + dy) * width + x + dx) for x, y in cells))
    return tuple(sorted(result))


def solve(name, dimensions, shaped, mandatory=()):
    width, height = dimensions
    items, prices = PARTIES[name]
    goods = [(chr(65 + i), shape(item, shaped), price) for i, (item, price) in enumerate(zip(items, prices)) if price is not None]
    required = [(label, shape(item, shaped), 0) for label, item in mandatory]
    goods = [item for item in goods if placements(item[1], width, height)]
    data = goods + required
    masks = [placements(rows, width, height) for _, rows, _ in data]
    areas = [sum(row.count('#') for row in rows) for _, rows, _ in data]
    required_ids = tuple(range(len(goods), len(data)))

    @lru_cache(maxsize=200000)
    def fit(indices, used):
        if not indices:
            return True
        first, *rest = indices
        return any(fit(tuple(rest), used | mask) for mask in masks[first] if not used & mask)

    def feasible(indices):
        all_ids = indices + required_ids
        if sum(areas[i] for i in all_ids) > width * height:
            return False
        ordered = tuple(sorted(all_ids, key=lambda i: (len(masks[i]), -areas[i], i)))
        return fit(ordered, 0)

    candidates = [(sum(data[i][2] for i in ids), ids) for count in range(len(goods) + 1)
                  for ids in combinations(range(len(goods)), count)
                  if sum(areas[i] for i in ids + required_ids) <= width * height]
    value, selected = next((value, ids) for value, ids in sorted(candidates, key=lambda pair: (-pair[0], -len(pair[1]), pair[1])) if feasible(ids))
    count = next(len(ids) for _, ids in sorted(candidates, key=lambda pair: (-len(pair[1]), -pair[0], pair[1])) if feasible(ids))
    return {'available': len(goods), 'count': count, 'value': value, 'cargo': ''.join(data[i][0] for i in selected)}


def compare(name, dimensions, mandatory=()):
    before = solve(name, dimensions, False, mandatory)
    after = solve(name, dimensions, True, mandatory)
    return f'{name:17} {dimensions[0]}x{dimensions[1]} {"+".join(label for label, _ in mandatory) or "none":5}  {before} -> {after}'


def compare_fd050(before_path):
    """Use the same deterministic price-first strategy on the old and new grids.

    The parties have fixed paper prices. Omit paper-only goods that have no model,
    so every compared footprint exists in both catalogs.
    """
    before = {entry['id']: entry for entry in json.loads(before_path.read_text(encoding='utf-8-sig'))['items']}

    def pack(entries, dimensions, goods, required):
        width, height = dimensions
        used = 0
        packed = []
        for id, price in required + sorted(goods, key=lambda item: (-item[1], item[0])):
            entry = entries[id]
            rows = entry.get('packingShape') or ['#' * (2 * entry['size']['x'])] * (2 * entry['size']['y'])
            mask = next((mask for mask in placements(tuple(rows), width, height) if not used & mask), None)
            if mask is None:
                if (id, price) in required:
                    return None
                continue
            used |= mask
            packed.append((id, price))
        return {'count': len(packed) - len(required), 'value': sum(price for _, price in packed)}

    grids = [((6, 4), (12, 8)), ((6, 6), (12, 12)), ((10, 8), (34, 26))]

    def best_known(entries, grid, goods, required, sizes):
        # A load fitted to a smaller rectangle is also a valid load in the larger carrier.
        candidates = [pack(entries, size, goods, required) for size in sizes
                      if size[0] <= grid[0] and size[1] <= grid[1]]
        return max((result for result in candidates if result is not None),
                   key=lambda result: (result['value'], result['count']), default=None)

    for name, (items, prices) in PARTIES.items():
        goods = [(item, price) for item, price in zip(items, prices) if isinstance(item, str) and price is not None]
        for old_grid, new_grid in grids:
            original = best_known(before, old_grid, goods, [], [old for old, _ in grids])
            updated = best_known(ENTRIES, new_grid, goods, [], [new for _, new in grids])
            print(f'{name:17} {old_grid} -> {new_grid}: {original} -> {updated}')
    goods = [(item, price) for item, price in zip(*PARTIES['Start ordinary']) if isinstance(item, str) and price is not None]
    required = [('home-tag', 0), ('supply-water', 0), ('supply-crackers', 0)]
    for old_grid, new_grid in grids:
        print(f'Start + clue/supplies {old_grid} -> {new_grid}: '
              f'{best_known(before, old_grid, goods, required, [old for old, _ in grids])} -> '
              f'{best_known(ENTRIES, new_grid, goods, required, [new for _, new in grids])}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--fd050-before', type=Path, help='Catalog snapshot taken before FD-050')
    args = parser.parse_args()
    if args.fd050_before:
        compare_fd050(args.fd050_before)
        raise SystemExit(0)
    for name in PARTIES:
        for dimensions in ((6, 4), (6, 6)):
            print(compare(name, dimensions), flush=True)
    for name in ('Start ordinary', 'Large ordinary', 'Workshop ordinary', 'Workshop lucky'):
        clue = 'home-tag' if name.startswith('Start') else 'batch-recorder'
        for dimensions in ((6, 4), (6, 6)):
            for mandatory in ((('P', (1, 1)),), (('U', clue),), (('P', (1, 1)), ('U', clue))):
                print(compare(name, dimensions, mandatory), flush=True)
    for name in ('Large ordinary', 'Workshop ordinary'):
        for dimensions in ((8, 6), (10, 8)):
            print(compare(name, dimensions), flush=True)
