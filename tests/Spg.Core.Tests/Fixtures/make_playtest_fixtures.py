"""Writes the two hand-specified playtest fixtures next to this file (playtest-checks.json, playtest-time.json).

Usage: python tests/Spg.Core.Tests/Fixtures/make_playtest_fixtures.py tests/Spg.Core.Tests/Fixtures

Each line below is one record as (type, wall, unpaused, fields). Ticks are unpaused seconds x 7 (7 ticks/s at 1x).
The expected numbers in PlaytestAnalyzerTests.cs are worked out by hand from these timelines.
"""
import json, sys, os

out = sys.argv[1]

def header(seed, start="2026-11-20T10:00:00"):
    return {
        "build": "0.1.0+fixture", "seed": seed, "startSpeed": 1, "windowWidth": 1280, "windowHeight": 720,
        "startedLocal": start,
        "configHashes": {"balance.json": "aaaaaaaaaaaa", "demands.json": "bbbbbbbbbbbb", "names.json": "cccccccccccc", "verdict.json": "dddddddddddd"},
        "ticksPerSecondAt1x": 7, "ticksPerYear": 72, "speeds": [0.75, 1, 2, 4], "speedNames": ["Slow", "Normal", "Fast", "Fastest"],
    }

def rec(t, wall, unpaused=None, **f):
    unpaused = wall if unpaused is None else unpaused
    r = {"$type": t, "tick": round(unpaused * 7), "wall": wall, "unpaused": unpaused}
    r.update(f)
    return r

def shown(wall, did, kind, subject=None, house=None, slot=0, open_=1, speed=1, unp=None, pk=None):
    f = {"demandId": did, "kind": kind, "slot": slot, "cardsOpen": open_, "speed": speed}
    if pk: f["prayerKind"] = pk
    if subject is not None: f["subjectId"] = subject
    if house is not None: f["subjectHouseId"] = house
    return rec("cardShown", wall, unp, **f)

def answered(wall, did, tag, option="x", cost=0, unp=None):
    r = rec("answered", wall, unp, demandId=did, optionId=option, tag=tag, cost=cost)
    r["landedTick"] = r["tick"] + 1
    return r

def timed(wall, did, tag="neutral", option="town", unp=None):
    return rec("timedOut", wall, unp, demandId=did, optionId=option, tag=tag)

# ---- Fixture 1: checks and timeouts (no pauses) ----
checks = [
    rec("inspected", 1.0, villagerId=11, how="map"),
    rec("inspected", 2.0, how="deselect"),
    # 1 trial: Find -> check; 6.0 s; check->answer 4.0; right
    shown(10.0, 1, "trial", 5, 2),
    rec("findPressed", 12.0, demandId=1),
    answered(16.0, 1, "right", "pardon"),
    # 2 prayer: inspect subject -> check; 5.0 s; c->a 4.0; need
    shown(20.0, 2, "prayer", 7, 3, pk="Food"),
    rec("inspected", 21.0, villagerId=7, how="board"),
    answered(25.0, 2, "need", "grant", 25),
    # 3 prayer: hover subject's house -> check; 8.0 s; c->a 5.0; whim
    shown(30.0, 3, "prayer", 9, 4, pk="House"),
    rec("houseHovered", 33.0, houseId=4),
    rec("houseHovered", 34.0),
    answered(38.0, 3, "whim", "grant", 30),
    # 4 trial: subject inspected before and after, not during -> no check; 1.0 s (quick); wrong
    shown(40.0, 4, "trial", 11, 6),
    answered(41.0, 4, "wrong", "punish", 10),
    rec("inspected", 45.0, villagerId=11, how="map"),
    # 5 strangers: hovered; 3.0 s; right; not measurable
    shown(50.0, 5, "strangers"),
    rec("cardHovered", 51.0, demandId=5),
    answered(53.0, 5, "right", "welcome"),
    # 6 trial: subject already in the inspector when shown -> check at shown; 10.0 s; c->a 10.0; neutral
    rec("inspected", 58.0, villagerId=13, how="map"),
    shown(60.0, 6, "trial", 13, 8),
    answered(70.0, 6, "neutral", "town"),
    # timeouts
    shown(80.0, 7, "prayer", 15, 9, slot=0, open_=1, pk="Repeal"),
    shown(82.0, 8, "trial", 17, 10, slot=1, open_=2),
    rec("cardHovered", 83.0, demandId=8),
    shown(84.0, 9, "prayer", 19, 11, slot=2, open_=3, pk="Food"),
    rec("cardHovered", 85.0, demandId=9),
    rec("findPressed", 86.0, demandId=9),
    shown(86.0, 10, "strangers", slot=0, open_=4),
    shown(87.0, 11, "strangers", slot=1, open_=5),
    rec("cardHovered", 90.0, demandId=10),
    timed(100.0, 7, "whim", "unanswered"),
    rec("findPressed", 101.0, demandId=7),  # after its timeout: not a check
    timed(105.0, 8),
    timed(110.0, 9, "need", "unanswered"),
    timed(112.0, 10),
    timed(113.0, 11),
    shown(120.0, 12, "prayer", 21, 12, pk="House"),
    rec("dropped", 125.0, demandId=12, reason="subject gone"),
    rec("houseHovered", 126.0, houseId=11),  # card 9 is closed: not a check
    rec("runEnded", 130.0, reason="reset", townLost=False, realMinutes=2.17, years=12.6, peakPopulation=40,
        outcome="Win", title="The Wise Judge", criteria=[{"id": "conscience", "score": 0.5, "weight": 2.0}]),
]

