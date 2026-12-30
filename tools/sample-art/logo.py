# Draws the sample church's logo (C11.6): python logo.py <output folder>. Gold, so it shows on black (Logo) and on a light slide.
import sys
from PIL import Image, ImageDraw, ImageFont
S = 4
W, H = 900, 640
im = Image.new('RGBA', (W * S, H * S), (0, 0, 0, 0))
d = ImageDraw.Draw(im)
gold = (176, 126, 46, 255)
cx, cy, r = W // 2, 215, 185
def box(x0, y0, x1, y1): d.rectangle([x0 * S, y0 * S, x1 * S, y1 * S], fill=gold)
d.ellipse([(cx - r) * S, (cy - r) * S, (cx + r) * S, (cy + r) * S], outline=gold, width=9 * S)
box(cx - 9, cy - 125, cx + 9, cy + 125)
box(cx - 78, cy - 58, cx + 78, cy - 40)
f = ImageFont.truetype('georgiab.ttf', 104 * S)
d.text((cx * S, 520 * S), 'Grace Church', font=f, fill=gold, anchor='mm')
im.resize((W, H), Image.LANCZOS).save(f'{sys.argv[1]}/starter-logo.png', optimize=True)
