"""Face guidance and expression parsing using synthetic inputs only."""
from pathlib import Path
import json,runpy,tempfile
import numpy as np
from PIL import Image
here=Path(__file__).resolve().parent
mot=runpy.run_path(str(here/'motion23.py'))
portrait=runpy.run_path(str(here/'portrait14.py'))
lib=runpy.run_path(str(here/'selective29.py'))
runtime=runpy.run_path(str(here/'runtime20.py'))
def check(cond,description):
    assert cond,description
    print('PASS',description)
class Mock:
    def __init__(self,*args):self.it=iter(args)
    def tokenize(self,*args,**kwargs):return None
    def generate(self,*args,**kwargs):return next(self.it)
    def decode(self,v):return json.dumps(v)
class Canvas:
    shape=(1,800,1200,3)
    def __getitem__(self,key):return self
    def contiguous(self):return self
scene=dict(face=[230,100,550,650],iris='both')
eyes=dict(left='visible',right='visible',lids='half',gaze='viewer',mouth='slight smile',lips='together')
def read(local,global_view=scene,count=1):
    return mot['hints26'](Mock(global_view,local),Canvas(),runtime,count)
v=read(eyes)
check(v.get('lids34')=='half' and v['eyes']=='open','visible irises with relaxed lids')
check(v.get('gaze34')=='viewer' and v.get('mouth34')=='slight smile','independent gaze and smile')
for k in ('left','right','up','down'):
    check(read(dict(eyes,gaze=k))['gaze34']==k,k+' gaze')
v=read(dict(eyes,left='closed',right='closed',lids='closed'),dict(scene,iris='neither'))
check(v.get('eyes')=='closed' and 'gaze34' not in v,'closed eyes never carry gaze')
check('gaze34' not in read(dict(eyes,right='unclear')),'covered eye cannot imply direction')
check('eyes' not in read(dict(eyes,lids='closed')),'contradictory aperture')
check(not read(eyes,count=2),'multiple faces')
v=read(dict(eyes,gaze='a,b',lids={},mouth='custom string'))
check(not any(k.endswith('34') for k in v),'do not copy unconstrained text into generation')
geo=dict(left_eye=[405,260,475,330],right_eye=[250,300,310,360],mouth=[360,450,410,475],face=[215,140,510,550])
check(portrait['points34'](geo)==[280,330,440,295,385,462],'order by canvas position')
check(portrait['points34'](dict(geo,mouth=None)) is None,'incomplete geometry disabled')
if lib['cv2'] is not None:
    with tempfile.TemporaryDirectory() as d:
        d=Path(d)
        yy,xx=np.indices((400,600))
        rgb=np.stack([xx%256,yy%256,(xx+yy)%256],axis=-1).astype('uint8')
        work=Image.fromarray(rgb)
        cut=Image.new('L',work.size,255)
        params=dict(points=[300,370,530,300,425,580],eyes=True,mouth=False)
        crop=(50,20,550,380)
        for f in ('pose28','tone28'):Image.new('RGB',work.size,(60,80,100)).save(d/(f+'.png'))
        def call(options,mask=cut):return lib['expression34'](work,mask,d,crop,options)
        path=d/'pose28.png'
        def read_pixels():
            with Image.open(path) as src:return np.array(src)
        original=read_pixels()
        check('定位无效' in call(dict(params,points=[1,2,3])),'malformed points')
        check('不可靠' in call(dict(params,points=[300,370,301,370,425,580])),'tiny eyes')
        check('不可靠' in call(dict(params,points=[300,370,530,300,425,50])),'mouth above eyes')
        check('超出' in call(params,Image.new('L',work.size,0)) and np.array_equal(original,read_pixels()),'outside subject ignored')
        check('眼部' in call(params),'local eye guidance')
        eye=read_pixels()
        check(np.array_equal(eye[153,200],np.repeat(eye[153,200,0],3)) and not np.array_equal(eye[128,315],original[128,315]),'padded canvas and color-neutral contours')
        check(np.array_equal(eye[205:],original[205:]) and np.array_equal(eye[:75],original[:75]),'mouth and background untouched')
        check('嘴角' in call(dict(params,eyes=False,mouth=True)),'independent mouth guidance')
        lip=read_pixels()
        check(np.array_equal(lip[:174],eye[:174]) and not np.array_equal(lip[229,262],eye[229,262]),'mouth-only edit does not change the eyes')

