"""Synthetic cast-shadow checks, independent of models and network."""
from pathlib import Path
import runpy
import numpy as np
from PIL import Image,ImageFilter

lib=runpy.run_path(str(Path(__file__).with_name('selective29.py')))
h,w=220,360
old=np.zeros((h,w),bool)
old[45:190,110:215]=True
new=old.copy()
new[55:91,91:110]=True
new[109:144,110:126]=False
mask=lib['box'](old|new,2)
avoid=lib['safe_wall'](mask,old,[],None)
def wall(dark):
    return Image.fromarray(np.where(dark,91,211).astype('uint8')).convert('RGB')
def check(condition,name):
    assert condition,name
    print('PASS',name)
y,x=np.indices(old.shape)
for obstruction,name in [(x<74,'vertical seam'),(y<25,'horizontal seam'),((x>=74)&(x<92),'vertical stripe')]:
    check(lib['shadow_fit'](wall(obstruction),old,avoid) is None,'reject '+name)
cast=lib['transform'](old,1,-.1,-.09)
scene=wall(cast)
fit=lib['shadow_fit'](scene.filter(ImageFilter.GaussianBlur(2)),old,avoid)
check(fit and fit[1][1]<0 and fit[1][2]<0,'recognize soft upper-left cast')
def correction(im):
    delta,msg=lib['shadow_delta'](im,mask,old,new)
    assert delta is not None,msg
    return np.asarray(delta,dtype=np.int16)-128
d=correction(scene)
check(d.min()<0<d.max() and not d[avoid].any(),'bounded wall change in both directions outside protection')
letter=((x>=65)&(x<73)&(y>=39)&(y<60))|((x>=58)&(x<73)&(y>=39)&(y<45))
check(d[letter].any(),'letter overlaps active correction')
for level in (41,235):
    marked=np.asarray(scene).copy()
    marked[letter]=level
    check(not correction(Image.fromarray(marked))[letter].any(),'preserve broad lettering at gray %d'%level)
