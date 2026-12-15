import sys, glob, os
from PIL import Image, ImageDraw
src, dst, n = sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 12
fs = sorted(glob.glob(os.path.join(src, "*.png")))
for s in range(0, len(fs), n):
    ch = fs[s:s + n]; cols = 4; rows = (len(ch) + cols - 1) // cols; T = 400
    im = Image.new("RGB", (cols * T, rows * T), (40, 40, 40)); d = ImageDraw.Draw(im)
    for i, f in enumerate(ch):
        t = Image.open(f).convert("RGB").resize((T, T)); im.paste(t, ((i % cols) * T, (i // cols) * T)); d.text(((i % cols) * T + 4, (i // cols) * T + 4), os.path.basename(f)[9:-4], fill=(255, 255, 0))
    im.save(os.path.join(dst, f"bogen_{s // n + 1:02d}.png"))
