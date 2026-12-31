"""Offline regression for layout guidance. No model loading or generation."""
import json, runpy, sys, tempfile
from pathlib import Path
import numpy as np
from PIL import Image
src=Path(__file__).resolve().parent
sel=runpy.run_path(str(src/'selective29.py'))
with tempfile.TemporaryDirectory() as fixture:
    jobfile=Path(fixture)/'empty.json'
    jobfile.write_text('{}','utf8')
    sys.argv=['local10.py',str(jobfile)]
    eng=runpy.run_path(str(src/'local10.py'))['main'].__globals__
def case(v,name):
    if not v:raise AssertionError(name)
    print('PASS',name)
target=sel['target53']
case(target('blue eyes, (green_hair:1.15), long hair')=='green','specific dye')
case(target('pink hair, black hair')==target('blonde hair, gradient hair')=='','ambiguous')
case(target('blue eyes, pink hair ribbon, red dress')=='','ornament is not a colour')
case(target('long light blue hair')=='light blue','compound colour')
img=Image.new('RGB',(640,400),(138,63,184))
hands=[(65,252,170,352),(470,252,575,352)]
case(sel['infer_prop53'](img,hands) is None,'no prop in flat background')
case(sel['infer_prop53'](img,hands[:1]) is None,'never infer from single hand')
connect=sel['connect_stems53']
shafts=np.zeros((400,640),bool)
shafts[90:166,230:240]=True
shafts[90:166,272:282]=True
prop=shafts.copy()
prop[179:300,164:390]=True
original=connect.__globals__['candles']
try:
    connect.__globals__['candles']=lambda *_:shafts
    closed=connect(img,(150,150,360,350),prop.copy())
    case(closed[166:179,230:240].all() and not closed[166:179,240:272].any(),'small vertical gaps only')
    prop[179:232,230:240]=False
    case(not connect(img,(150,150,360,350),prop.copy())[166:179,230:240].any(),'no bridge across wide gap')
finally:connect.__globals__['candles']=original
with tempfile.TemporaryDirectory() as temp:
    p=Path(temp)
    m=np.zeros((400,640),np.uint8)
    m[35:365,115:550]=255
    m[80:128,267:373]=0
    guide=Image.new('RGB',img.size,(127,127,127))
    guide.save(p/'tone28.png')
    img.save(p/'pose28.png')
    job={'graph':{'3':{'inputs':{'text':'green hair'}},'4':{'inputs':{'text':'hair flower'}}}}
    sel['layout53'](img,Image.fromarray(m),p,(0,0,640,400),job)
    with Image.open(p/'tone28.png') as f:tone=np.array(f)
    with Image.open(p/'pose28.png') as f:pose=np.array(f)
    case(np.all(tone[m==0]==127) and np.array_equal(pose[m==0],np.asarray(img)[m==0]),'guarded areas')
    case(tone[58,289,1]>tone[58,289,0] and (tone[340,284]==127).all(),'upper guidance only')
cfg=dict(lock26=True,mask84='selection',canny=True,identity28=True,redraw26=.82)
def graph(**opts):
    eng['cfg']=dict(cfg,**opts)
    g={k:{'inputs':{}} for k in ('7','9','11','12')}
    g['9']['inputs']['strength']=.65
    g['12']['inputs']['vae']=['1',2]
    return eng['graph84'](g)
before=graph()
after=graph(pose53=True)
case(before['9']['inputs']==dict(strength=.65,end_percent=.72),'legacy graph')
case(after['9']['inputs']==dict(strength=.865,end_percent=.87) and after['7']['inputs']['low_threshold']==.22,'pose control')
case(eng['identity20'](cfg)!=eng['identity20'](dict(cfg,pose53=True)) and eng['identity20'](cfg)==eng['identity20'](dict(cfg,pose53=False)),'resume isolation')
for options in (dict(pose53=1),dict(pose53=True,identity28=False),dict(pose53=True,lock26=False)):
    try:graph(**options)
    except ValueError:case(True,'reject invalid pose combination')
    else:raise AssertionError(options)

