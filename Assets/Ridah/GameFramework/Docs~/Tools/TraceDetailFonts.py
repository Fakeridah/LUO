"""Reconstruct the approved preview and footer lettering as Unicode fonts."""
from pathlib import Path
from PIL import Image
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
from TraceHomeDisplayFont import outlines, SCALE

ROOT = Path(__file__).resolve().parents[5]
ART = ROOT / "Assets/Ridah/GameFramework/UI/Menu/Art/Approved"
TOOLS = Path(__file__).resolve().parent
reference = Image.open(ROOT / "Assets/Ridah/GameFramework/Docs~/Concepts/LUO-Approved-Secondary.png").convert("RGB")
half = set("，。！？：；、")

def build(name, family, samples):
    glyphs, metrics = {}, {}
    for text, box, em, mode in samples:
        crop = reference.crop(box)
        mask = Image.new("L", crop.size)
        if mode == "orange":
            mask.putdata([r if r > g*1.4 and b < 70 else 0 for r,g,b in crop.getdata()])
        else:
            scale = 255/205 if mode == "gray" else 1
            mask.putdata([min(255, round(min(r,g,b)*scale)) for r,g,b in crop.getdata()])
        bounds = mask.point(lambda p: 255 if p >= 128 else 0).getbbox()
        if not bounds: raise ValueError(text)
        left, top, right, bottom = bounds
        weights = [.5 if c in half else 1 for c in text]
        pitch = (right-left+2) / sum(weights)
        ideal, cuts = left-1, [left-1]
        data = mask.load()
        for weight in weights[:-1]:
            ideal += pitch*weight
            candidates = range(max(cuts[-1]+3, round(ideal)-3), min(right-2, round(ideal)+3)+1)
            cuts.append(min(candidates, key=lambda x: sum(data[x,y] for y in range(top,bottom)) + abs(x-ideal)*20))
        cuts.append(right+1)
        cursor = left-1
        for i, char in enumerate(text):
            if char not in glyphs:
                x0, x1 = cuts[i:i+2]
                part = mask.crop((x0,top,x1,bottom))
                part = part.resize((part.width*SCALE,part.height*SCALE), Image.Resampling.BICUBIC)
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
                metrics[char] = (round(pitch*1000/em*weights[i]), glyph.xMin)
            cursor += pitch*weights[i]
    names = [".notdef","space"] + [f"uni{ord(c):04X}" for c in glyphs]
    empty = TTGlyphPen(None).glyph()
    out_glyphs, out_metrics, cmap = {".notdef":empty,"space":empty}, {".notdef":(1000,0),"space":(400,0)}, {32:"space"}
    for char, glyph in glyphs.items():
        glyph_name = f"uni{ord(char):04X}"
        out_glyphs[glyph_name], out_metrics[glyph_name], cmap[ord(char)] = glyph, metrics[char], glyph_name
    font = FontBuilder(1000, isTTF=True)
    font.setupGlyphOrder(names)
    font.setupCharacterMap(cmap)
    font.setupGlyf(out_glyphs)
    font.setupHorizontalMetrics(out_metrics)
    font.setupHorizontalHeader(ascent=950, descent=-150)
    font.setupNameTable({"familyName":family, "styleName":"Regular", "uniqueFontIdentifier":family+" 1.0",
                         "fullName":family, "psName":family.replace(" ","")})
    font.setupOS2(sTypoAscender=950, sTypoDescender=-150, sTypoLineGap=0, usWinAscent=1000, usWinDescent=150)
    font.setupPost()
    font.setupMaxp()
    font.save(ART / (name + ".ttf"))
    (TOOLS / (name + "Glyphs.txt")).write_text("".join(glyphs), encoding="utf-8")

build("LuoReferenceDetail", "LUO Reference Detail", [
    ("时间抗锯齿", (858,693,1035,740), 31, "white"),
    ("返回", (135,856,192,897), 22, "white"),
    ("恢复默认", (296,856,407,897), 22, "white"),
    ("应用更改", (1415,856,1545,898), 28, "orange"),
])
build("LuoReferenceCaption", "LUO Reference Caption", [
    ("结合历史帧，减少边缘锯齿与画面闪烁。", (858,741,1300,779), 24, "gray"),
])
