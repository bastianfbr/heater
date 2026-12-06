#!/usr/bin/env python3
"""Génère la bannière, les aperçus et la couverture GitHub (illustrations du volet). Nécessite Google Chrome."""
import pathlib
import subprocess
import sys
import tempfile

ROOT = pathlib.Path(__file__).resolve().parents[2]
VISUALS = ROOT / "docs/visuels"
CHROME = sys.argv[1] if len(sys.argv) > 1 else "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
LOGO = (VISUALS / "logo.svg").read_text()
CSS = """<meta charset="utf-8"><style>
*{box-sizing:border-box;margin:0;padding:0}
body{background:#161616;color:#fff;font:14px/20px 'Segoe UI Variable','Segoe UI',-apple-system,sans-serif;overflow:hidden}
.v{width:360px;height:420px;background:#2c2c2c;border:1px solid #454545;border-radius:8px;overflow:hidden;display:flex;flex-direction:column;box-shadow:0 24px 60px #0008}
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


def flyout(state):
    accent, tint, edge, power, status, active = STATES[state]
    modes = "".join(
        f'<div style="{f"background:{accent};color:#1a1a1a" if i == active else ""}">{m}</div>'
        for i, m in enumerate(["Auto+", "Bas", "Moyen", "Fort", "Ventil."]))
    tiles = "".join(
        f'<div style="{f"background:#404040;border-color:{accent}" if on else ""}"><span>{n}</span><span>{"Activé" if on else "Désactivé"}</span></div>'
        for n, on in [("Oscillation", True), ("Verrou enfant", False), ("Bips sonores", True)])
    return f"""<div class="v"><div class="b">
<div class="r"><div><div class="n">Salon</div><div class="m">Mis à jour à 18:30:00</div></div><div>{power}</div></div>
<div class="r c" style="background:{tint};border-color:{edge}"><div class="t">18,5°</div><div class="s" style="color:{accent}">{status}</div></div>
<div><div class="r"><span>Consigne</span><b>19 °C</b></div><div class="bar" style="margin-top:8px"><i style="background:{accent}"></i></div></div>
<div class="g">{modes}</div><div class="k">{tiles}</div></div>
<div class="r f"><span style="color:#c5c5c5">Lecture seule</span><span>Minuterie : Désactivée</span></div></div>"""


def render(name, width, height, body, scale=2):
    with tempfile.TemporaryDirectory() as tmp:
        page = pathlib.Path(tmp) / "page.html"
        page.write_text(CSS + body)
        subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={tmp}/profile",
                        f"--force-device-scale-factor={scale}", f"--window-size={width},{height}",
                        f"--screenshot={VISUALS / name}", page.as_uri()],
                       check=True, capture_output=True, timeout=60)


logo = LOGO.replace('width="256" height="256"', 'width="96" height="96"')
render("banniere.png", 1280, 520, f"""<div style="width:1280px;height:520px;display:flex;align-items:center;justify-content:space-between;padding:0 96px">
<div style="display:flex;flex-direction:column;gap:20px;max-width:620px">{logo}
<div style="font-size:72px;line-height:80px;font-weight:600">Heater</div>
<div style="font-size:28px;line-height:38px;color:#d6d6d6">Ton chauffage Philips à un clic de l’horloge Windows.</div>
<div style="font-size:20px;color:#FF8C42;font-weight:600">En local · sans compte · sans cloud</div></div>{flyout("Chauffe")}</div>""")

cells = "".join(f'<div style="display:flex;flex-direction:column;gap:14px;align-items:center">{flyout(s)}<div style="font-size:18px;font-weight:600">{s}</div></div>' for s in STATES)
render("apercu.png", 1600, 540, f'<div style="width:1600px;height:540px;display:flex;justify-content:center;align-items:center;gap:32px">{cells}</div>')
# Aperçu social du dépôt : 1280x640 exactement, à téléverser dans les réglages GitHub.
render("cover.png", 1280, 640, f"""<div style="width:1280px;height:640px;display:flex;align-items:center;justify-content:space-between;padding:0 80px;background:radial-gradient(circle at 80% 50%,#3a281c,#161616 55%)">
<div style="display:flex;flex-direction:column;gap:22px;max-width:600px">{logo}
<div style="font-size:88px;line-height:96px;font-weight:600">Heater</div>
<div style="font-size:32px;line-height:44px;color:#d6d6d6">Ton chauffage Philips à un clic de l’horloge Windows.</div>
<div style="font-size:22px;color:#FF8C42;font-weight:600">Windows 11 · en local · sans cloud</div></div>
<div style="zoom:1.2">{flyout("Chauffe")}</div></div>""", scale=1)
print("Images générées.")
