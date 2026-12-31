"""Test local head conditioning without weights, network activity or GPU use."""
from pathlib import Path
import sys,runpy,tempfile
import numpy as np
from PIL import Image
src=Path(__file__).resolve().parent
sel=runpy.run_path(str(src/'selective29.py'))
def check(ok,title):
    if not ok:raise AssertionError(title)
    print('PASS',title)
with tempfile.TemporaryDirectory() as td:
    d=Path(td);f=d/'job.json';f.write_text('{}','utf8')
    sys.argv=['local10.py',str(f)]
    eng=runpy.run_path(str(src/'local10.py'))['main'].__globals__
    cfg=dict(lock26=True,canny=True,identity28=True,mask84='m',pose53=True)
    eng['cfg']=cfg
    check(eng['check26'](),'legacy accepted')
    enhanced=dict(cfg,feature54=2,points34=[414,550,588,562,500,760],crest54='horns')
    for item in [dict(cfg,feature54=True),dict(cfg,feature54=4),dict(cfg,pose53=False,feature54=2),dict(cfg,feature54=1,crest54='hat'),dict(cfg,feature54=2,crest54='halo')]:
        eng['cfg']=item
        try:eng['check26']()
        except ValueError:check(True,'reject invalid feature values')
        else:raise AssertionError(item)
    check(len(set(eng['identity20'](c) for c in [cfg,enhanced,dict(enhanced,crest54='hat'),dict(enhanced,points34=None)]))==4,'resume includes geometry')
    mask=np.zeros((400,600),np.uint8);mask[6:395,38:568]=255;mask[27:65,331:343]=0
    base=np.full((*mask.shape,3),110,dtype=np.uint8)
    def sample(job,cut=mask):
        for n in ('pose28','tone28'):Image.fromarray(base).save(d/(n+'.png'))
        layer=Image.fromarray(cut);layer.save(d/'cut.png')
        note=sel['crown54'](layer,d,(0,0,600,400),job)
        def read(k):
            with Image.open(d/(k+'.png')) as im:return np.array(im)
        return note,read('pose28'),read('tone28'),read('cut')
    for opt in ['horns','hat']:
        note,pose,tone,noise=sample(dict(enhanced,crest54=opt))
        check('双眼' in note and (pose!=base).any() and (tone!=base).any(),'guide applied '+opt)
        check(np.array_equal(pose[mask==0],base[mask==0]) and np.array_equal(tone[mask==0],base[mask==0]) and not noise[mask==0].any(),'never expand mask')
        check(np.array_equal(tone[250:],base[250:]) and np.array_equal(noise[250:],mask[250:]),'lower region untouched')
        check(np.array_equal(noise,mask)==(opt=='hat') and noise[mask>0].min()>=203,'noise range')
    for test in [cfg,dict(enhanced,points34=[]),dict(enhanced,points34=[10]*6),dict(enhanced,points34=[10,25,11,26,18,40]),dict(enhanced,points34=[414,550,588,562,500,255])]:
        note,pose,tone,noise=sample(test)
        check(np.array_equal(pose,base) and np.array_equal(tone,base) and np.array_equal(noise,mask),'fallback without landmarks')
    limited=mask.copy();limited[:,:345]=0
    note,pose,tone,noise=sample(enhanced,limited)
    check('不足' in note and np.array_equal(pose,base) and np.array_equal(tone,base) and np.array_equal(noise,limited),'clipped horn veto')
    # Tall side lobes should not produce a separate second pair at the brow.
    tall=dict(enhanced,points34=[414,650,588,650,500,840])
    note,pose,tone,noise=sample(tall)
    check('双眼' in note and (noise[45:96]<mask[45:96]).any() and np.array_equal(noise[190:],mask[190:]),'reuse upper silhouette')