# ---- Fixture 2: time - load, pause, speed, markers, minutes, answers ----
t = [
    rec("townSample", 0, year=0, chaos=0, population=2),
    shown(170, 1, "prayer", 1, 1, pk="Food"),
    shown(190, 2, "trial", 2, 2, slot=1, open_=2),
    rec("speedChanged", 200, speed=0, previousSpeed=1, cardsOpen=2),
    rec("commandRejected", 205, 200, command="BlessCommand", reason="Time stands still.", paused=True),
    rec("commandRejected", 206, 200, command="AnswerDemandCommand", reason="Time stands still.", paused=True),
    rec("marker", 210, 200, marker="tooMuch", openKinds=["prayer", "trial"], chaos=40, population=30, speed=0),
    rec("speedChanged", 230, 200, speed=2, previousSpeed=0, cardsOpen=2),
    answered(235, 1, "need", "grant", 25, unp=205),
    shown(240, 3, "strangers", slot=0, open_=2, speed=2, unp=210),
    timed(245, 2, "neutral", "town", unp=215),
    rec("echoFired", 250, 220, kind="pardonedReoffends", text="Tom, whom you pardoned, stole again."),
    answered(260, 3, "right", "welcome", unp=230),
    rec("speedChanged", 270, 240, speed=0, previousSpeed=2, cardsOpen=0),
    rec("speedChanged", 280, 240, speed=1, previousSpeed=0, cardsOpen=0),
    rec("commandRejected", 290, 250, command="SmiteCommand", reason="Not enough Divine Power.", paused=False),
    rec("marker", 300, 260, marker="good", openKinds=[], chaos=50, population=35, speed=1),
    rec("townSample", 300, 260, year=26, chaos=55, population=36),
    shown(310, 4, "prayer", 4, 4, slot=0, open_=1, unp=270, pk="House"),
    shown(315, 5, "trial", 5, 5, slot=1, open_=2, unp=275),
    shown(316, 6, "prayer", 6, 6, slot=2, open_=3, unp=276, pk="Repeal"),
    rec("marker", 318, 278, marker="bored", openKinds=["prayer", "trial", "prayer"], chaos=60, population=37, speed=1),
    answered(325, 4, "whim", "grant", 30, unp=285),
    timed(330, 5, "wrong", "town", unp=290),
    answered(336, 6, "need", "grant", 0, unp=296),
    rec("runEnded", 360, 320, reason="reset", townLost=True, realMinutes=6.0, years=31.0, peakPopulation=37,
        outcome="Lose", title="The Careless God", criteria=[]),
    rec("endAnswers", 365, 320, threeCards=4, checking=2, note="Three at once was a lot."),
]

def write(name, seed, records):
    log = {"version": 1, "header": header(seed), "records": records}
    with open(os.path.join(out, name), "w", encoding="utf-8", newline="\n") as f:
        json.dump(log, f, indent=2, ensure_ascii=False)
        f.write("\n")

write("playtest-checks.json", 101, checks)
write("playtest-time.json", 102, t)
print("ok")
