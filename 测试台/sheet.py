"""把 bench_<名> 里的战斗截图拼成总览。用法：python sheet.py <名> [后缀，默认 t01]"""
import glob, os, sys
from PIL import Image, ImageDraw
root = os.path.join(os.environ['TEMP'], 'cs_audit'); name = sys.argv[1]; tag = sys.argv[2] if len(sys.argv) > 2 else 't01'
files = sorted(glob.glob(os.path.join(root, 'bench_' + name, f'*_{tag}.jpg')), key=os.path.getmtime)
for page in range(0, len(files), 6):
    sheet = Image.new('RGB', (1600, 1410)); draw = ImageDraw.Draw(sheet)
    for i, path in enumerate(files[page:page + 6]):
        x, y = i % 2 * 802, i // 2 * 470
        sheet.paste(Image.open(path).convert('RGB').resize((796, 448)), (x, y + 20))
        draw.text((x + 4, y + 4), os.path.basename(path)[29:-8], fill='white')
    sheet.save(os.path.join(root, f'sheet_{name}_{page // 6}.jpg'), quality=88)
print(len(files))
