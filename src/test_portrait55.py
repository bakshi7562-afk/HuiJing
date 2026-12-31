"""Deterministic offline contracts for local portrait conditioning."""
import base64, hashlib, runpy, tempfile, sys
from pathlib import Path
import numpy as np
from PIL import Image
src=Path(__file__).resolve().parent
fn=runpy.run_path(str(src/'selective29.py'))['portrait55']
def check(ok,name):
    if not ok:raise AssertionError(name)
    print('PASS',name)
def digest(f):return hashlib.sha256(f.read_bytes()).hexdigest()
def encoded(f):return base64.b64encode(f.read_bytes()).decode()
with tempfile.TemporaryDirectory() as tmp:
    d=Path(tmp);p=d/'job.json';p.write_text('{}')
    sys.argv=['local10.py',str(p)]
    e=runpy.run_path(str(src/'local10.py'))['main'].__globals__
    model=d/'models'/'loras'/'test.safetensors'
    model.parent.mkdir(parents=True);model.write_bytes(b'only a fixture')
    cut=np.zeros((400,500),np.uint8);cut[12:360,35:460]=255
    mask=np.zeros_like(cut);mask[56:125,183:320]=255
    ref=np.full((400,500,3),160,np.uint8);ref[mask>0]=[35,52,67]
    f=d/'local.png';Image.fromarray(ref).save(f)
    Image.fromarray(mask).save(d/'marked.png')
    layer=Image.fromarray(cut)
    blank=np.full_like(ref,115)
    def reset():
        for name in ['canvas','tone28','pose28']:Image.fromarray(blank).save(d/(name+'.png'))
        layer.save(d/'cut.png')
    pts=[420,495,580,495,500,610]
    prof=dict(version=1,kind='horns',role=model.name,modelHash=digest(model),file=str(f),sha256=digest(f),mask=encoded(d/'marked.png'),points=pts)
    job=dict(identity55=prof,points34=pts,feature54=3,identity28=True,pose53=True,lock26=True,mask84='ok',canny=True,
             graph={'2':dict(class_type='LoraLoader',inputs=dict(lora_name=model.name,strength_model=.9))})
    e['cfg']=job;check(e['check26'](),'local profile mode')
    for change in [dict(feature54=0),dict(crest54='hat'),dict(identity55=None),dict(pose53=False)]:
        e['cfg']=dict(job,**change)
        try:e['check26']()
        except ValueError:check(True,'inconsistent mode rejected');continue
        raise AssertionError(change)
    for change in [dict(identity55=dict(prof,sha256='stale')),dict(clear55='mask'),dict(identity55=dict(prof,kind='hat'))]:
        check(e['identity20'](job)!=e['identity20'](dict(job,**change)),'resume includes binding')
    def run(j,matte=layer):
        return fn(matte,d,(0,0,500,400),j,d)
    for kind in ['horns','hat','detail']:
        reset();run(dict(job,identity55=dict(prof,kind=kind)))
        pose=np.asarray(Image.open(d/'pose28.png'))
        noise=np.asarray(Image.open(d/'cut.png'))
        check(np.array_equal(pose[cut==0],blank[cut==0]) and not noise[cut==0].any(),'protected '+kind)
        check(np.any(pose!=blank) and np.array_equal(pose[193:,:],blank[193:,:]),'eyes and mouth excluded '+kind)
    for fields in [dict(sha256='changed'),dict(modelHash='invalid'),dict(role='other'),dict(points=[0]*6),dict(file=str(d/'missing.png')),dict(kind='automatic')]:
        reset()
        try:run(dict(job,identity55=dict(prof,**fields)))
        except ValueError:check(True,'invalid material or geometry rejected');continue
        raise AssertionError(fields)
    try:run(job,Image.fromarray(np.zeros_like(cut)))
    except ValueError:check(True,'no spill when matte too narrow')
    else:raise AssertionError('empty mask')
    reset();area=np.zeros_like(cut);area[300:320,320:360]=255
    Image.fromarray(area).save(d/'c.png')
    run(dict(job,clear55=encoded(d/'c.png')))
    check(np.array_equal(area,np.asarray(Image.open(d/'clear55.png'))),'local clearing')
    new=dict(job,focus56=True)
    check(e['identity20'](new)!=e['identity20'](job),'focus resume invalidation')
    check(e['identity20'](new)!=e['identity20'](dict(new,accent56={'file':'test'})),'accessory resume invalidation')
    for item in [dict(job,accent56={}),dict(job,focus56='True'),dict(new,feature54=2,identity55=None)]:
        e['cfg']=item
        try:e['check26']()
        except ValueError:check(True,'reject inconsistent detail options');continue
        raise AssertionError('invalid detail options')
    reset();run(dict(new,clear55=encoded(d/'c.png')))
    end=runpy.run_path(str(src/'selective29.py'))['finish56']
    result=np.asarray(end(Image.fromarray(blank),layer,d,(0,0,500,400),True))
    check(np.array_equal(result[cut==0],blank[cut==0]),'no detail edits outside matte')
    check(np.array_equal(result[190:260],blank[190:260]),'no edit on face')
    for change in [dict(role='other'),dict(sha256='stale')]:
        reset();bad=dict(prof,marks=[dict(label='pin',polygons=[[[150,140],[188,140],[170,150]]])])
        bad.update(change)
        try:run(dict(new,identity55=dict(prof,kind='hat'),accent56=bad))
        except ValueError:check(True,'accessory mismatch blocked');continue
        raise AssertionError('mismatch')

