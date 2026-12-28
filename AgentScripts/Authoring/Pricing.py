"""Расчёт цен Trash-Hunter. Python 3.10+, стандартная библиотека."""
import argparse
import json
import math
import re
from collections import Counter
from fractions import Fraction
from functools import lru_cache
from pathlib import Path
from statistics import median, mean

ROOT = Path(__file__).resolve().parents[2]
GAME = ROOT / "Assets/TrashHunter"
CATALOG = GAME / "Resources/LootCatalog.json"
QUESTS = GAME / "Resources/QuestCatalog.json"
PROFILE = ROOT / "AgentScripts/Fixtures/pricing.json"
GENERATED = GAME / "Runtime/Run/EconomyPrices.cs"
CARRIERS = ("bag", "backpack", "cart")
KIT = 100
# Два комплекта после резерва в 50%: текущий рейс и один пустой.
TARGET = KIT * 2 * 2
LOSSES = {"intact": 0, "worn": 25, "broken": 50}


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def capture():
    """В выборку попадают только размеры, расходы шкал и состав. Никаких сумм."""
    samples = {}
    for name in map(str, range(1, 7)):
        sample = read(ROOT / f"Logs/pricing-{name}.json")
        skipped = set(sample["skipped"])
        if not sample["hauls"] or len(sample["hauls"]) + len(skipped) != 256 or not skipped <= set(range(1, 257)):
            raise ValueError(f"Неполная выборка {name}")
        if samples.setdefault("settings", sample["settings"]) != sample["settings"]:
            raise ValueError("Разные правила вылазок в выборках")
        # Индекс сохраняет один runId при сопоставлении разных дней.
        batches = iter(sample["hauls"])
        samples[name] = [None if n in skipped else next(batches) for n in range(1, 257)]
    return samples


def ten(value):
    return 10 * math.floor(value / 10 + 0.5)


def portion_prices(s):
    # Консервы и вода. Среди круглых решений выбираем ближайшее к равным долям.
    food = Fraction(s["food"] + s["visit"], s["can"])
    water = Fraction(s["water"] + s["visit"], s["bottle"])
    choices = []
    for can in range(10, math.ceil(KIT / food), 10):
        bottle = (KIT - food * can) / water
        if bottle.denominator == 1 and bottle % 10 == 0:
            choices.append((abs(can * food - KIT / 2), can, int(bottle)))
    if not choices:
        raise ValueError("Нет целочисленного решения для комплекта")
    _, can, bottle = min(choices)
    return ten(Fraction(can * s["crackers"], s["can"])), bottle, can


