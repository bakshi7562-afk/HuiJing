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
with tempfile.TemporaryDirectory() as td:
    root=Path(td);folder=root/'first';folder.mkdir()
    photo=root/'unit.png'
    Image.new('RGB',(110,72),(21,66,121)).save(photo)
    cut=Image.new('L',(110,72));cut.paste(255,(20,10,72,68))
    b=io.BytesIO();cut.save(b,'PNG')
    cfg=m['cfg'];cfg.update(mode='draft',source=str(photo),mask84=base64.b64encode(b.getvalue()).decode(),lock26=True,redraw26=.76,width=128,height=96,seed=42,count=1,canny=True,direct18=True)
    m['out']=folder

    cfg.update(identity28=True, redraw26=.82)
    test(m['check26'](),'reference required')
    d=m['prepare84']()
    tone=np.asarray(Image.open(d/'tone28.png'))
    test(tone.shape==(96,128,3) and (d/'pose28.png').exists(),'paired guides')
    test(tone[48,50].min()==tone[48,50].max(),'color neutral in subject')
    test(np.all(tone[48,108]==[21,66,121]),'color retained in background')
    test(np.all(np.asarray(Image.open(d/'base.png'))==[21,66,121]),'original kept intact')
    g={'12':{'inputs':{'vae':['1',2]}},'11':{'inputs':{}},'9':{'inputs':{'strength':.65}}}
    m['graph84'](g)
    test(g['9']['inputs']['end_percent']==.72 and g['11']['inputs']['denoise']==.82,'shorter source edge conditioning')
    test(m['identity20'](cfg)!=m['identity20'](dict(cfg,identity28=False)),'distinguish old and new tasks')
    with Image.open(photo) as im:
        a=m['hand28'](im,(10,12,60,56))
        test(a.shape==(72,110) and a[32,31]==255 and a[7,102]==0,'hand protection contour')
    cfg.update(lock26=False)
    reject(m['check26'],'reject unmasked generation')
    cfg.update(mode='segment84')
    test(not m['check26'](),'auto selection allowed before mask exists')
