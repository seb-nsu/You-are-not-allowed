"""Kleiner Baukasten für Würfelmodelle: schreibt aus Zahlen eine Blockbench-Datei (.bbmodel) und das fertige .glb.

Maße wie in der Art-Bible (Abschnitt 4): 16 Einheiten = 1 m, Blick nach +Z, Fußpunkt im Ursprung. Farben kommen aus der
32er-Palette und stehen als Materialfarbe im .glb, ohne Texturdateien. Teile, deren Name mit `kleidung` beginnt, färbt das
Spiel in der Spielerfarbe.
"""
from __future__ import annotations

import base64
import json
import math
import struct
import uuid
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent.parent
QUELLE = ROOT / "art" / "blockbench"
ZIEL = ROOT / "game" / "assets" / "models"
PALETTE = set((ROOT / "docs" / "art" / "palette-32.hex").read_text(encoding="utf-8").split())

# Seiten eines Würfels: Normale und vier Ecken (0 = von, 1 = bis), gegen den Uhrzeigersinn
SEITEN = {
    "north": ((0, 0, -1), ((1, 0, 0), (0, 0, 0), (0, 1, 0), (1, 1, 0))),
    "east": ((1, 0, 0), ((1, 0, 1), (1, 0, 0), (1, 1, 0), (1, 1, 1))),
    "south": ((0, 0, 1), ((0, 0, 1), (1, 0, 1), (1, 1, 1), (0, 1, 1))),
    "west": ((-1, 0, 0), ((0, 0, 0), (0, 0, 1), (0, 1, 1), (0, 1, 0))),
    "up": ((0, 1, 0), ((0, 1, 1), (1, 1, 1), (1, 1, 0), (0, 1, 0))),
    "down": ((0, -1, 0), ((0, 0, 0), (1, 0, 0), (1, 0, 1), (0, 0, 1))),
}


