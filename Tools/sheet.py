"""Contact sheets of the autoplay screenshots: python Tools/sheet.py"""
from pathlib import Path
from PIL import Image, ImageDraw
files = sorted(Path('Logs/shots').glob('*.png'))
for page in range(0, len(files), 30):
    sheet = Image.new('RGB', (5 * 384, 6 * 216))
    for i, f in enumerate(files[page:page + 30]):
        im = Image.open(f).convert('RGB').resize((384, 216))
        ImageDraw.Draw(im).text((6, 4), f.stem, fill=(255, 255, 0))
        sheet.paste(im, (i % 5 * 384, i // 5 * 216))
    sheet.save(f'Logs/sheet_{page // 30}.png')
    print(page // 30, len(files))