def service(before, after, saved=0, cost=0):
    gain = after - before
    net = gain - (max(0, gain) + 1) // 2 + saved - cost
    return net, max(0, min(ten(net / 2), (net - 1) // 10 * 10))


def shape(item):
    if "packingShape" in item:
        return tuple(item["packingShape"])
    return ("#" * (2 * item["size"]["x"]),) * (2 * item["size"]["y"])


@lru_cache(None)
def placements(rows, width, height):
    masks = []
    for _ in range(4):
        mask = sum(1 << (y * width + x) for y, row in enumerate(rows)
                   for x, cell in enumerate(row) if cell == "#")
        for y in range(height - len(rows) + 1):
            for x in range(width - len(rows[0]) + 1):
                masks.append(mask << (y * width + x))
        rows = tuple("".join(col) for col in zip(*rows[::-1]))
    return tuple(dict.fromkeys(masks))


def pack(goods, dims):
    used = total = 0
    for value, _, rows in goods:
        for mask in placements(rows, *dims):
            if not used & mask:
                used |= mask
                total += value
                break
    return total


def quote(unit, cells, factor, state="intact", dirt=0):
    # Геометрическое среднее цены за штуку и цены за площадь.
    base = ten(unit * math.sqrt(cells) * factor / 100)
    loss = LOSSES[state]
    return base, ten(base * loss / 100), ten(base * dirt / 10)


def check_inputs(data, sample):
    rules = read(GAME / "Resources/PileGeneration.json")
    for section in ("models", "items", "brands"):
        if len({r["id"] for r in data[section]}) != len(data[section]):
            raise ValueError(f"Повторный id в {section}")
    models = {m["id"]: m for m in data["models"]}
    if set(models) != {i["modelId"] for i in data["items"]}:
        raise ValueError("Список моделей расходится с предметами")
    for item in data["items"]:
        key, state = item["id"], item.get("priceState")
        if state not in LOSSES and state != "excluded":
            raise ValueError(f"{key} — укажите priceState (intact, worn, broken или excluded)")
        if (key in rules["damaged"] and state != "broken") or (key in rules["worn"] and state != "worn"):
            raise ValueError(f"{key} — состояние расходится с PileGeneration")
        for group in (("specialistCondition", "specialistFee", "specialistSaleValue"),
                      ("lightDirtDiscount", "heavyDirtDiscount"), ("salvagePart", "scrapValue")):
            if 0 < sum(field in item for field in group) < len(group):
                raise ValueError(f"{key} — неполные данные {group}")
        if state == "excluded":
            if not models[item["modelId"]].get("outsideTiers") or any(
                    f in item for f in ("specialistFee", "salvagePart", "lightDirtDiscount")):
                raise ValueError(f"{key} — проверьте исключение из продажи")
            continue
        if not item["tier"] or (state == "intact" and "specialistFee" in item):
            raise ValueError(f"{key} — неверное состояние или тир")
        rows = shape(item)
        if not any("#" in row for row in rows) or not placements(rows, *sample["settings"]["cart"]):
            raise ValueError(f"{key} — проверьте форму и возможность вывоза")


def catalog_prices(data, unit):
    tiers = {b["id"]: b["tier"] for b in data["brands"]}
    factors = [0, 64, *data["brandTierPercentages"]]
    models = {m["id"]: tiers.get(m.get("referenceBrandId"), 1) for m in data["models"]}
    areas = {}
    for i in data["items"]:
        if i["priceState"] != "excluded":
            areas.setdefault(i["modelId"], set()).add(sum(r.count("#") for r in shape(i)))
    bases = {k: quote(unit, median(areas[k]), factors[t])[0] if k in areas else 0
             for k, t in models.items()}
    fields, offers = {}, {}
    for i in data["items"]:
        key, model = i["id"], i["modelId"]
        base = bases[model]
        if i["priceState"] == "excluded":
            if base:
                raise ValueError(f"{key} — исключение с платной моделью")
            if "conditionDiscount" in i:
                fields[key] = {"conditionDiscount": 0}
            continue
        repair = "specialistCondition" in i
        loss = LOSSES[i["priceState"]]
        discount = max(30 if repair else 0, ten(base * loss / 100))
        price = {"conditionDiscount": discount} if discount or "conditionDiscount" in i else {}
        for degree, field in enumerate(("lightDirtDiscount", "heavyDirtDiscount"), 1):
            if field in i:
                price[field] = ten(base * degree / 10)
        if repair:
            # У РП-07 после замены мотора остаётся неисправный режим.
            after = base - (ten(base / 4) if model == "rp07" else 0)
            price["specialistSaleValue"] = after
            price["specialistFee"] = service(base - discount, after)[1]
            if price["specialistFee"] <= 0:
                raise ValueError(f"Невыгодная работа {key}")
        if i.get("salvagePart"):
            price["scrapValue"] = ten(base / 10)
        fields[key] = price
        for tier in range(6):
            # Вещдок home-tag вне шкалы брендов сохраняет базу модели.
            scaled = ten(Fraction(base * factors[tier or 1], factors[models[model]]))
            for dirt, field in enumerate(("", "lightDirtDiscount", "heavyDirtDiscount")):
                offers[f"{key}:{tier}:{dirt}"] = (max(0, scaled - discount - price.get(field, 0)), key, shape(i))
    return bases, fields, offers


def revenues(sample, offers, name="6"):
    result = []
    for batch in sample[name]:
        if batch is None:
            continue
        goods = sorted((offers[token] for token in batch.split()), key=lambda g: (-g[0], g[1]))
        best = 0
        row = []
        for carrier in CARRIERS:
            best = max(best, pack(goods, sample["settings"][carrier]))
            row.append(best)
        result.append(row)
    return result


def percentile(values, p):
    return sorted(values)[math.ceil(len(values) * p / 100) - 1]


def calculate(data, sample):
    check_inputs(data, sample)
    # Зафиксировать масштаб по медиане поясной сумки. Пересортировка после
    # округления может менять укладку, выбираем ближайший проверенный вариант.
    def trial(unit):
        bases, fields, offers = catalog_prices(data, unit)
        gross = revenues(sample, offers)
        return median(row[0] for row in gross), unit, bases, fields, offers, gross

    scale = 1000 * TARGET / trial(1000)[0]
    best = min((trial(round(scale + offset / 10, 1)) for offset in range(-20, 21)),
               key=lambda result: (abs(result[0] - TARGET), result[0] < TARGET, abs(result[1] - scale)))
    typical, unit, bases, fields, offers, gross = best
    s = sample["settings"]
    period = s["period"]
    crackers, bottle, can = portion_prices(s)
    first = revenues(sample, offers, "1")
    # Сравниваем парные партии, в том числе рейсы без прибавки.
    def upgrade(index):
        return ten(mean((r[index] - r[0]) // 2 for r in gross) * period)
    free = [max(0, median(col) // 2 - KIT) for col in zip(*gross)]
    if not free[0] or not upgrade(1) or upgrade(2) <= upgrade(1):
        raise ValueError("Нет достаточной прибавки от переноски")
    radio = bases["sv17"]
    radio_model = next(m for m in data["models"] if m["id"] == "sv17")
    brands = {radio_model["referenceBrandId"], *radio_model["alternateBrandIds"]}
    best_radio = max(offers[f"radio-a:{b['tier']}:0"][0] for b in data["brands"] if b["id"] in brands)
    rare = 2 * 5 * ten(best_radio / 10)
    order = ten(best_radio * 1.25) + KIT
    rewards = {"pawnshop-sv17": order, "pawnshop-sv04": ten(bases["sv04"] * 1.25) + KIT,
               "pawnshop-sv17-rare": order + rare + 5 * ten(radio / 10)}
    paid = {q["id"] for q in read(QUESTS)["quests"] if "reward" in q or q["steps"][0]["action"] == 5}
    if paid != rewards.keys():
        raise ValueError(f"Нужно сверить формулы заказов {paid.symmetric_difference(rewards)}")
    prices = dict(Crackers=crackers, Water=bottle, Can=can, Tea=ten(typical * .05 / 2),
                  MedicalAid=ten(2 * 100 * (can / s["can"] + bottle / s["bottle"])),
                  FirstPayment=(period - 1) * TARGET // 2, Backpack=upgrade(1), Cart=upgrade(2),
                  Workbench=period * max(0, service(0, fields["radio-b"]["conditionDiscount"])[1]),
                  RadioDial=service(0, fields["radio-b"]["conditionDiscount"])[1],
                  Washer=ten(period * free[2]), Residential=ten(period * free[1]),
                  Shelf=ten(period * free[0]), Room=ten(period * free[2]),
                  Rare=rare, Cache=KIT // 2)
    return unit, bases, fields, offers, first, gross, prices, rewards

def device(free, gain, saved, cost, uses, trips, time_share=0):
    """Доступность ограничена свободным доходом. Время само денег не даёт."""
    cash = service(0, gain, saved, cost)[0] * uses
    time_value = max(0, free) * time_share
    return ten(max(0, min(free, cash + time_value)) * trips), cash, time_value


def route(hauls, prices, settings, sequence):
    """Первый день покупки после продажи. Перед выездом покупаем целые порции."""
    food, water = settings["crackers"], settings["bottle"]
    wallet = revenue = carrier = 0
    period = settings["period"]
    rate = prices["FirstPayment"]
    bought = {}
    food_use = settings["food"] + settings["visit"]
    water_use = settings["water"] + settings["visit"]

    def restock(level, use, portion, price):
        count = max(0, math.ceil((use - level) / portion))
        return level + count * portion, count * price

    for day, haul in enumerate(hauls, 1):
        if day > 1:
            food, fc = restock(food, food_use, settings["can"], prices["Can"])
            water, wc = restock(water, water_use, settings["bottle"], prices["Water"])
            wallet -= fc + wc
            food -= food_use
            water -= water_use
        else:
            food -= settings["visit"]
            water -= settings["visit"]
        if day >= settings["due"] and (day - settings["due"]) % period == 0:
            wallet -= rate
            rate = max(rate, (revenue + 1) // 2)
            revenue = 0
        if wallet < 0:
            return bought, day
        sale = haul[carrier]
        wallet += sale
        if day > settings["incident"]:
            revenue += sale
        reserve = max(KIT, restock(food, food_use, settings["can"], prices["Can"])[1]
                      + restock(water, water_use, settings["bottle"], prices["Water"])[1])
        if day >= settings["incident"]:
            reserve += rate
        if len(bought) < len(sequence):
            target = sequence[len(bought)]
            if wallet >= prices[target] + reserve:
                wallet -= prices[target]
                bought[target] = day
                carrier = 1 if target == "Backpack" else 2
    return bought, None


def render(path, changes):
    """Сохранить форматирование JSON. После подстановки сверить всё дерево."""
    text = path.read_text(encoding="utf-8")
    expected = json.loads(text)
    for section, updates in changes.items():
        for record in expected[section]:
            record.update(updates.get(record["id"], {}))

    def patch(match):
        key = match[1]
        chunk = match[0]
        section = "items" if '"modelId"' in chunk else "models" if '"baseValue"' in chunk else "quests"
        for field, value in changes.get(section, {}).get(key, {}).items():
            pattern = rf'("{field}"\s*:\s*)\d+'
            chunk, count = re.subn(pattern, rf'\g<1>{value}', chunk)
            if not count:
                raise ValueError(f"{key} — нет поля {field}")
        return chunk

    pattern = r'"id":\s*"([^"]+)"(?:(?!\n    \{).)*' if path == QUESTS else r'"id":\s*"([^"]+)"(?:(?!"id":).)*'
    result = re.sub(pattern, patch, text, flags=re.S)
    if json.loads(result) != expected:
        raise ValueError(f"Ошибка подстановки в {path}")
    return result


def files(bases, fields, prices, rewards):
    constants = "".join(f"        internal const int {key} = {value};\n" for key, value in prices.items())
    return {
        CATALOG: render(CATALOG, {"models": {k: {"baseValue": v} for k, v in bases.items()}, "items": fields}),
        QUESTS: render(QUESTS, {"quests": {k: {"reward": v} for k, v in rewards.items()}}),
        GENERATED: ("// Generated by AgentScripts/Authoring/Pricing.py build --write.\n"
                    "namespace TrashHunter\n{\n    internal static class EconomyPrices\n    {\n"
                    + constants + "    }\n}\n")
    }


def check_pricing(data, sample, calculated):
    # Смена всех исходных сумм должна оставлять расчёт неизменным.
    _, bases, fields, _, _, _, prices, rewards = calculated
    amounts = [*bases.values(), *prices.values(), *rewards.values()]
    for row in fields.values():
        amounts.extend(row.values())
    if any(n < 0 or n % 10 for n in amounts):
        raise ValueError("Цена должна быть неотрицательной и кратной 10 ₽")
    altered = read(CATALOG)
    if altered != data:
        raise ValueError("Каталог изменился во время проверки")
    for model in altered["models"]:
        model["baseValue"] = 99999
    money = {"conditionDiscount", "lightDirtDiscount", "heavyDirtDiscount",
             "specialistFee", "specialistSaleValue", "scrapValue"}
    for item in altered["items"]:
        for field in money.intersection(item):
            item[field] = 99999
    if calculate(altered, sample) != calculated:
        raise ValueError("Расчёт зависит от исходных сумм каталога")
    # Обычные константы цен и прямые списания должны брать сумму из расчёта.
    literal = re.compile(r"\b(?:const\s+|static\s+readonly\s+)?(?:int|long)\s+\w*(?:Price|Fee|Reward)\s*=\s*>?\s*[1-9]"
                         r"|\.cash\s*[-+]=\s*[1-9]", re.I)
    for path in (GAME / "Runtime").rglob("*.cs"):
        if path != GENERATED and literal.search(path.read_text(encoding="utf-8-sig")):
            raise ValueError(f"Фиксированная сумма вне расчёта — {path}")


def catalog_quotes(data, calculated):
    _, bases, fields, offers, _, _, prices, _ = calculated
    models = {m["id"]: m for m in data["models"]}
    tiers = {b["id"]: b["tier"] for b in data["brands"]}
    result = {}
    for item in data["items"]:
        key, model = item["id"], item["modelId"]
        row = models[model]
        price = fields.get(key, {})
        brands = [item.get("brandId") or row.get("referenceBrandId")]
        if not item.get("fixedBrand"):
            brands = [row.get("referenceBrandId"), *row.get("alternateBrandIds", [])]
        for brand in brands:
            tier = tiers[brand] if brand else 1
            for dirt in range(3):
                normal = tea = appraisal = 0
                repaired = None
                if item["priceState"] != "excluded":
                    normal = offers[f"{key}:{tier}:{dirt}"][0]
                    if normal <= 0:
                        raise ValueError(f"{key} — нулевая продажа для {brand}, грязь {dirt}")
                    tea = ten(Fraction(normal * 105, 100))
                    if model == "sv17":
                        appraisal = max(10, ten(Fraction(normal, 10)))
                    if "specialistFee" in price or item.get("benchCheck") in (2, 4):
                        repaired = normal + price["conditionDiscount"] - (
                            bases[model] - price.get("specialistSaleValue", bases[model]))
                        fee = price.get("specialistFee", prices["RadioDial"] if item.get("benchCheck") == 4 else 0)
                        if fee and service(normal, repaired)[1] != fee:
                            raise ValueError(f"{key} — неверный тариф для {brand}, грязь {dirt}")
                pawn = rare = None
                if not dirt and model in ("sv17", "sv04", "rp07"):
                    pawn = ten(Fraction((repaired or normal) * 125, 100))
                    if model == "sv17":
                        rare = pawn + prices["Rare"]
                result[key, brand or "", dirt] = (normal, tea, appraisal, repaired, price.get("scrapValue"), pawn, rare)
    return result


def check_catalog(expected, prices, rewards):
    rows = read(ROOT / "Logs/pricing-catalog.json")
    actual = {(r["key"], r["brand"] or "", r["dirt"]):
              (r["normal"], r["tea"], r["appraisal"], r["repaired"], r["scrap"], r["pawn"], r["rare"]) for r in rows}
    for k in expected.keys() | actual.keys():
        if expected.get(k) != actual.get(k):
            raise ValueError(f"{k} — расчёт {expected.get(k)}, Unity {actual.get(k)}")
    if len(rows) != len(expected):
        raise ValueError("Повторные строки проверки продаж")
    purchases = read(ROOT / "Logs/pricing-purchases.json")
    if purchases["costs"] != prices:
        raise ValueError("Набор тарифов или суммы покупок расходятся с Unity")
    orders = {r["id"]: (r["normal"], r["tea"]) for r in purchases["checkedOrders"]}
    if orders != {k: (v, ten(Fraction(v * 105, 100))) for k, v in rewards.items()}:
        raise ValueError("Выплаты за заказы расходятся с Unity")


def check_unity(sample, revenues_by_name, data, fields, offers):
    if sample != capture():
        raise ValueError("Состав партий изменился, обновите выборку и повторите расчёт")
    for name, rows in revenues_by_name.items():
        actual = read(ROOT / f"Logs/pricing-{name}.json")["revenue"]
        if actual != rows:
            raise ValueError(f"Выручка {name} расходится с Unity")
    refs = {b["id"]: b["tier"] for b in data["brands"]}
    tiers = {m["id"]: refs.get(m.get("referenceBrandId"), 1) for m in data["models"]}
    expected = {}
    for item in data["items"]:
        key = item["id"]
        price = fields.get(key, {})
        if "specialistFee" not in price:
            continue
        for degree, dirt in enumerate(("Clean", "Light", "Heavy")):
            before = offers[f'{key}:{tiers[item["modelId"]]}:{degree}'][0]
            after = price["specialistSaleValue"] - price.get(dirt.lower() + "DirtDiscount", 0)
            if service(before, after)[0] <= price["specialistFee"]:
                raise ValueError(f"Невыгодная работа {key}")
            expected[key, dirt] = before, after, price["specialistFee"]
    rows = read(ROOT / "Logs/pricing-repairs.json")
    actual = {(r["key"], r["dirt"]): (r["before"], r["after"], r["fee"]) for r in rows}
    if expected != actual or len(rows) != len(expected):
        raise ValueError("Ремонт расходится с Unity")
    print(f"Сверка с Unity пройдена. Партий — {sum(map(len, revenues_by_name.values()))}, ремонтов — {len(rows)}.")


def daily_rows(sample, offers, first, gross):
    return {"1": first, **{str(d): revenues(sample, offers, str(d)) for d in range(2, 6)}, "6": gross}


def report(sample, rows, prices):
    settings = sample["settings"]
    first, gross = rows["1"], rows["6"]
    print("Старт / сумка / рюкзак / тачка, ₽. Последние три значения — после резерва и припасов.")
    for p in (10, 50, 90):
        start = percentile([r[0] for r in first], p)
        regular = [percentile(col, p) for col in zip(*gross)]
        free = [g - max(prices["FirstPayment"] / settings["period"], g / 2) - KIT for g in regular]
        print(f"P{p}", start, regular, free)
        for path in (["Cart"], ["Backpack", "Cart"]):
            bought, shortage = route([[start]] + [regular] * 17, prices, settings, path)
            print("  ", path, "дни покупки", bought, "дефицит на день", shortage or "—")
    paired = []
    for day, amounts in rows.items():
        it = iter(amounts)
        paired.append([next(it) if batch is not None else None for batch in sample[day]])
    runs = [run for run in zip(*paired) if None not in run]
    print(f"Дни 1–6, полных последовательностей {len(runs)} из {len(paired[0])}.")
    for path in (["Cart"], ["Backpack", "Cart"]):
        purchases = [route(run, prices, settings, path)[0] for run in runs]
        for target in path:
            days = Counter(row.get(target, 7) for row in purchases)
            print("  ", path, target, "покупки по дням", [days[d] for d in range(1, 7)], "не куплено", days[7])
    print("Тарифы, ₽", prices)


def amount(value):
    n = int(value)
    if n < 0:
        raise argparse.ArgumentTypeError("Ожидается неотрицательное число")
    return n


def positive(value):
    n = amount(value)
    if n == 0:
        raise argparse.ArgumentTypeError("Ожидается положительное число")
    return n


def run():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest="command", required=True)
    item = commands.add_parser("item", help="чистая вещь и предложение с уценками")
    item.add_argument("--cells", type=positive, required=True, help="занятые ячейки формы")
    item.add_argument("--tier", type=int, choices=range(1, 6), required=True)
    item.add_argument("--state", choices=("intact", "worn", "broken"), default="intact")
    item.add_argument("--dirt", type=int, choices=(0, 1, 2), default=0)
    work = commands.add_parser("service", help="тариф разовой услуги")
    work.add_argument("--before", type=amount, required=True)
    work.add_argument("--after", type=amount, required=True)
    gear = commands.add_parser("device", help="оборудование или улучшение")
    gear.add_argument("--carrier", choices=CARRIERS, required=True)
    gear.add_argument("--gain", type=amount, default=0, help="добавочная выручка за применение")
    gear.add_argument("--uses", default="1", help="применений за рейс, например 1/2")
    gear.add_argument("--trips", type=positive, help="горизонт окупаемости в рейсах")
    gear.add_argument("--time-share", default="0", help="сэкономленная доля времени всего рейса")
    gear.add_argument("--rate", type=amount, default=0, help="достигнутый взнос")
    for sub in (work, gear):
        sub.add_argument("--saved", type=amount, default=0, help="устранённые расходы за применение")
        sub.add_argument("--cost", type=amount, default=0, help="новые прямые затраты за применение")
    commands.add_parser("report", help="доход и доступность переносок")
    commands.add_parser("capture", help="обновить состав партий из Logs после CheckPricing")
    commands.add_parser("audit", help="проверить весь каталог и тарифы без подключения к Unity")
    commands.add_parser("verify", help="сверить расчёт с игровыми файлами и замерами Unity")
    build = commands.add_parser("build", help="пересчитать цены игровых файлов")
    build.add_argument("--write", action="store_true", help="записать результат в проект")
    args = parser.parse_args()
    try:
        if args.command == "capture":
            PROFILE.write_text(json.dumps(capture(), indent=2) + "\n", encoding="utf-8", newline="\n")
            return
        if args.command == "service":
            benefit, fee = service(args.before, args.after, args.saved, args.cost)
            print(f"Выгода после резерва {benefit} ₽, тариф {fee} ₽, остаётся {benefit - fee} ₽.")
            return
        data, sample = read(CATALOG), read(PROFILE)
        calculated = calculate(data, sample)
        unit, bases, fields, offers, first, gross, prices, rewards = calculated
        settings = sample["settings"]
        if args.command == "item":
            factor = [0, 64, *data["brandTierPercentages"]][args.tier]
            base, damage, dirt = quote(unit, args.cells, factor, args.state, args.dirt)
            print(f"База {base} ₽, состояние −{damage} ₽, грязь −{dirt} ₽, продажа {max(0,base-damage-dirt)} ₽.")
        elif args.command == "device":
            uses, share = Fraction(args.uses), Fraction(args.time_share)
            if uses <= 0 or not 0 <= share < 1:
                raise ValueError("Частота должна быть положительной, доля времени от 0 до 1 без единицы")
            period = settings["period"]
            for p in (10, 50, 90):
                sale = percentile([r[CARRIERS.index(args.carrier)] for r in gross], p)
                free = sale - max(args.rate, prices["FirstPayment"], sale * period // 2) / period - KIT
                price, cash, time = device(free, args.gain, args.saved, args.cost, uses, args.trips or period, share)
                wait = math.ceil(price / free) if free > 0 and price else "—"
                roi = math.ceil(price / cash) if cash > 0 and price else "—"
                print(f"P{p}  свободно {free:g} ₽, эффект {float(cash):g} ₽ + время на {float(time):g} ₽,"
                      f" цена {price} ₽, копить {wait}, денежная окупаемость {roi} рейсов.")
        elif args.command == "report":
            print(f"Коэффициент {unit}, заказы {rewards}")
            report(sample, daily_rows(sample, offers, first, gross), prices)
        else:
            for path, result in files(bases, fields, prices, rewards).items():
                if path.exists() and path.read_text(encoding="utf-8") == result:
                    continue
                if args.command in ("verify", "audit"):
                    raise ValueError(f"Прайс устарел — {path}")
                print(path)
                if args.write:
                    path.write_text(result, encoding="utf-8", newline="\n")
            if args.command in ("verify", "audit"):
                check_pricing(data, sample, calculated)
                expected = catalog_quotes(data, calculated)
                print(f"Предметов — {len(data['items'])}, моделей — {len(bases)}, вариантов — {len(expected)}, "
                      f"тарифов — {len(prices)}, заказов — {len(rewards)}.")
            if args.command == "verify":
                check_catalog(expected, prices, rewards)
                check_unity(sample, daily_rows(sample, offers, first, gross), data, fields, offers)
    except (ValueError, OSError, ZeroDivisionError) as exc:
        parser.error(str(exc))


if __name__ == "__main__":
    run()
