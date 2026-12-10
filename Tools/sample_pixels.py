from PIL import Image, ImageStat

im = Image.open('castaway_screenshot.png').convert('RGB')
boxes = [
    ('island_top', (520, 235, 600, 265)),
    ('island_mid', (460, 245, 500, 275)),
    ('sail', (540, 350, 600, 400)),
    ('water', (900, 500, 960, 540)),
]
for name, box in boxes:
    stat = ImageStat.Stat(im.crop(box))
    print(name, [round(v) for v in stat.mean])
