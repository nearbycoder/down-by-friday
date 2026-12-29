from fontTools.ttLib import TTFont
from fontTools import subset
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.recordingPen import DecomposingRecordingPen
import pathops
src='/usr/share/fonts/TTF/FiraSansCompressed-Heavy.ttf'
f=TTFont(src)
chars=" ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789£.,%+-&'’!?/:×()"
o=subset.Options(); o.layout_features=['kern']; o.name_IDs=['*']; o.hinting=False
s=subset.Subsetter(o); s.populate(text=chars); s.subset(f)
gs=f.getGlyphSet(); cmap=f.getBestCmap(); asc=f['OS/2'].sCapHeight
br=46
v="0689OQDGCSBRPA4&%?UJ3259£"   # get a vertical bridge
h="EFHKLMNTVWXYZI17"
for ch in chars:
    g=cmap.get(ord(ch)); 
    if not g: print('no',ch); continue
    if ch not in v: continue
    rp=pathops.Path(); pen=rp.getPen(glyphSet=gs); 
    d=DecomposingRecordingPen(gs); gs[g].draw(d); d.replay(pen)
    rp.simplify(fix_winding=True)
    x0,y0,x1,y1=rp.bounds; cx=(x0+x1)/2
    if ch in "BRPD": cx=x0+(x1-x0)*.56
    if ch=='4': cx=x0+(x1-x0)*.40
    if ch=='J': continue
    cut=pathops.Path(); p=cut.getPen()
    p.moveTo((cx-br/2,y0-50)); p.lineTo((cx-br/2,y1+50)); p.lineTo((cx+br/2,y1+50)); p.lineTo((cx+br/2,y0-50)); p.closePath()
    out=pathops.op(rp,cut,pathops.PathOp.DIFFERENCE)
    from fontTools.pens.cu2quPen import Cu2QuPen
    tp=TTGlyphPen(None); q=Cu2QuPen(tp,1.0,reverse_direction=False); out.draw(q)
    f['glyf'][g]=tp.glyph()
for r in f['name'].names:
    if r.nameID in (1,3,4,6,16): r.string={1:'Halloran Stencil',3:'Halloran Stencil 1.0',4:'Halloran Stencil',6:'HalloranStencil',16:'Halloran Stencil'}[r.nameID]
f.save('HalloranStencil.ttf')
print('ok',f['head'].unitsPerEm,asc)
