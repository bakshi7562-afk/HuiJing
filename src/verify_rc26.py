"""Synthetic workflow and region tests for the local selective LoRA swap."""
from pathlib import Path
import json,sys,runpy,base64,io,tempfile
from PIL import Image
import numpy as np
here=Path(__file__).resolve().parent
motion=runpy.run_path(str(here/'motion23.py'))
eng=runpy.run_path(str(here/'engine18.py'))
sys.argv=['local10.py',str(here/'offline_check.json')]
m=runpy.run_path(str(here/'local10.py'))['main'].__globals__
def test(v,name):
    assert v,name
    print("PASS",name)
def reject(fn,name):
    try:fn()
    except (ValueError,RuntimeError):test(True,name);return
    raise AssertionError(name)
class Mock:
    def __init__(self,items):self.items=iter(items)
    def tokenize(self,*args,**kwargs):return None
    def generate(self,*args,**kwargs):return next(self.items)
    def decode(self,v):return json.dumps(v)
class Pixels:
    shape=(1,600,1024,3)
    def __getitem__(self,k):return self
    def contiguous(self):return self
full=dict(face=[250,180,510,560],iris='both',foreground=[374,578,640,921],light='candle')
v=motion['hints26'](Mock([full,dict(left='visible',right='visible')]),Pixels(),{},1)
test(v['eyes']=='open' and v['candle'],'independent eye check and candle')
test(v['foreground']==full['foreground'],'foreground bound')
test(not motion['hints26'](None,None,None,2),'group is not a single face')
test(not motion['box26']([1,0,999,999],True),'whole canvas never protected')
test(not motion['box26']([30,50,700,900,1000]),'malformed box')
test('eyes' not in motion['hints26'](Mock([full,dict(left='closed',right='visible')]),Pixels(),{},1),'disagreeing lids')
test('foreground' not in motion['hints26'](Mock([dict(full,foreground=[350,225,620,670],iris='unknown')]),Pixels(),{},1),'prop over face not accepted')
with tempfile.TemporaryDirectory() as td:
    root=Path(td);folder=root/'first';folder.mkdir()
    photo=root/'unit.png'
    Image.new('RGB',(110,72),(21,66,121)).save(photo)
    cut=Image.new('L',(110,72));cut.paste(255,(20,10,72,68))
    b=io.BytesIO();cut.save(b,'PNG')
    cfg=m['cfg'];cfg.update(mode='draft',source=str(photo),mask84=base64.b64encode(b.getvalue()).decode(),lock26=True,redraw26=.76,width=128,height=96,seed=42,count=1,canny=True,direct18=True)
    m['out']=folder
    test(m['check26'](),'valid selection')
    d=m['prepare84']()
    g={'12':{'inputs':{'vae':['1',2]}},'11':{'inputs':{}},'9':{'inputs':{'strength':.65}}}
    m['graph84'](g)
    test(g['33']['class_type']=='VAEEncode' and g['10']['class_type']=='SetLatentNoiseMask','retain original latent structure')
    test(g['11']['inputs']['denoise']==.76 and g['9']['inputs']['end_percent']==.82,'denoise separate from contour')
    test((d/'canvas.png').is_file() and (d/'cut.png').is_file(),'padded matching canvas and cut')
    out=folder/'draft_01.png';Image.new('RGB',(128,96),(255,50,80)).save(out)
    m['composite84'](out,'draft_01')
    a=np.array(Image.open(out))
    test(a.shape==(72,110,3) and np.all(a[np.array(cut)==0]==[21,66,121]),'original size restored, exterior identical')
    test(a[30,30,0]==255,'new subject present')
    for name in ('up','final'):
        m['out']=root/name;m['out'].mkdir()
        m['carry84'](out);out=m['out']/(name+'.png')
        Image.new('RGB',(220,144),'orange').save(out);m['composite84'](out,name)
        test(np.all(np.array(Image.open(out))[np.array(cut.resize((220,144),Image.Resampling.NEAREST))==0]==[21,66,121]),name+' preserves scaled exterior')
    cfg['redraw26']=1.2;reject(m['check26'],'unsafe setting refused')
    cfg['redraw26']=.7;cfg['canny']=False;reject(m['check26'],'no degraded text-only fallback')
    cfg['canny']=True;cfg['turbo4']=True;reject(m['check26'],'incompatible source model')
    cfg['turbo4']=False;cfg['mask84']='';reject(lambda:eng['check_job'](cfg),'unmasked direct job refused')
