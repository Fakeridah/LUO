"""Build a live Unicode font for the home navigation and stage captions."""
from pathlib import Path
from PIL import Image
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
from TraceHomeDisplayFont import outlines, SCALE

ROOT = Path(__file__).resolve().parents[5]
reference = Image.open(ROOT / "Assets/Ridah/GameFramework/Docs~/Concepts/LUO-MainMenu-PixelFocus.png").convert("RGB")
samples = [
    ("继续游戏", (70,205,225,247), 32, False),
    ("渲染图鉴", (70,374,225,415), 32, False),
    ("游戏记录", (70,432,225,473), 32, False),
    ("游戏设置", (70,490,225,531), 32, False),
    ("关于游戏", (70,549,225,590), 32, False),
    ("退出游戏", (70,604,225,646), 32, False),
]
for text, center in zip(("顶点","网格","光栅化","法线","深度","光照","折射","呈现"),
                        (514,654,798,944,1090,1237,1387,1536)):
    samples.append((text, (center-43,869,center+43,903), 20, text == "光栅化"))

glyphs, metrics = {}, {}
for text, box, em, orange in samples:
    crop = reference.crop(box)
    mask = Image.new("L", crop.size)
    mask.putdata([r if r > g*1.4 and b < 70 else 0 for r,g,b in crop.getdata()]
                 if orange else [min(r,g,b) for r,g,b in crop.getdata()])
    bounds = mask.point(lambda p: 255 if p >= 128 else 0).getbbox()
    if not bounds: raise ValueError(text)
    left, top, right, bottom = bounds
    pitch = (right-left+2) / len(text)
    ideal, cuts = left-1, [left-1]
    data = mask.load()
    for _ in text[:-1]:
        ideal += pitch
        candidates = range(max(cuts[-1]+3, round(ideal)-3), min(right-2, round(ideal)+3)+1)
        cuts.append(min(candidates, key=lambda x: sum(data[x,y] for y in range(top,bottom)) + abs(x-ideal)*20))
    cuts.append(right+1)
    cursor = left-1
    for i, char in enumerate(text):
        if char not in glyphs:
            x0, x1 = cuts[i:i+2]
            part = mask.crop((x0,top,x1,bottom))
            part = part.resize((part.width*SCALE, part.height*SCALE), Image.Resampling.BICUBIC)
            pen = TTGlyphPen(None)
            for contour in outlines(part):
                points = [(round((x+x0-cursor)*1000/em), round((bottom-top-y)*1000/em))
                          for x,y in reversed(contour)]
                if len(set(points)) < 3: continue
                pen.moveTo(points[0])
                for point in points[1:]: pen.lineTo(point)
                pen.closePath()
            glyph = pen.glyph()
            if not getattr(glyph, "numberOfContours", 0): raise ValueError((text, char))
            glyph.recalcBounds(None)
            glyphs[char] = glyph
            metrics[char] = (round(pitch*1000/em), glyph.xMin)
        cursor += pitch

names = [".notdef", "space"] + [f"uni{ord(c):04X}" for c in glyphs]
empty = TTGlyphPen(None).glyph()
out_glyphs, out_metrics, cmap = {".notdef":empty,"space":empty}, {".notdef":(1000,0),"space":(350,0)}, {32:"space"}
for char, glyph in glyphs.items():
    name = f"uni{ord(char):04X}"
    out_glyphs[name], out_metrics[name], cmap[ord(char)] = glyph, metrics[char], name
font = FontBuilder(1000, isTTF=True)
font.setupGlyphOrder(names)
font.setupCharacterMap(cmap)
font.setupGlyf(out_glyphs)
font.setupHorizontalMetrics(out_metrics)
font.setupHorizontalHeader(ascent=950, descent=-150)
font.setupNameTable({"familyName":"LUO Home Text", "styleName":"Regular",
                     "uniqueFontIdentifier":"LUO Home Text 1.0", "fullName":"LUO Home Text", "psName":"LUOHomeText"})
font.setupOS2(sTypoAscender=950, sTypoDescender=-150, sTypoLineGap=0, usWinAscent=1000, usWinDescent=150)
font.setupPost()
font.setupMaxp()
font.save(ROOT / "Assets/Ridah/GameFramework/UI/Menu/Art/Approved/LuoHomeText.ttf")
(Path(__file__).resolve().parent / "HomeTextGlyphs.txt").write_text("".join(glyphs), encoding="utf-8")
