#!/usr/bin/env python3
"""Génère la bannière, les aperçus et la couverture GitHub (illustrations du volet). Nécessite Google Chrome."""
import pathlib
import subprocess
import sys
import tempfile
import time

ROOT = pathlib.Path(__file__).resolve().parents[2]
VISUALS = ROOT / "docs/visuels"
CHROME = sys.argv[1] if len(sys.argv) > 1 else "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
LOGO = (VISUALS / "logo.svg").read_text(encoding="utf-8")
CSS = """<meta charset="utf-8"><style>
*{box-sizing:border-box;margin:0;padding:0}
body{background:#161616;color:#fff;font:14px/20px 'Segoe UI Variable','Segoe UI',-apple-system,sans-serif;overflow:hidden}
.v{width:360px;height:480px;background:#2c2c2c;border:1px solid #454545;border-radius:8px;overflow:hidden;display:flex;flex-direction:column;box-shadow:0 24px 60px #0008}
.b{padding:16px;display:flex;flex-direction:column;gap:12px;flex:1}.r{display:flex;justify-content:space-between;align-items:center}
.n{font-size:20px;line-height:28px;font-weight:600}.m{font-size:12px;color:#c5c5c5}
.c{height:72px;border-radius:8px;border:1px solid;padding:0 16px}.t{font-size:40px;line-height:52px;font-weight:600}
.s{font-weight:600;max-width:170px;text-align:right}.bar{height:3px;background:#8b8b8b;border-radius:2px}.bar i{display:block;height:3px;width:50%}
.g{display:grid;grid-template-columns:repeat(5,1fr);gap:4px}.g div{height:44px;border-radius:4px;background:#373737;display:grid;place-items:center}
.k{display:grid;grid-template-columns:repeat(3,1fr);gap:8px}.k div{height:64px;border-radius:4px;border:1px solid #454545;background:#2b2b2b;font-size:12px;line-height:16px;display:flex;flex-direction:column;justify-content:center;align-items:center}
.f{height:56px;background:#202020;padding:0 16px}
</style>"""
STATES = {
    "Chauffe": ("#FF8C42", "#37281F", "#63422D", "Allumé", "Chauffe · moyen", 0),
    "Ventilation": ("#4CC2FF", "#1F2E38", "#2F4F63", "Allumé", "Ventilation · air non chauffé", 4),
    "En attente": ("#C9C9C9", "#333333", "#454545", "Allumé", "En attente", 0),
    "Éteint": ("#9A9A9A", "#333333", "#454545", "Éteint", "Éteint", None),
}


def target(accent, value=19):
    """Curseur de consigne de 15 à 30 °C avec un trait par degré (comme TickRow.cs)."""
    frac = f"{value - 15}/15"
    ticks = "".join(
        f'<div style="position:absolute;top:0;left:calc(10px + (100% - 20px) * {i}/15 - 10px);width:20px;display:flex;flex-direction:column;align-items:center;gap:2px">'
        f'<i style="display:block;width:{3 if 15 + i == value else 2}px;height:{14 if 15 + i == value else 11 if (15 + i) % 5 == 0 else 8}px;border-radius:1px;background:{accent if 15 + i == value else "#a0a0a0"}"></i>'
        f'<span style="font-size:11px;line-height:14px;color:{accent if 15 + i == value else "#c5c5c5"}">{15 + i if (15 + i) % 5 == 0 or 15 + i == value else ""}</span></div>'
        for i in range(16))
    return (f'<div><div class="r"><span>Consigne</span><b>{value} °C</b></div>'
            f'<div style="position:relative;height:32px"><div style="position:absolute;left:0;right:0;top:14px;height:4px;border-radius:2px;background:#8b8b8b"></div>'
            f'<div style="position:absolute;left:0;top:14px;height:4px;border-radius:2px;background:{accent};width:calc(10px + (100% - 20px) * {frac})"></div>'
            f'<div style="position:absolute;top:6px;left:calc((100% - 20px) * {frac});width:20px;height:20px;border-radius:50%;background:#454545;display:grid;place-items:center">'
            f'<i style="width:10px;height:10px;border-radius:50%;background:{accent}"></i></div></div>'
            f'<div style="position:relative;height:34px;margin-top:-4px">{ticks}</div></div>')


