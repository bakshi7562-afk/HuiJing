"""Deterministic regression checks, no external model and no user image."""
import os, runpy, json, tempfile, sys
from PIL import Image, PngImagePlugin
from pathlib import Path
import numpy as np
here=Path(__file__).parent
wd=runpy.run_path(str(here/'wd17.py'))
motion=runpy.run_path(str(here/'motion23.py'))
def check(test,label):
    if not test:raise AssertionError(label)
    print('PASS '+label)
def rejects(fn):
    try:fn()
    except ValueError:return True
    return False
labels=[(t,9) for t in wd['RATINGS24']]+[('unknown_character',4),('holding_hands',0),('standing',0),('smile',0),('table',0)]
a=np.array([[.05,.21,.3,.96,.99,.2,.25,.25,.35]],np.float32)
score=wd['score24']
result=score(a,labels,{})
tags={t['tag']:t['group24'] for t in result['tags']}
check(result['ratings24']==dict(general=.05,sensitive=.21,questionable=.3,explicit=.96),'independent ratings')
check(tags==dict(holding_hands='pair',standing='pose',smile='face',table='other'),'independent thresholds at equality')
check('unknown_character' not in tags and not set(tags).intersection(wd['RATINGS24']),'no character or rating prompt')
check(len(score(a,labels,{'pair24':21})['tags'])==3,'interaction limit')
check(len(score(a,labels,{'pose24':26})['tags'])==3,'posture limit')
check(len(score(a,labels,{'face24':26})['tags'])==3,'expression limit')
check(len(score(a,labels,{'percent':36})['tags'])==3,'common limit')
check(len(wd['score17'](a,labels,.34))==1,'ordinary WD unchanged')
check(not score(a[:,4:],labels[4:],{})['ratings24'],'legacy CSV without rating')
check('general' not in score(a,labels[:1]+labels[:1]+labels[2:],{})['ratings24'],'ambiguous rating suppressed')
check(rejects(lambda:score(a[:,:-1],labels,{})),'shape mismatch')
check(rejects(lambda:score(a*np.nan,labels,{})),'non finite')
check(rejects(lambda:score(a*2,labels,{})),'out of range')
check(all(rejects(lambda:score(a,labels,{'pair24':v})) for v in (4,101,False,'10')),'bad limits')
check(wd['group24']("hand_on_another's_shoulder")=='pair' and wd['group24']('hand_on_hip')=='pose','hand ownership')
check(wd['group24']('looking_at_another')=='pair' and wd['group24']('looking_at_viewer')=='face','direction')
check(wd['group24']('sex')=='pair' and wd['group24']('hug')=='pair','local interaction class')
planes=motion['layers24']
check(planes('layers','前景，中景','foreground, medium shot')=='foreground, midground','depth plane not camera distance')
check(planes('shot','前景，中景','foreground, medium shot')=='foreground, medium shot','camera distance unchanged')
check(planes('layers','前景，中景','medium shot')=='medium shot','ambiguous translation unchanged')
joints=wd['joints24']
p=np.zeros((2,17,2),np.float32)
p[0,:,0]=120;p[1,:,0]=450
p[:,11:13,1]=200;p[:,5:7,1]=50;p[:,9:11,1]=60
s=np.ones((2,17),np.float32)
check(joints(p,s,600,400)['count']==2 and not joints(p,s,600,400)['near'],'two separate bodies')
p[0,9]=[310,100];p[1,10]=[311,100]
near=joints(p,s,600,400)
check(near['near']==['1和2'] and '接触待核对' in near['note'],'near is not touch')
s[1,10]=.01
check(not joints(p,s,600,400)['near'],'occluded wrist')
s[0,:]=.05
check(joints(p,s,600,400)['count']==1,'unreliable torso ignored')
check('count' not in joints(p,s*0,600,400),'no guess on missing evidence')
check(rejects(lambda:joints(p[:,:5],s,600,400)),'malformed joints rejected')
b=np.array([[5,5,405,385],[2,4,12,27],[150,5,520,391]],np.float32)
check(len(wd['foreground24'](b))==2 and not len(wd['foreground24'](None)),'background suppressed')
os.environ['HUIJING_ADULT24']='0'
check(motion['query24']()==motion['QUERY23'],'ordinary prompt unchanged')
os.environ['HUIJING_ADULT24']='1'
check('不推测接触' in motion['query24'](),'private spatial prompt')
for key in ('HUIJING_BASE20','HUIJING_CODE20'):os.environ.pop(key,None)
try:check('缺少' in wd['dwpose24']('absent')['note'],'no missing model download')
except ModuleNotFoundError:print('PASS optional runtime absent')
inspect=wd['inspect24']
class Fake:
    def run(self,*args):return [a]
def fail(*args):raise RuntimeError('not available')
inspect.__globals__.update(read_labels=lambda path:labels,session17=lambda p:(Fake(),'input',448),inputs17=lambda *x:None,dwpose24=fail)
job=dict(model='offline',csv='offline',image='offline',skeleton24=True)
out=inspect(job)
check('未完成' in out['pose24']['note'] and out['ratings24']==result['ratings24'] and len(out['tags'])==4,'pose errors preserve WD')
# Only fixture PNGs are read, including on a fresh installation without history.
history=runpy.run_path(str(here/'history81.py'))
with tempfile.TemporaryDirectory() as tmp:
    root=Path(tmp)
    output=root/'output'
    key='test.safetensors'
    def fixture(folder,tag):
        p=output/folder/'nested'
        p.mkdir(parents=True,exist_ok=True)
        graph={'1':{'inputs':{'lora_name':key}},'2':{'inputs':{'text':tag}},
               '3':{'inputs':{'model':['1',0],'positive':['2',0],'negative':[]}}}
        meta=PngImagePlugin.PngInfo()
        meta.add_text('prompt',json.dumps(graph))
        Image.new('RGB',(8,8)).save(p/'mock.PNG',pnginfo=meta)
    fixture('normal','sky')
    check(history['scan'](output)=={},'missing private folder never falls back to public history')
    fixture('HJPrivate24','separate')
    fixture('normal/hjPRIVATE24','excluded')
    check(history['scan'](output)=={key:{'':1,'separate':1}},'private LoRA history isolated')
    os.environ['HUIJING_ADULT24']='0'
    check(history['scan'](output)=={key:{'':1,'sky':1}},'public LoRA history isolated case insensitively')
    jobfile=root/'job.json'
    jobfile.write_text(json.dumps(dict(mode='catalog',library=str(root/'works'),includeOutput=True)),encoding='utf8')
    os.environ['HUIJING_BASE20']=str(root)
    sys.argv=['local10.py',str(jobfile)]
    catalog=runpy.run_path(str(here/'local10.py'))['catalog10']
    catalog()
    index=root/'index.jsonl'
    entries=[json.loads(s) for s in index.read_text(encoding='utf8').splitlines()]
    check([Path(v['file']) for v in entries]==[output/'normal'/'nested'/'mock.PNG'],'gallery and history agree on public scope')
    os.environ['HUIJING_ADULT24']='1'
    catalog()
    check(index.read_text(encoding='utf8')=='','private catalog ignores stale public inclusion flag')
    fixture('normal',','.join('tag%d'%i for i in range(420)))
    os.environ['HUIJING_ADULT24']='0'
    check(history['scan'](output)[key]['']==1,'count survives long prompt truncation')
job['skeleton24']=False
check('已关闭' in inspect(job)['pose24']['note'],'skeleton opt out')
