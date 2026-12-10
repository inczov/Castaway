from PIL import Image, ImageStat
import os

paths = [
    r'Assets/Textures/water/foam.png',
    r'Assets/Textures/water/water_normal_1.png',
    r'Assets/Textures/water/water_normal_2.png',
]
for p in paths:
    im = Image.open(p).convert('RGB')
    s = ImageStat.Stat(im)
    print(os.path.basename(p), 'mean', [round(v, 1) for v in s.mean], 'std', [round(v, 1) for v in s.stddev])

tiles = []
for p in paths:
    im = Image.open(p).convert('RGB').resize((512, 512), Image.LANCZOS)
    tiles.append(im)
sheet = Image.new('RGB', (512 * len(tiles), 512))
for i, im in enumerate(tiles):
    sheet.paste(im, (i * 512, 0))
sheet.save(r'Tools/crop_textures.png')
print('saved Tools/crop_textures.png')
