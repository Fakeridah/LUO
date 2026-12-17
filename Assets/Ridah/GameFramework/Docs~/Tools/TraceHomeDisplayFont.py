"""Reconstruct the four display glyph outlines measured in the approved art.

The output is a Unicode font. Text remains live in Unity. The reference image
is never used as a text texture or a UI hit target.
"""
from pathlib import Path
import math
from PIL import Image
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen

ROOT = Path(__file__).resolve().parents[5]
REFERENCE = ROOT / "Assets/Ridah/GameFramework/Docs~/Concepts/LUO-MainMenu-PixelFocus.png"
OUTPUT = ROOT / "Assets/Ridah/GameFramework/UI/Menu/Art/Approved/LuoReferenceDisplay.ttf"
SCALE = 6
EM = 1000
DESIGN_SIZE = 67
BASELINE = 342
CHARACTERS = "章节选择"
BOUNDARIES = [73, 144, 214, 285, 356]
ORIGINS = [73, 143.5, 214, 284.5]
ADVANCE = round(70.5 * EM / DESIGN_SIZE)

def simplify(points, epsilon):
    if len(points) < 3:
        return points
    x0, y0 = points[0]
    x1, y1 = points[-1]
    dx, dy = x1 - x0, y1 - y0
    denom = dx * dx + dy * dy
    distances = []
    for x, y in points[1:-1]:
        t = max(0, min(1, ((x-x0)*dx + (y-y0)*dy) / denom)) if denom else 0
        distances.append(math.hypot(x-x0-t*dx, y-y0-t*dy))
    d = max(distances, default=0)
    if d <= epsilon:
        return [points[0], points[-1]]
    index = distances.index(d) + 1
    return simplify(points[:index+1], epsilon)[:-1] + simplify(points[index:], epsilon)

def outlines(mask):
    width, height = mask.size
    pixels = mask.load()
    filled = {(x,y) for y in range(height) for x in range(width) if pixels[x,y] >= 128}
    edges = set()
    for x,y in filled:
        if (x,y-1) not in filled: edges.add(((x,y),(x+1,y)))
        if (x+1,y) not in filled: edges.add(((x+1,y),(x+1,y+1)))
        if (x,y+1) not in filled: edges.add(((x+1,y+1),(x,y+1)))
        if (x-1,y) not in filled: edges.add(((x,y+1),(x,y)))
    outgoing = {}
    for a,b in edges:
        outgoing.setdefault(a, set()).add(b)
    directions = {(1,0):0, (0,1):1, (-1,0):2, (0,-1):3}
    result = []
    while edges:
        first, nxt = next(iter(edges))
        path, a, b = [first], first, nxt
        while True:
            edges.remove((a,b))
            outgoing[a].remove(b)
            path.append(b)
            if b == first: break
            direction = directions[(b[0]-a[0], b[1]-a[1])]
            choices = outgoing.get(b, set())
            if not choices: break
            def priority(c):
                new = directions[(c[0]-b[0],c[1]-b[1])]
                return [(direction+1)%4,direction,(direction+3)%4,(direction+2)%4].index(new)
            a,b = b,min(choices,key=priority)
        if len(path) < 5: continue
        path = [(x/SCALE,y/SCALE) for x,y in path[:-1]]
        anchor = path[0]
        split = max(range(1,len(path)), key=lambda i: math.dist(anchor,path[i]))
        simple = simplify(path[:split+1], .18)[:-1] + simplify(path[split:]+[anchor], .18)[:-1]
        if len(simple) >= 3: result.append(simple)
    return result

def draw_glyph(contours, x_origin, y_origin):
    pen = TTGlyphPen(None)
    factor = EM / DESIGN_SIZE
    for contour in contours:
        coords = [(round((x-x_origin)*factor), round((BASELINE-y_origin-y)*factor)) for x,y in reversed(contour)]
        if len(set(coords)) < 3: continue
        pen.moveTo(coords[0])
        for point in coords[1:]: pen.lineTo(point)
        pen.closePath()
    return pen.glyph()

def main():
    ref = Image.open(REFERENCE).convert("RGB")
    names = [".notdef", "space"] + [f"uni{ord(c):04X}" for c in CHARACTERS]
    glyphs, metrics = {}, {}
    empty = TTGlyphPen(None).glyph()
    glyphs[".notdef"] = empty
    glyphs["space"] = empty
    metrics[".notdef"] = (ADVANCE,0)
    metrics["space"] = (350,0)
    for i,c in enumerate(CHARACTERS):
        x0,x1 = BOUNDARIES[i:i+2]
        crop = ref.crop((x0,275,x1,346))
        mask = Image.new("L",crop.size)
        mask.putdata([r if r > g * 1.4 and b < 70 else 0 for r,g,b in crop.getdata()])
        mask = mask.resize((mask.width*SCALE, mask.height*SCALE), Image.Resampling.BICUBIC)
        contours = outlines(mask)
        origin = ORIGINS[i] - x0
        glyph = draw_glyph(contours, origin, 275)
        glyph.recalcBounds(None)
        name = names[i+2]
        glyphs[name] = glyph
        metrics[name] = (ADVANCE, getattr(glyph,"xMin",0))

    builder = FontBuilder(EM, isTTF=True)
    builder.setupGlyphOrder(names)
    builder.setupCharacterMap({32:"space", **{ord(c):names[i+2] for i,c in enumerate(CHARACTERS)}})
    builder.setupGlyf(glyphs)
    builder.setupHorizontalMetrics(metrics)
    builder.setupHorizontalHeader(ascent=950, descent=-150)
    builder.setupNameTable({"familyName":"LUO Reference Display", "styleName":"Regular",
                            "uniqueFontIdentifier":"LUO Reference Display 1.0",
                            "fullName":"LUO Reference Display", "psName":"LUOReferenceDisplay"})
    builder.setupOS2(sTypoAscender=950, sTypoDescender=-150, sTypoLineGap=0,
                     usWinAscent=1000, usWinDescent=150, usWeightClass=700)
    builder.setupPost()
    builder.setupMaxp()
    builder.save(OUTPUT)
    print("Wrote", OUTPUT, OUTPUT.stat().st_size)

if __name__ == "__main__":
    main()
