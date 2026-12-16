# HubWarden "H-Gate" logo geometry (64x64 grid). Right half = mirror of the left half.
# The SVGs in this folder were generated from these points; the eye hole is an even-odd cut-out.
def P(pts,fill): return '<path d="M%s Z" fill="%s"></path>'%(' L'.join('%g %g'%xy for xy in pts),fill)
def mirror(pts): return [(64-x,y) for x,y in pts][::-1]
# left outer band: from top notch down the side to the bottom tip
L_OUT=[(28,4),(26,8.5),(6.5,16.5),(6.5,40.5),(27,58.5),(27,53),(12,39.5),(12,20),(26.5,13.5),(28.5,9.5)]
# left inner bar with top bracket step
L_IN=[(15,22),(24,18),(24,29.5),(22.5,30.5),(22.5,45),(27,49.5),(27,58.5),(16.5,47.5),(15,45.5)]
DIA_O=[(17,32.5),(32,25),(47,32.5),(32,40)]
DIA_I=[(25.5,32.5),(32,29),(38.5,32.5),(32,36)]
def mark(b,e,bg):
  return P(L_OUT,b)+P(mirror(L_OUT),b)+P(L_IN,b)+P(mirror(L_IN),b)+P(DIA_O,e)+P(DIA_I,bg)
