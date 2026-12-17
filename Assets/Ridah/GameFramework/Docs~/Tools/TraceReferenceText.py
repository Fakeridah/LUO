from pathlib import Path
from PIL import Image
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
from TraceHomeDisplayFont import outlines, SCALE

ROOT = Path(__file__).resolve().parents[5]
reference = Image.open(ROOT / "Assets/Ridah/GameFramework/Docs~/Concepts/LUO-Approved-Secondary.png").convert("RGB")
# The boxes contain only the named text. Size is the design em in reference pixels.
samples = [
    ("游戏设置", (312,40,530,101), 46, False),
    ("画质预设", (98,255,245,305), 30, False),
    ("渲染比例", (98,329,245,380), 30, False),
    ("抗锯齿", (100,404,218,453), 30, True),
    ("各向异性过滤", (98,478,307,526), 30, False),
    ("阴影质量", (98,551,253,601), 30, False),
    ("环境光遮蔽", (98,623,282,672), 30, False),
    ("泛光", (98,697,178,745), 30, False),
    ("自定义", (580,255,695,305), 30, False),
    ("开启", (600,478,674,526), 30, False),
    ("高", (613,551,658,601), 30, False),
    ("时间抗锯齿", (858,693,1035,740), 31, False),
    ("显示", (72,135,145,181), 30, False),
    ("图形", (342,135,418,181), 30, True),
    ("声音", (600,135,673,181), 30, False),
    ("操作", (858,135,936,181), 30, False),
    ("界面", (1090,135,1163,181), 30, False),
    ("辅助功能", (1335,135,1490,181), 30, False),
    ("结合历史帧，减少边缘锯齿与画面闪烁。", (858,741,1300,779), 24, False),
    ("返回", (135,856,192,897), 22, False),
    ("恢复默认", (296,856,407,897), 22, False),
    ("应用更改", (1415,856,1545,898), 28, True),
]
half = set("，。！？：；、")
glyphs, metrics, cmap = {}, {}, {32:"space"}
diagnostics = []

def make_mask(box, orange):
    crop = reference.crop(box)
    mask = Image.new("L",crop.size)
    mask.putdata([(r if r > g*1.4 and b < 70 else 0) if orange else min(r,g,b)
                  for r,g,b in crop.getdata()])
    return mask

def make_glyph(mask, x0, y0, origin, baseline, em):
    high = mask.resize((mask.width*SCALE,mask.height*SCALE),Image.Resampling.BICUBIC)
    contours = outlines(high)
    pen = TTGlyphPen(None)
    factor = 1000/em
    for contour in contours:
        pts = [(round((x+x0-origin)*factor),round((baseline-y0-y)*factor))
               for x,y in reversed(contour)]
        if len(set(pts)) < 3: continue
        pen.moveTo(pts[0])
        for p in pts[1:]: pen.lineTo(p)
        pen.closePath()
    g = pen.glyph()
    g.recalcBounds(None)
    return g

for text,box,em,orange in samples:
    mask = make_mask(box,orange)
    bounds = mask.point(lambda p: 255 if p>=128 else 0).getbbox()
    if not bounds: raise ValueError(text)
    left,top,right,bottom = bounds
    weights = [.5 if c in half else 1 for c in text]
    pitch = (right-left+2) / sum(weights)
    ideal = left-1
    cuts = [left-1]
    data = mask.load()
    for weight in weights[:-1]:
        ideal += pitch*weight
        candidates = range(max(cuts[-1]+3,round(ideal)-3), min(right-2,round(ideal)+3)+1)
        cut = min(candidates,key=lambda x: sum(data[x,y] for y in range(top,bottom)) + abs(x-ideal)*20)
        cuts.append(cut)
    cuts.append(right+1)
    cursor = left-1
    for i,c in enumerate(text):
        x0,x1 = cuts[i:i+2]
        if c not in glyphs:
            glyph = make_glyph(mask.crop((x0,top,x1,bottom)), x0,top,cursor,bottom,em)
            if not getattr(glyph,"numberOfContours",0): raise ValueError((text,c))
            # Align the isolated value glyphs with the shared row baseline.
            if c in "开启高":
                glyph.coordinates.translate((67 if c == "高" else 0, -67))
                glyph.recalcBounds(None)
            glyphs[c] = glyph
            advance = round((.5 if c in half else 1)*1067)
            metrics[c] = (advance,getattr(glyph,"xMin",0))
        cursor += pitch*weights[i]
    diagnostics.append((text,em,round(pitch,2),cuts))

names = [".notdef","space"] + [f"uni{ord(c):04X}" for c in glyphs]
empty = TTGlyphPen(None).glyph()
out_glyphs = {".notdef":empty,"space":empty}
out_metrics = {".notdef":(1067,0),"space":(400,0)}
for c,g in glyphs.items():
    name = f"uni{ord(c):04X}"
    cmap[ord(c)] = name
    out_glyphs[name] = g
    out_metrics[name] = metrics[c]
fb=FontBuilder(1000,isTTF=True)
fb.setupGlyphOrder(names); fb.setupCharacterMap(cmap); fb.setupGlyf(out_glyphs)
fb.setupHorizontalMetrics(out_metrics); fb.setupHorizontalHeader(ascent=950,descent=-150)
fb.setupNameTable({"familyName":"LUO Reference Text","styleName":"Regular",
                   "uniqueFontIdentifier":"LUO Reference Text 1.0","fullName":"LUO Reference Text","psName":"LUOReferenceText"})
fb.setupOS2(sTypoAscender=950,sTypoDescender=-150,sTypoLineGap=0,usWinAscent=1000,usWinDescent=150,usWeightClass=400)
fb.setupPost();fb.setupMaxp()
fb.save(ROOT / "Assets/Ridah/GameFramework/UI/Menu/Art/Approved/LuoReferenceText.ttf")
(Path(__file__).resolve().parent / "ReferenceTextGlyphs.txt").write_text("".join(glyphs), encoding="utf-8")
for line in diagnostics: print(*line)
print("Glyphs",len(glyphs))
