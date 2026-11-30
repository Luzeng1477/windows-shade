"""Convert the generated PNG to multi-resolution Windows ICO; no design edits."""
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parents[1]
source = root / 'assets' / 'window-shade.png'
target = root / 'assets' / 'window-shade.ico'
with Image.open(source) as image:
    image.convert('RGBA').save(target, format='ICO', sizes=[
        (16, 16), (20, 20), (24, 24), (32, 32), (40, 40),
        (48, 48), (64, 64), (128, 128), (256, 256)
    ])
print(target)