def linear(farbe: str) -> list[float]:
    werte = [int(farbe[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [round(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4, 6) for c in werte] + [1]


def png(farbe: str) -> str:
    """Einfarbige 16-px-Textur als data-URL, damit die Datei in Blockbench wie die übrigen Modelle aussieht."""
    zeile = b"\0" + bytes.fromhex(farbe) * 16

    def block(art: bytes, daten: bytes) -> bytes:
        return struct.pack(">I", len(daten)) + art + daten + struct.pack(">I", zlib.crc32(art + daten))

    bild = (b"\x89PNG\r\n\x1a\n" + block(b"IHDR", struct.pack(">IIBBBBB", 16, 16, 8, 2, 0, 0, 0))
            + block(b"IDAT", zlib.compress(zeile * 16)) + block(b"IEND", b""))
    return "data:image/png;base64," + base64.b64encode(bild).decode()


class Modell:
    def __init__(self, name: str) -> None:
        self.name = name
        self.gruppen: dict[str, tuple[str | None, tuple[float, float, float]]] = {}
        self.wuerfel: list[dict] = []

    def gruppe(self, name: str, ursprung=(0, 0, 0), in_: str | None = None) -> str:
        self.gruppen[name] = (in_, tuple(ursprung))
        return name

    def w(self, name: str, von, bis, farbe: str, gruppe: str | None = None, dreh=None, um=None) -> None:
        """Ein Würfel von `von` bis `bis`; `dreh` = Winkel um (x, y, z) in Grad um den Punkt `um` (Standard: Mitte)."""
        assert farbe in PALETTE, f"{self.name}/{name}: {farbe} ist nicht in der Palette"
        assert all(a < b for a, b in zip(von, bis)), f"{self.name}/{name}: leerer Würfel {von} {bis}"
        mitte = tuple((a + b) / 2 for a, b in zip(von, bis))
        namen = {x["name"] for x in self.wuerfel}
        assert name not in namen, f"{self.name}: {name} doppelt"
        self.wuerfel.append({"name": name, "von": tuple(von), "bis": tuple(bis), "farbe": farbe, "gruppe": gruppe,
                             "dreh": tuple(dreh) if dreh else None, "um": tuple(um) if um else mitte})

    def paar(self, name: str, von, bis, farbe: str, gruppe: str | None = None, dreh=None, um=None) -> None:
        """Rechts (`_r`, −x) wie angegeben und links (`_l`) gespiegelt."""
        self.w(name + "_r", von, bis, farbe, gruppe, dreh, um)
        self.w(name + "_l", (-bis[0], von[1], von[2]), (-von[0], bis[1], bis[2]), farbe, gruppe,
               (dreh[0], -dreh[1], -dreh[2]) if dreh else None, (-um[0], um[1], um[2]) if um else None)

    # ---------- Ausgabe ----------

    def schreiben(self) -> None:
        QUELLE.mkdir(parents=True, exist_ok=True)
        (QUELLE / f"{self.name}.bbmodel").write_text(json.dumps(self._bbmodel(), separators=(",", ":")) + "\n", encoding="utf-8")
        (ZIEL / f"{self.name}.glb").write_bytes(self._glb())

    def _id(self, teil: str) -> str:
        return str(uuid.uuid5(uuid.NAMESPACE_URL, f"kommst-hier-nicht-rein/{self.name}/{teil}"))

    def _bbmodel(self) -> dict:
        farben = sorted({w["farbe"] for w in self.wuerfel})
        elemente = []
        for w in self.wuerfel:
            gx, gy, gz = (b - a for a, b in zip(w["von"], w["bis"]))
            uv = {"north": (gx, gy), "south": (gx, gy), "east": (gz, gy), "west": (gz, gy), "up": (gx, gz), "down": (gx, gz)}
            e = {"name": w["name"], "box_uv": False, "from": w["von"], "to": w["bis"], "autouv": 1, "color": 0, "origin": w["um"],
                 "faces": {s: {"uv": [0, 0, min(16, a), min(16, b)], "texture": farben.index(w["farbe"])} for s, (a, b) in uv.items()},
                 "type": "cube", "uuid": self._id("w/" + w["name"])}
            if w["dreh"]:
                e["rotation"] = w["dreh"]
            elemente.append(e)

        def kinder(gruppe: str | None) -> list:
            return ([{"uuid": self._id("g/" + n), "isOpen": False, "children": kinder(n)} for n, (in_, _) in self.gruppen.items() if in_ == gruppe]
                    + [self._id("w/" + w["name"]) for w in self.wuerfel if w["gruppe"] == gruppe])

        return {
            "meta": {"format_version": "5.0", "model_format": "free", "box_uv": False}, "name": self.name, "ai_used": True,
            "resolution": {"width": 16, "height": 16}, "elements": elemente,
            "groups": [{"name": n, "uuid": self._id("g/" + n), "origin": u, "rotation": [0, 0, 0], "export": True, "visibility": True,
                        "children": []} for n, (_, u) in self.gruppen.items()],
            "outliner": kinder(None),
            "textures": [{"name": f, "id": str(i), "width": 16, "height": 16, "uv_width": 16, "uv_height": 16, "internal": True,
                          "uuid": self._id("t/" + f), "source": png(f)} for i, f in enumerate(farben)],
        }

    def _glb(self) -> bytes:
        farben = sorted({w["farbe"] for w in self.wuerfel})
        puffer, sichten, zugriffe, netze, knoten = bytearray(), [], [], [], []

        def ablegen(daten: bytes, ziel: int, **zugriff) -> int:
            while len(puffer) % 4:
                puffer.append(0)
            sichten.append({"buffer": 0, "byteOffset": len(puffer), "byteLength": len(daten), "target": ziel})
            puffer.extend(daten)
            zugriffe.append({"bufferView": len(sichten) - 1, **zugriff})
            return len(zugriffe) - 1

        for w in self.wuerfel:
            punkte, normalen, uvs = [], [], []
            for normale, ecken in SEITEN.values():
                for k, ecke in enumerate(ecken):
                    punkte.append([(w["bis"] if e else w["von"])[i] - w["um"][i] for i, e in enumerate(ecke)])
                    normalen.append(normale)
                    uvs.append(((k in (1, 2)) * 1.0, (k in (0, 1)) * 1.0))
            punkte = [[c / 16 for c in p] for p in punkte]
            indizes = [i for f in range(6) for i in (f * 4, f * 4 + 1, f * 4 + 2, f * 4, f * 4 + 2, f * 4 + 3)]
            attribute = {
                "POSITION": ablegen(b"".join(struct.pack("<3f", *p) for p in punkte), 34962, componentType=5126, count=24, type="VEC3",
                                    min=[min(p[i] for p in punkte) for i in range(3)], max=[max(p[i] for p in punkte) for i in range(3)]),
                "NORMAL": ablegen(b"".join(struct.pack("<3f", *n) for n in normalen), 34962, componentType=5126, count=24, type="VEC3"),
                "TEXCOORD_0": ablegen(b"".join(struct.pack("<2f", *u) for u in uvs), 34962, componentType=5126, count=24, type="VEC2"),
            }
            index = ablegen(struct.pack("<36H", *indizes), 34963, componentType=5123, count=36, type="SCALAR")
            netze.append({"name": w["name"], "primitives": [{"attributes": attribute, "indices": index, "material": farben.index(w["farbe"])}]})

        def ort(punkt, gruppe: str | None) -> list[float]:
            bezug = self.gruppen[gruppe][1] if gruppe else (0, 0, 0)
            return [(a - b) / 16 for a, b in zip(punkt, bezug)]

        nummer = {}
        for i, w in enumerate(self.wuerfel):
            k = {"name": w["name"], "mesh": i, "translation": ort(w["um"], w["gruppe"])}
            if w["dreh"]:
                k["rotation"] = quaternion(w["dreh"])
            knoten.append(k)
        for n, (in_, ursprung) in self.gruppen.items():
            nummer[n] = len(knoten)
            knoten.append({"name": n, "translation": ort(ursprung, in_)})
        for n in self.gruppen:
            kinder = [nummer[m] for m, (in_, _) in self.gruppen.items() if in_ == n] + [i for i, w in enumerate(self.wuerfel) if w["gruppe"] == n]
            if kinder:
                knoten[nummer[n]]["children"] = kinder
        wurzeln = [nummer[n] for n, (in_, _) in self.gruppen.items() if in_ is None] + [i for i, w in enumerate(self.wuerfel) if w["gruppe"] is None]
        while len(puffer) % 4:
            puffer.append(0)
        gltf = {
            "asset": {"version": "2.0", "generator": "tools/blockbench/bbmodell.py"}, "scene": 0, "scenes": [{"nodes": wurzeln}],
            "nodes": knoten, "meshes": netze, "accessors": zugriffe, "bufferViews": sichten, "buffers": [{"byteLength": len(puffer)}],
            "materials": [{"name": f, "pbrMetallicRoughness": {"baseColorFactor": linear(f), "metallicFactor": 0}} for f in farben],
        }
        text = json.dumps(gltf, separators=(",", ":")).encode()
        text += b" " * (-len(text) % 4)
        return (struct.pack("<4sII", b"glTF", 2, 28 + len(text) + len(puffer)) + struct.pack("<I4s", len(text), b"JSON") + text
                + struct.pack("<I4s", len(puffer), b"BIN\0") + bytes(puffer))


def quaternion(grad) -> list[float]:
    """Euler-Winkel in Grad (Reihenfolge ZYX wie in Blockbench) als glTF-Quaternion."""
    (sx, cx), (sy, cy), (sz, cz) = ((math.sin(math.radians(g) / 2), math.cos(math.radians(g) / 2)) for g in grad)
    return [sx * cy * cz - cx * sy * sz, cx * sy * cz + sx * cy * sz, cx * cy * sz - sx * sy * cz, cx * cy * cz + sx * sy * sz]
