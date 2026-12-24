#!/usr/bin/env python3
"""Macht aus art/icon/icon.svg das Spielsymbol und das Startbild (braucht Pillow und Playwright für Node, wie papierspiel.py).

  python3 tools/icon.py

Schreibt game/assets/branding/icon.png (512 px), icon.ico (16 bis 256 px, für den Windows-Export) und splash.png.
"""
from __future__ import annotations

import subprocess
import tempfile
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
ZIEL = ROOT / "game" / "assets" / "branding"
GROESSEN = [16, 24, 32, 48, 64, 128, 256]


def main() -> None:
    svg = (ROOT / "art" / "icon" / "icon.svg").read_text(encoding="utf-8")
    ZIEL.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as ordner:
        seite, bild = Path(ordner) / "icon.html", Path(ordner) / "icon.png"
        seite.write_text(f"<style>*{{margin:0}}svg{{display:block;width:1024px}}</style>{svg}", encoding="utf-8")
        skript = ("const {chromium}=require('playwright');(async()=>{const b=await chromium.launch();"
                  "const p=await b.newPage({viewport:{width:1024,height:1024}});await p.goto('file://'+process.argv[1]);"
                  "await p.screenshot({path:process.argv[2],omitBackground:true});await b.close()})()")
        subprocess.run(["node", "-e", skript, str(seite), str(bild)], check=True)
        gross = Image.open(bild).convert("RGBA")
    symbol = gross.resize((512, 512), Image.LANCZOS)
    symbol.save(ZIEL / "icon.png")
    gross.save(ZIEL / "icon.ico", sizes=[(g, g) for g in GROESSEN])
    start = Image.new("RGB", (1920, 1080), "#0a0a0e")
    logo = gross.resize((420, 420), Image.LANCZOS)
    start.paste(logo, ((1920 - 420) // 2, (1080 - 420) // 2), logo)
    start.save(ZIEL / "splash.png")
    print(f">> {ZIEL.relative_to(ROOT)}: icon.png, icon.ico, splash.png")


if __name__ == "__main__":
    main()
