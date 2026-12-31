"""Synthetic cloth and protected-edge tests. No model or network access."""
import runpy
from pathlib import Path
import numpy as np
import cv2
func=runpy.run_path(str(Path(__file__).with_name('selective29.py')))['cuff56']
def check(ok,name):
    if not ok:raise AssertionError(name)
    print('PASS',name)
y,x=np.indices((110,128))
allowed=(y>30)&(y<80)
area=allowed&(x>=37)&(x<91)
edge=cv2.distanceTransform(area.astype(np.uint8),cv2.DIST_L2,3)
rect=(37,31,54,49,int(area.sum()))
hands=[(20,65,115,103)]
a=np.full((*x.shape,3),220,np.float32)
a[allowed]=[25,42,65]
a[area]=[218,180,30]
saved=a.copy()
def run(h=hands,m=allowed,size=(520,440)):
    return func(a,m,area,edge,rect,size,h,2.)
check(not run([]),'no inferred hand')
check(not run([(0,0,14,12)]),'far from hands')
check(not run(m=np.ones_like(allowed)),'unbroken surrounding material')
check(not run(size=(160,160)),'large paint stroke')
check(not run(m=allowed&(x>50)),'protected cut through paint')
check(np.array_equal(a,saved),'rejections are non-destructive')
check(run(),'two distinct sleeve ends')
check(np.allclose(a[edge>3],[25,42,65]),'cloth continues across accessory')
check(np.array_equal(a[~area],saved[~area]),'untouched pixels and protected exterior')

