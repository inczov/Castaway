from PIL import Image, ImageStat
import os

paths = [
    r'Assets/Textures/sand/sand_albedo.jpg',
    r'Assets/Textures/grass/grass_albedo.jpg',
    r'Assets/Textures/rock/rock_albedo.jpg',
]
tiles = []
for p in paths:
    im = Image.open(p).convert('RGB')
    s = ImageStat.Stat(im)
    print(os.path.basename(p), 'mean', [round(v) for v in s.mean], 'std', [round(v) for v in s.stddev])
    tiles.append(im.resize((384, 384), Image.LANCZOS))
sheet = Image.new('RGB', (384 * len(tiles), 384))
for i, im in enumerate(tiles):
    sheet.paste(im, (i * 384, 0))
sheet.save(r'Tools/crop_terrain_textures.png')
print('saved')
