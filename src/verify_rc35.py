"""Offline regression of final-stage plans. No service, GPU or model required."""
from pathlib import Path
import sys, json, runpy, tempfile, copy
from PIL import Image, PngImagePlugin
import numpy as np

here=Path(__file__).resolve().parent
m=runpy.run_path(str(here/'style35.py'))
def check(ok,msg):
    assert ok,msg
    print('PASS',msg)
def rejects(fn,msg):
    try:fn()
    except (ValueError,RuntimeError,FileExistsError):check(True,msg)
    else:raise AssertionError(msg)

p=dict(style=3,background=False,face=False,hands=False,only=False,boxes=[],layers={})
size=(320,192)
for wrong,msg in [
        (dict(style=True),'invalid style'),(dict(only=True),'empty edit'),(dict(face=1),'strict boolean'),
        (dict(boxes=[[0,0,0,1,1]]),'absent local profile'),
        (dict(boxes=[[-1,20,10,19,50]]),'invalid geometry'),
        (dict(boxes=[[-2,0,0,10,20]]*33),'too many marks'),
        (dict(boxes=[[a,0,0,1,1] for a in [0,1,2,4]],layers={str(a):dict(noise=24,detail="x") for a in [0,1,2,4]}),'maximum extra rounds')]:
    rejects(lambda:m['validate'](dict(p,**wrong)),msg)
A,L=m['masks'](size,p,{})
check(A.getextrema()==(255,255) and not L,'unguarded compatibility')
q=dict(p,only=True,boxes=[[4,0,0,8500,8000],[-2,2100,3100,3200,4300],[-1,5000,0,10000,5000],
                       [2,6500,3200,7800,7500],[4,2800,3200,4100,5000]],
       layers={'4':dict(noise=23,detail='material'),'2':dict(noise=24,detail='paint')})
A,L=m['masks'](size,q,{})
check(A.getpixel((95,70))==0 and A.getpixel((60,70))==255,'protection overrides later edits')
check(A.getpixel((20,180))==0 and 0<A.getpixel((20,153))<255,'feather only inside edit')
check(L['4'].getpixel((180,48))==0 and L['2'].getpixel((220,80))==255,'last style wins')
check(not np.any(np.minimum(np.asarray(L['2']),np.asarray(L['4']))),'disjoint extra styles')
rejects(lambda:m['masks'](size,dict(p,boxes=[[-2,0,0,10000,10000]]),{}),'empty result stops')
rejects(lambda:m['masks'](size,q,{},Image.new('L',size,0)),'prior lock overrides local edits')
person=Image.new('L',size,0)
person.paste(255,(45,0,264,192))
d=dict(person=person,face=[[.3,.16,.60,.42,.8]],hands=[[.1,.65,.37,.81,.9]])
b=dict(p,background=True,face=True,hands=True,boxes=[[-1,8900,1000,9800,4000]])
C,_=m['masks'](size,b,d)
check(C.getpixel((120,48))==0 and C.getpixel((74,140))==0,'detected face and hand')
check(C.getpixel((6,50))==0 and C.getpixel((295,38))==255,'explicit inclusion outside person')
with tempfile.TemporaryDirectory() as tmp:
    out=Path(tmp)
    (out/'zones15').mkdir()
    person.save(out/'zones15'/'keep.png')
    check(m['existing'](out,size).getpixel((60,60))==0,'inverted keep mask')
    (out/'swap84').mkdir()
    person.save(out/'swap84'/'mask.png')
    check(m['existing'](out,size).getpixel((60,60))==255,'swap mask inherited')
    rejects(lambda:m['predict'](person.convert('RGB'),out,out,b,lambda:None),'missing model stops before inference')
    orig=Image.new('RGB',size,(3,4,5))
    raw=out/'raw.png'
    target=out/'final.png'
    meta=PngImagePlugin.PngInfo()
    meta.add_text('prompt','{}')
    Image.new('RGB',size,(121,122,123)).save(raw,pnginfo=meta)
    m['publish'](orig,A,raw,target)
    with Image.open(target) as result:
        check(result.info['prompt']=='{}' and result.getpixel((60,70))==(121,122,123),'edited area and metadata')
        check(np.array_equal(np.asarray(orig)[np.asarray(A)==0],np.asarray(result)[np.asarray(A)==0]),'exact RGB in protected area')
    rejects(lambda:m['publish'](orig,A,raw,target),'never overwrite')
    job=out/'job.json'
    job.write_text(json.dumps(dict(seed=1234,detail='game',neg='bad',denoise=.26,mode='resume')),encoding='utf8')
    args=sys.argv
    try:
        sys.argv=['local10',str(job)]
        worker=runpy.run_path(str(here/'local10.py'))
    finally:sys.argv=args
    g=worker['refine']('image.png')
    check(g==m['extend'](g,p,{}),'unmodified old graph for one pass')
    h=m['extend'](g,q,{'4':'texture.png','2':'paint.png'})
    check(len(h)==len(g)+10 and h['11']['inputs']['images']==['49',0] and h['49']['inputs']['destination']==['44',0],'ordered composition')
    check(all(h[i]['inputs']['latent_image']==['8',0] and h[i]['inputs']['seed']==1234 for i in ['9','41','46']),'same original latent and seed')
    check(h['41']['inputs']['denoise']==.24 and h['46']['inputs']['denoise']==.23 and h['45']['inputs']['text']=='material','regional prompts and strengths')
    check(h['48']['inputs']==dict(image='texture.png',channel='red') and h['47']['inputs']['samples']==['46',0],'explicit mask linking')
    check(g==worker['refine']('image.png'),'legacy graph untouched')
    f=worker['final35'].__globals__
    f['upload']=lambda fn:'image.png'
    f['run']=lambda graph,key,tag:(graph,key,tag)
    check(worker['final35'](raw)==(g,'11','final'),'jobs without style map follow legacy path')
    f['cfg'].update(style35=p,source=str(raw),source35='bad',mode='preview35')
    rejects(worker['main'],'changed source rejected before preview')
