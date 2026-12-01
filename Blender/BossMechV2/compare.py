"""Put a render next to the concept, both cropped to their silhouettes and scaled to the same height."""
import sys
from PIL import Image, ImageChops


def crop(im, bg_tol=18):
    im = im.convert('RGB')
    bg = Image.new('RGB', im.size, im.getpixel((2, 2)))
    diff = ImageChops.difference(im, bg).convert('L').point(lambda v: 255 if v > bg_tol else 0)
    return im.crop(diff.getbbox())


ref, ren, out = sys.argv[1:4]
a, b = crop(Image.open(ref)), crop(Image.open(ren))
h = 620
a = a.resize((round(a.width * h / a.height), h), Image.LANCZOS)
b = b.resize((round(b.width * h / b.height), h), Image.LANCZOS)
sheet = Image.new('RGB', (a.width + b.width + 30, h + 20), (230, 230, 232))
sheet.paste(a, (10, 10))
sheet.paste(b, (a.width + 20, 10))
sheet.save(out)
