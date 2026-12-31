"""Portable tests for object contours and low-contrast wall ink."""
from pathlib import Path
import runpy
import numpy as np
from PIL import Image
lib=runpy.run_path(str(Path(__file__).with_name('selective29.py')))
def check(v,label):
    assert v,label
    print("PASS",label)
shirt=np.zeros((220,360),bool)
shirt[20:160,100:280]=True
shirt[75:79,184:190]=False
shirt[82:85,200:204]=False
shirt[67:70,100:173]=False
block=np.zeros_like(shirt)
block[83,202]=True
patched=lib['sleeve_voids32'](shirt,[(160,110,235,180)],block)
check(patched[75:79,184:190].all(),'sleeve void filled')
check(not patched[82:85,200:204].any(),'protected interior not filled')
check(not patched[67:70,100:173].any(),'open gap not filled')
check(np.array_equal(lib['sleeve_voids32'](shirt,[],block),shirt),'no unanchored repair')
rgb=np.full((*shirt.shape,3),50,np.uint8)
rect=(80,80,280,200)
prop=np.zeros_like(shirt);prop[80:200,80:280]=True
rgb[prop]=[204,183,162]
person=np.ones_like(shirt);block[:]=False
flames=block.copy()
flames[60:95,150:155]=True
flames[60:95,170:175]=True
rgb[80:125,274:300]=[75,174,48]
fn=lib['foreground33']
run=lambda:fn(Image.fromarray(rgb),rect,prop,flames,person,block)
out=run()
check(not out[92,277] and out[92,265],'connected strand only')
check(out[flames].all() and out[130:200,80:280].all(),'candles and body protected')
block[92,277]=True
check(run()[92,277],'blocked strand remains protected')
person[96,275]=False
check(run()[96,275],'no expansion outside person')
rgb[130:200,100:250]=[75,174,48]
check(run()[91,277],'matching prop color veto')
flames[:]=False
check(np.array_equal(run(),prop),'no candle cluster leaves prop alone')
wall=np.full(shirt.shape,79,np.float32)
wall[68:82,120:210]=94
ink=lib['strokes33'](wall,4)
check(ink[68:82,120:210].all(),'low contrast bar protected')
check(not ink[100:140,135:185].any(),'plain wall remains available')
check(ink[:5].all() and ink[:,-5:].all(),'avoid clipped frame')
