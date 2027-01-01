"""Build the status report from data.json and assessment.yml.

Usage: python factory/scripts/report.py 2027-01-29 [--language de]

Writes one self-contained HTML file with five pages of 1600 x 900 pixels. The labels exist in
English and German. Titles of risks, points and requirements stay as they were written.
"""

import argparse
import json
import sys
from collections import Counter
from datetime import date, timedelta
from html import escape
from pathlib import Path

from contrast import DEFAULT_TOKENS, resolve
from report_data import HIGH_SCORE, REPORTS, load, score
from trees import DiskTree, git

STATES = ["approved", "designed", "built", "released"]
LEVELS = ["low", "medium", "high"]
# The brand has no red, so "red" is dark with its own symbol. The word is always there, too.
LIGHTS = {"green": ("success", "✓"), "yellow": ("warning", "!"), "red": ("stop", "✕")}
ROWS_PER_LIST = 7

TEXTS = {
    "en": {
        "title": "Status report", "overview": "Overview", "plan": "Project plan", "requirements": "Requirements",
        "risks": "Risks", "points": "Open points and decisions", "no_data": "no data", "none": "none",
        "green": "Green", "yellow": "Yellow", "red": "Red", "status": "Overall",
        "built": "Requirements built", "criteria": "Criteria with a user test", "released": "Requirements released",
        "high_risks": "High risks", "open_points": "Open points", "overdue": "Points overdue",
        "of": "of", "source": "Source", "since": "since", "on": "on", "first": "first report", "same": "no change since",
        "top_risks": "Top risks", "next": "Next milestone", "decisions": "Decisions needed", "more": "and {n} more",
        "planned": "planned", "actual": "actual", "today": "Report date", "running": "running", "ahead": "not reached", "milestones": "Milestones",
        "state": "By state", "topic": "By topic", "topic_source": "built or released, of all requirements of the topic",
        "s_approved": "approved", "s_designed": "designed", "s_built": "built", "s_released": "released",
        "probability": "Probability", "impact": "Impact", "low": "low", "medium": "medium", "high": "high",
        "risk": "Risk", "measure": "Measure", "owner": "Owner", "due": "Due", "point": "Open point", "decision": "Decision",
        "overdue_mark": "overdue", "example": "Contains example data from the setup", "commit": "commit",
        "copy": "Copy as PNG", "download": "Download PNG", "copied": "Copied", "failed": "Not possible in this browser. Use the download or the Snipping Tool.",
    },
    "de": {
        "title": "Statusbericht", "overview": "Überblick", "plan": "Projektplan", "requirements": "Anforderungen",
        "risks": "Risiken", "points": "Offene Punkte und Entscheidungen", "no_data": "keine Daten", "none": "keine",
        "green": "Grün", "yellow": "Gelb", "red": "Rot", "status": "Gesamt",
        "built": "Anforderungen gebaut", "criteria": "Kriterien mit User-Test", "released": "Anforderungen veröffentlicht",
        "high_risks": "Hohe Risiken", "open_points": "Offene Punkte", "overdue": "Punkte überfällig",
        "of": "von", "source": "Quelle", "since": "seit", "on": "am", "first": "erster Bericht", "same": "unverändert seit",
        "top_risks": "Wichtigste Risiken", "next": "Nächster Meilenstein", "decisions": "Nötige Entscheidungen", "more": "und {n} weitere",
        "planned": "geplant", "actual": "tatsächlich", "today": "Berichtstag", "running": "läuft", "ahead": "noch nicht erreicht", "milestones": "Meilensteine",
        "state": "Nach Status", "topic": "Nach Thema", "topic_source": "gebaut oder veröffentlicht, von allen Anforderungen des Themas",
        "s_approved": "freigegeben", "s_designed": "entworfen", "s_built": "gebaut", "s_released": "veröffentlicht",
        "probability": "Wahrscheinlichkeit", "impact": "Auswirkung", "low": "niedrig", "medium": "mittel", "high": "hoch",
        "risk": "Risiko", "measure": "Maßnahme", "owner": "Zuständig", "due": "Fällig", "point": "Offener Punkt", "decision": "Entscheidung",
        "overdue_mark": "überfällig", "example": "Enthält Beispieldaten aus dem Setup", "commit": "Commit",
        "copy": "Als PNG kopieren", "download": "PNG herunterladen", "copied": "Kopiert", "failed": "In diesem Browser nicht möglich. Nimm den Download oder das Snipping Tool.",
    },
}

