"""Recorta la hoja de iconos de ForgeGUI (cuadrícula 4x4 en 1024x1024) en iconos sueltos de 256 px.
Uso: python recortar_hoja.py hoja.png carpeta_salida
Las celdas empiezan en ~18, 270, 524, 776 px y miden ~230 px (medido en la hoja generada)."""
import sys
from pathlib import Path
from PIL import Image, ImageOps

NAMES = [
    "ambar_1", "ambar_2", "ambar_3", "ambar_4",
    "nix_1", "nix_2", "nix_3", "nix_4",
    "morrigan_1", "morrigan_2", "morrigan_3", "morrigan_4",
    "dash_f", "dash_s", None, None,  # la fila 4 solo trajo 2 iconos
]
START = [18, 270, 524, 776]
CELL = 230

def main():
    sheet = Image.open(sys.argv[1]).convert("RGBA")
    assert sheet.size == (1024, 1024), sheet.size
    out = Path(sys.argv[2])
    out.mkdir(parents=True, exist_ok=True)
    for i, name in enumerate(NAMES):
        if not name:
            continue
        x, y = START[i % 4], START[i // 4]
        icon = sheet.crop((x, y, x + CELL, y + CELL)).resize((256, 256), Image.LANCZOS)
        icon.save(out / f"{name}.png")
        if name == "dash_s":  # la Retirada usa la voltereta en espejo
            ImageOps.mirror(icon).save(out / "dash_b.png")
    print("ok", len(list(out.glob("*.png"))))

if __name__ == "__main__":
    main()