def switch(accent, on):
    """Interrupteur marche/arrêt avec son texte."""
    track = (f"background:{accent};border:1px solid {accent};justify-content:flex-end" if on
             else "background:transparent;border:1px solid #a0a0a0;justify-content:flex-start")
    knob = "#1a1a1a" if on else "#c5c5c5"
    return (f'<div style="display:flex;align-items:center;gap:12px"><span>{"Allumé" if on else "Éteint"}</span>'
            f'<span style="width:40px;height:20px;border-radius:10px;display:flex;align-items:center;padding:0 3px;{track}">'
            f'<i style="width:12px;height:12px;border-radius:6px;background:{knob}"></i></span></div>')


def flyout(state):
    accent, tint, edge, power, status, active = STATES[state]
    modes = "".join(
        f'<div style="{f"background:{accent};color:#1a1a1a" if i == active else ""}">{m}</div>'
        for i, m in enumerate(["Auto+", "Bas", "Moyen", "Fort", "Ventil."]))
    tiles = "".join(
        f'<div style="{f"background:#404040;border-color:{accent}" if on else ""}"><span>{n}</span><span>{"Activé" if on else "Désactivé"}</span></div>'
        for n, on in [("Oscillation", True), ("Verrou enfant", False), ("Bips sonores", True)])
    return f"""<div class="v"><div class="b">
<div class="r"><div><div class="n">Salon</div><div class="m">Mis à jour à 18:30:00</div></div>{switch(accent, power == "Allumé")}</div>
<div class="r c" style="background:{tint};border-color:{edge}"><div class="t">18,5°</div><div class="s" style="color:{accent}">{status}</div></div>
{target(accent)}
<div class="g">{modes}</div><div class="k">{tiles}</div></div>
<div class="r f"><span></span><span>Minuterie : Désactivée</span></div></div>"""


def render(name, width, height, body, scale=2):
    # Sous Windows, le navigateur peut tenir son profil quelques instants après la capture.
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as tmp:
        page = pathlib.Path(tmp) / "page.html"
        page.write_text(CSS + body, encoding="utf-8")
        out = VISUALS / name
        before = out.stat().st_mtime if out.exists() else 0
        run = subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={tmp}/profile",
                              f"--force-device-scale-factor={scale}", f"--window-size={width},{height}",
                              "--virtual-time-budget=3000", f"--screenshot={out}", page.as_uri()],
                             check=True, capture_output=True, timeout=60)
        for _ in range(50):  # la capture peut arriver après la fin du processus
            if out.exists() and out.stat().st_mtime != before:
                break
            time.sleep(0.2)
        if not out.exists() or out.stat().st_mtime == before:
            sys.exit(f"{name} non écrit (code {run.returncode}) : {run.stderr.decode(errors='replace')[-400:]}")


logo = LOGO.replace('width="256" height="256"', 'width="96" height="96"')
render("banniere.png", 1280, 520, f"""<div style="width:1280px;height:520px;display:flex;align-items:center;justify-content:space-between;padding:0 96px">
<div style="display:flex;flex-direction:column;gap:20px;max-width:620px">{logo}
<div style="font-size:72px;line-height:80px;font-weight:600">Heater</div>
<div style="font-size:28px;line-height:38px;color:#d6d6d6">Ton chauffage Philips à un clic de l’horloge Windows.</div>
<div style="font-size:20px;color:#FF8C42;font-weight:600">En local · sans compte · sans cloud</div></div>{flyout("Chauffe")}</div>""")

cells = "".join(f'<div style="display:flex;flex-direction:column;gap:14px;align-items:center">{flyout(s)}<div style="font-size:18px;font-weight:600">{s}</div></div>' for s in STATES)
render("apercu.png", 1600, 600, f'<div style="width:1600px;height:600px;display:flex;justify-content:center;align-items:center;gap:32px">{cells}</div>')
# Aperçu social du dépôt : 1280x640 exactement, à téléverser dans les réglages GitHub.
render("cover.png", 1280, 640, f"""<div style="width:1280px;height:640px;display:flex;align-items:center;justify-content:space-between;padding:0 80px;background:radial-gradient(circle at 80% 50%,#3a281c,#161616 55%)">
<div style="display:flex;flex-direction:column;gap:22px;max-width:600px">{logo}
<div style="font-size:88px;line-height:96px;font-weight:600">Heater</div>
<div style="font-size:32px;line-height:44px;color:#d6d6d6">Ton chauffage Philips à un clic de l’horloge Windows.</div>
<div style="font-size:22px;color:#FF8C42;font-weight:600">Windows 11 · en local · sans cloud</div></div>
<div style="zoom:1.2">{flyout("Chauffe")}</div></div>""", scale=1)
print("Images générées.")