STYLE = """
* { box-sizing: border-box; margin: 0; padding: 0; }
.page { position: relative; width: 1600px; height: 900px; overflow: hidden; padding: 48px 64px 0; background: var(--page-background);
  color: var(--page-text); font: 24px/1.35 Arial, sans-serif; }
.page header { display: flex; align-items: center; gap: 24px; padding-bottom: 24px; }
.logo { position: relative; width: 44px; height: 44px; }
.logo i { position: absolute; width: 28px; height: 28px; }
.logo i:first-child { right: 0; bottom: 0; background: var(--motif); }
.logo i:last-child { left: 0; top: 0; background: var(--action-background); }
h2 { flex: 1; font-size: 44px; line-height: 1.1; }
h3 { font-size: 26px; margin-bottom: 12px; }
.page footer { position: absolute; left: 64px; right: 64px; bottom: 24px; display: flex; justify-content: space-between; gap: 24px;
  color: var(--page-text-muted); font-size: 18px; }
.muted { color: var(--page-text-muted); font-size: 20px; }
.light { display: flex; align-items: center; gap: 24px; padding: 20px 24px; background: var(--panel-background); color: var(--panel-text); font-size: 28px; }
.signal { flex: none; padding: 8px 20px; font-weight: bold; }
.success { background: var(--status-success-background); color: var(--status-success-text); }
.warning { background: var(--status-warning-background); color: var(--status-warning-text); }
.stop { background: var(--page-text); color: var(--page-background); }
.figures { display: grid; grid-template-columns: repeat(6, 1fr); gap: 20px; margin: 28px 0; }
.figure { border: 2px solid var(--control-border); box-shadow: 8px 8px 0 var(--panel-background); padding: 14px 16px; }
.figure b { display: block; font-size: 42px; line-height: 1.2; }
.figure .label { display: block; font-size: 20px; min-height: 54px; }
.figure .muted { display: block; font-size: 17px; overflow-wrap: anywhere; }
.three { display: grid; grid-template-columns: 5fr 3fr 4fr; gap: 40px; }
.two { display: grid; grid-template-columns: 1fr 1fr; gap: 64px; }
li { list-style: none; padding: 7px 0; border-bottom: 1px solid var(--control-border); }
table { width: 100%; border-collapse: collapse; font-size: 21px; }
th, td { padding: 8px 12px 8px 0; border-bottom: 1px solid var(--control-border); text-align: left; vertical-align: top; }
td:first-child, .day { white-space: nowrap; }
.bar { display: inline-block; height: 28px; background: var(--chart-bar); vertical-align: middle; }
.matrix { border-collapse: separate; border-spacing: 6px; table-layout: fixed; }
.matrix th { border: 0; font-size: 20px; }
.matrix td { height: 96px; border: 2px solid var(--control-border); padding: 8px; font-weight: bold; font-size: 22px; }
.matrix td.hot { background: var(--panel-background); border-width: 5px; }
svg text { font: 20px Arial, sans-serif; fill: var(--page-text); }
"""

SCRIPT = """
const text = JSON.parse(document.getElementById('texts').textContent);
// Draws the page with the browser itself: HTML inside an SVG, then onto a canvas. Nothing leaves this computer.
async function png(page) {
  const styles = [...document.querySelectorAll('style')].map(s => s.textContent).join('\\n').replaceAll(':root', '.page');
  const html = new XMLSerializer().serializeToString(page);
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="900"><foreignObject width="1600" height="900">`
    + `<div xmlns="http://www.w3.org/1999/xhtml"><style>${styles.replaceAll('&', '&amp;').replaceAll('<', '&lt;')}</style>${html}</div></foreignObject></svg>`;
  const image = new Image();
  image.src = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(svg);
  await image.decode();
  const canvas = Object.assign(document.createElement('canvas'), { width: 1600, height: 900 });
  canvas.getContext('2d').drawImage(image, 0, 0);
  return new Promise((done, failed) => canvas.toBlob(blob => blob ? done(blob) : failed(new Error('no image')), 'image/png'));
}
for (const bar of document.querySelectorAll('.tools')) {
  const page = document.getElementById(bar.dataset.page), message = bar.querySelector('output');
  const run = action => async () => {
    try { await action(); } catch { message.textContent = text.failed; }
  };
  bar.querySelector('[data-action=copy]').addEventListener('click', run(async () => {
    await navigator.clipboard.write([new ClipboardItem({ 'image/png': png(page) })]);
    message.textContent = text.copied;
  }));
  bar.querySelector('[data-action=download]').addEventListener('click', run(async () => {
    const link = Object.assign(document.createElement('a'), { href: URL.createObjectURL(await png(page)), download: `${page.dataset.file}.png` });
    link.click();
    URL.revokeObjectURL(link.href);
  }));
}
"""


class Report:
    def __init__(self, data: dict, assessment: dict | None, language: str):
        self.data, self.assessment = data, assessment
        self.t = TEXTS[language]
        self.language = language

    # Small parts

    def day(self, iso: str | None) -> str:
        if iso is None:
            return self.t["no_data"]
        d = date.fromisoformat(iso)
        return d.strftime("%d.%m.%Y") if self.language == "de" else f"{d.day} {d:%b %Y}"

    def or_no_data(self, value) -> str:
        return self.t["no_data"] if value is None else escape(str(value))

    def due(self, item: dict) -> str:
        late = item.get("due", self.data["date"]) < self.data["date"]
        mark = f' <span class="warning">! {self.t["overdue_mark"]}</span>' if late else ""
        return self.day(item.get("due")) + mark

    def rows(self, items: list | None, render, limit: int = ROWS_PER_LIST) -> str:
        """List entries, at most as many as fit. The rest is counted, never dropped silently."""
        if items is None:
            return f"<li>{self.t['no_data']}</li>"
        if not items:
            return f"<li>{self.t['none']}</li>"
        shown = "".join(f"<li>{render(item)}</li>" for item in items[:limit])
        rest = len(items) - limit
        return shown + (f"<li>{self.t['more'].format(n=rest)}</li>" if rest > 0 else "")

    def figure(self, name: str) -> str:
        t, item = self.t, self.data["figures"][name]
        value = self.or_no_data(item["value"])
        if item["value"] is not None and item["total"] is not None:
            value += f" <small>{t['of']} {item['total']}</small>"
        if self.data["previous"] is None:
            change = t["first"]
        elif item["previous"] is None or item["value"] is None:
            change = t["no_data"]
        elif item["total"] != item.get("previous_total"):
            # "No change" would be wrong if there are more requirements than before.
            change = f"{item['previous']} {t['of']} {item['previous_total']} {t['on']} {self.day(self.data['previous'])}"
        else:
            difference = item["value"] - item["previous"]
            change = f"{difference:+d} {t['since']} " if difference else f"{t['same']} "
            change += self.day(self.data["previous"])
        return (
            f'<div class="figure"><span class="label">{t[name]}</span><b>{value}</b>'
            f'<span class="muted">{change}</span><span class="muted">{t["source"]}: {escape(item["source"])}</span></div>'
        )

    # Pages

    def overview(self) -> str:
        t, data = self.t, self.data
        if self.assessment:
            kind, symbol = LIGHTS[self.assessment["light"]]
            light = f'<span class="signal {kind}">{symbol} {t[self.assessment["light"]]}</span><span>{escape(self.assessment["reason"])}</span>'
            by_id = {risk["id"]: risk for risk in data["risks"] or []}
            top = [by_id[i] for i in self.assessment.get("top_risks", [])] if data["risks"] is not None else None
        else:
            light, top = f"<span>{t['status']}: {t['no_data']}</span>", None
        upcoming = None
        if data["plan"] is not None:
            left = [m for m in data["plan"]["milestones"] if "actual" not in m]
            upcoming = sorted(left, key=lambda m: m.get("planned", "9999"))[:1]
        return (
            f'<div class="light">{light}</div>'
            f'<div class="figures">{"".join(self.figure(name) for name in data["figures"])}</div>'
            f'<div class="three"><div><h3>{t["top_risks"]}</h3><ul>{self.rows(top, lambda r: escape(r["id"] + " " + r["title"]))}</ul></div>'
            f'<div><h3>{t["next"]}</h3><ul>{self.rows(upcoming, lambda m: escape(m["name"]) + "<br>" + self.day(m.get("planned")))}</ul></div>'
            f'<div><h3>{t["decisions"]}</h3><ul>{self.rows(data["decisions"], lambda d: escape(d["title"]), 4)}</ul></div></div>'
        )

    def plan(self) -> str:
        t, plan, today = self.t, self.data["plan"], date.fromisoformat(self.data["date"])
        if plan is None:
            return f"<p>{t['no_data']}</p>"
        periods = [p for phase in plan["phases"] for p in (phase.get("planned"), phase.get("actual")) if p]
        days = [d for p in periods for d in p.values()] + [d for m in plan["milestones"] for k, d in m.items() if k != "name"]
        dates = [date.fromisoformat(d) for d in days] + [today]
        first, last = min(dates) - timedelta(days=1), max(dates) + timedelta(days=3)
        left, width = 400, 1040

        def x(day: date | str) -> float:
            day = date.fromisoformat(day) if isinstance(day, str) else day
            return left + (day - first).days / (last - first).days * width

        def block(period: dict, y: float, style: str) -> str:
            end = date.fromisoformat(period["end"]) if "end" in period else today
            start = x(period["start"])
            # A period contains its last day.
            return f'<rect x="{start:.0f}" y="{y}" width="{max(x(end + timedelta(days=1)) - start, 8):.0f}" height="20" {style}/>'

        row = min(64, 400 // max(len(plan["phases"]), 1))
        bottom = 50 + row * len(plan["phases"])
        parts = []
        step = max((last - first).days // 8, 1)
        for offset in range(0, (last - first).days + 1, step):
            tick = first + timedelta(days=offset)
            label = f"{tick:%d.%m.}" if self.language == "de" else f"{tick.day} {tick:%b}"
            parts.append(f'<line x1="{x(tick):.0f}" x2="{x(tick):.0f}" y1="34" y2="{bottom + 92}" stroke="var(--panel-background)" stroke-width="2"/>'
                         f'<text x="{x(tick):.0f}" y="24" text-anchor="middle">{label}</text>')
        parts.append(f'<line x1="{x(today):.0f}" x2="{x(today):.0f}" y1="34" y2="{bottom + 100}" stroke="var(--page-text)" stroke-width="3" stroke-dasharray="9 6"/>'
                     f'<text x="{x(today) + 8:.0f}" y="{bottom + 122}">{t["today"]}</text>')
        for index, phase in enumerate(plan["phases"]):
            y = 50 + index * row
            parts.append(f'<text x="0" y="{y + 28}" style="font-weight:bold">{escape(phase["name"])}</text>')
            if "planned" in phase:
                parts.append(block(phase["planned"], y, 'fill="var(--page-background)" stroke="var(--chart-bar)" stroke-width="3"'))
            if "actual" in phase:
                parts.append(block(phase["actual"], y + 24, 'fill="var(--chart-bar)"'))
                if "end" not in phase["actual"]:
                    parts.append(f'<text x="{x(today + timedelta(days=1)) + 8:.0f}" y="{y + 41}">{t["running"]}</text>')
        y = bottom + 50
        parts.append(f'<text x="0" y="{y + 7}" style="font-weight:bold">{t["milestones"]}</text>')
        for number, milestone in enumerate(plan["milestones"], 1):
            when = milestone.get("actual") or milestone.get("planned")
            if when:
                fill, colour = ("var(--chart-bar)", "var(--action-text)") if "actual" in milestone else ("var(--page-background)", "var(--page-text)")
                parts.append(f'<rect x="{x(when) - 15:.0f}" y="{y - 15}" width="30" height="30" fill="{fill}" stroke="var(--chart-bar)" stroke-width="3"/>'
                             f'<text x="{x(when):.0f}" y="{y + 7}" text-anchor="middle" style="fill:{colour};font-weight:bold">{number}</text>')
        legend = (f'<rect x="1000" y="{bottom + 104}" width="40" height="20" fill="var(--page-background)" stroke="var(--chart-bar)" stroke-width="3"/>'
                  f'<text x="1050" y="{bottom + 122}">{t["planned"]}</text>'
                  f'<rect x="1200" y="{bottom + 104}" width="40" height="20" fill="var(--chart-bar)"/><text x="1250" y="{bottom + 122}">{t["actual"]}</text>')
        table = "".join(
            f"<tr><td>{n}</td><td>{escape(m['name'])}</td><td>{self.day(m.get('planned'))}</td><td>{self.day(m['actual']) if 'actual' in m else t['ahead']}</td></tr>"
            for n, m in enumerate(plan["milestones"], 1)
        )
        return (
            f'<svg width="1472" height="{bottom + 136}" viewBox="0 0 1472 {bottom + 136}">{"".join(parts)}{legend}</svg>'
            f'<table style="margin-top:12px"><tr><th></th><th>{t["milestones"]}</th><th>{t["planned"]}</th><th>{t["actual"]}</th></tr>{table}</table>'
        )

    def requirements(self) -> str:
        t, items = self.t, self.data["requirements"]
        states = Counter(item["state"] for item in items)
        largest = max(states.values(), default=1)
        by_state = "".join(
            f'<tr><td style="width:190px">{t["s_" + s]}</td><td><span class="bar" style="width:{states[s] / largest * 400:.0f}px"></span> <b>{states[s]}</b></td></tr>'
            for s in STATES
        )
        topics = {}
        for item in items:
            topics.setdefault(item["topic"], []).append(item["state"] in ("built", "released"))
        by_topic = "".join(
            f'<tr><td style="width:230px">{escape(topic)}</td><td><span class="bar" style="width:{sum(done) / len(done) * 260:.0f}px"></span> '
            f"<b>{sum(done)}</b> {t['of']} {len(done)}</td></tr>"
            for topic, done in sorted(topics.items())
        )
        half = (len(items) + 1) // 2
        columns = "".join(
            "<table>" + "".join(f"<tr><td>{i['id']}</td><td>{escape(i['title'])}</td><td>{t['s_' + i['state']]}</td></tr>" for i in part) + "</table>"
            for part in (items[:half], items[half:])
        )
        return (
            f'<div class="two"><div><h3>{t["state"]}</h3><table>{by_state}</table></div>'
            f'<div><h3>{t["topic"]}</h3><p class="muted">{t["topic_source"]}</p><table>{by_topic}</table></div></div>'
            f'<div class="two" style="margin-top:20px;font-size:20px">{columns}</div>'
        ).replace("<table>", '<table style="font-size:20px">')

    def risks(self) -> str:
        t, risks = self.t, self.data["risks"]
        if risks is None:
            return f"<p>{t['no_data']}</p>"

        def cell(probability: str, impact: str) -> str:
            ids = [r["id"] for r in risks if (r.get("probability"), r.get("impact")) == (probability, impact)]
            hot = score({"probability": probability, "impact": impact}) >= HIGH_SCORE
            return f"<td{' class="hot"' if hot else ''}>{' '.join(ids)}</td>"

        matrix = "".join(
            f"<tr><th>{t[p]}</th>{''.join(cell(p, i) for i in LEVELS)}</tr>" for p in reversed(LEVELS)
        ) + f"<tr><th></th>{''.join(f'<th>{t[i]}</th>' for i in LEVELS)}</tr>"
        ordered = sorted(risks, key=lambda r: -(score(r) or 0))
        rows = "".join(
            f"<tr><td>{r['id']}</td><td><b>{escape(r['title'])}</b><br>{self.or_no_data(r.get('measure'))}</td>"
            f"<td>{self.or_no_data(r.get('owner'))}</td><td class='day'>{self.due(r)}</td></tr>"
            for r in ordered[:ROWS_PER_LIST]
        )
        rest = len(ordered) - ROWS_PER_LIST
        more = f"<p>{t['more'].format(n=rest)}</p>" if rest > 0 else ""
        return (
            f'<div style="display:grid;grid-template-columns:560px 1fr;gap:48px"><div><h3>↑ {t["probability"]} · {t["impact"]} →</h3>'
            f'<table class="matrix">{matrix}</table></div>'
            f'<div><table style="font-size:20px"><tr><th></th><th>{t["risk"]}, {t["measure"]}</th><th>{t["owner"]}</th><th style="width:150px">{t["due"]}</th></tr>{rows}</table>{more}</div></div>'
        )

    def points(self) -> str:
        t = self.t

        def table(items: list | None, title: str) -> str:
            head = f"<tr><th></th><th>{title}</th><th>{t['owner']}</th><th>{t['due']}</th></tr>"
            if not items:
                return f"<table>{head}</table><p>{t['no_data'] if items is None else t['none']}</p>"
            ordered = sorted(items, key=lambda i: i.get("due", "9999"))
            body = "".join(
                f"<tr><td>{i['id']}</td><td>{escape(i['title'])}</td><td>{self.or_no_data(i.get('owner'))}</td><td class='day'>{self.due(i)}</td></tr>"
                for i in ordered[:ROWS_PER_LIST]
            )
            rest = len(ordered) - ROWS_PER_LIST
            return f"<table>{head}{body}</table>" + (f"<p>{t['more'].format(n=rest)}</p>" if rest > 0 else "")

        return f'<div class="two"><div>{table(self.data["open_points"], t["point"])}</div><div>{table(self.data["decisions"], t["decision"])}</div></div>'

    # The file

    def html(self, colours: str) -> str:
        t, data = self.t, self.data
        sources = {
            "overview": f"reports/status/{data['date']}", "plan": "project/plan.yml", "requirements": "spec/STATUS.md",
            "risks": "project/risks.yml", "points": "project/open-points.yml, project/decisions-needed.yml",
        }
        example = f" · {t['example']}" if data["example_data"] else ""
        pages = ""
        for number, (name, source) in enumerate(sources.items(), 1):
            pages += (
                f'<div class="tools" data-page="page-{number}"><button type="button" data-action="copy">{t["copy"]}</button> '
                f'<button type="button" data-action="download">{t["download"]}</button> <output></output></div>'
                f'<section class="page" id="page-{number}" data-file="{number}-{name}"><header><div class="logo"><i></i><i></i></div><h2>{t[name]}</h2>'
                f"<span>{self.day(data['date'])}</span></header>{getattr(self, name)()}"
                f"<footer><span>{t['source']}: {source}, {t['commit']} {data['commit']}{example}</span><span>{number} / {len(sources)}</span></footer></section>"
            )
        texts = json.dumps({key: t[key] for key in ("copied", "failed")}, ensure_ascii=False)
        return (
            f'<!DOCTYPE html>\n<html lang="{self.language}"><head><meta charset="utf-8"><title>{t["title"]} {self.day(data["date"])}</title>\n'
            f"<style>:root {{ {colours} }}{STYLE}</style>\n"
            '<style>body { margin: 0; padding: 24px; width: 1648px; background: #E5E5E5; font: 16px Arial, sans-serif; } .tools { padding: 16px 0 8px; } button { font: inherit; padding: 8px 16px; }</style>\n'
            f'</head><body><h1 style="font-size:20px">{t["title"]}</h1>{pages}\n<script type="application/json" id="texts">{texts}</script>\n<script>{SCRIPT}</script></body></html>\n'
        )


def brand_colours(tokens: dict) -> str:
    def kebab(name: str) -> str:
        return "".join(f"-{c.lower()}" if c.isupper() else c for c in name).replace(".", "-")

    found = {kebab(name): resolve(tokens, name) for name in tokens["semantic"]} | {"motif": tokens["color"]["primary"]["300"]}
    return " ".join(f"--{name}: {value};" for name, value in found.items())


def main(arguments: list[str]) -> int:
    parser = argparse.ArgumentParser(description="Build a status report")
    parser.add_argument("date")
    parser.add_argument("--language", choices=TEXTS, default="en")
    options = parser.parse_args(arguments)
    root = Path(git("rev-parse", "--show-toplevel").decode().strip())
    folder = f"{REPORTS}/{options.date}"
    tree = DiskTree(root)
    if f"{folder}/data.json" not in tree.entries:
        print(f"{folder}/data.json is missing. Run python factory/scripts/report_data.py {options.date}", file=sys.stderr)
        return 1
    data = json.loads(tree.text(f"{folder}/data.json"))
    try:
        assessment = load(tree, f"{folder}/assessment.yml", "assessment")
    except ValueError as error:
        print(error, file=sys.stderr)
        return 1
    unknown = set((assessment or {}).get("top_risks", [])) - {risk["id"] for risk in data["risks"] or []}
    if unknown:
        print(f"{folder}/assessment.yml names risks that are not open: {', '.join(sorted(unknown))}", file=sys.stderr)
        return 1
    name = "index.html" if options.language == "en" else f"index.{options.language}.html"
    html = Report(data, assessment, options.language).html(brand_colours(json.loads(DEFAULT_TOKENS.read_text(encoding="utf-8"))))
    (root / folder / name).write_text(html, encoding="utf-8", newline="\n")
    print(f"Wrote {folder}/{name}")
    if assessment is None:
        print(f'There is no {folder}/assessment.yml, so the overall status says "no data".')
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
