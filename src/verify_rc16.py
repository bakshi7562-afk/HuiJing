"""Standalone offline checks. No server, model, subprocess or network access."""
import sys,json,runpy,copy,tempfile,math
from pathlib import Path
def offline(name,args):
    if name in ('socket.connect','socket.getaddrinfo','subprocess.Popen','os.system'):raise RuntimeError('offline tests only')
sys.addaudithook(offline)
from PIL import Image
import numpy as np
here=Path(__file__).resolve().parent
policy=runpy.run_path(str(here/'score13.py'))
z=policy['zones']
pt=policy['portrait']
def check(ok,msg):
    if not ok:raise AssertionError(msg)
    print('PASS',msg)
def reject(call,msg):
    try:call()
    except ValueError:check(True,msg);return
    raise AssertionError(msg)
def read(f):return json.loads(f.read_text(encoding='utf-8-sig'))
# A contour near the bottom and a separate small background object.
shape=[[329,736,366,726,400,769,454,824,496,898,521,964,522,1000,409,1000,399,912,372,862,345,836,337,779],[948,76,998,76,998,180,946,180]]
marks=dict(x=504,y=484,chin=887,span=240)
t=dict(marks=marks,hands=1,side='left',contact='touch',mouth='smile',eyes='open',gaze='viewer',tilt16=-13.5)
rect=[335,709,517,1000]
graph={k:dict(inputs={}) for k in ('2','9','11','12','13')}
graph['11']['inputs']['model']=['2',0]
graph['12']['inputs']['vae']=['1',2]
graph['13']['inputs']['images']=['12',0]
cfg=dict(canny=True,width=768,height=432,graph=graph,zones15=True,portrait14=t,hand15=rect,
         review15=True,detail16=True,keep16=shape,focus16=True,reference='fixture',role='horns')
g=z['graph'](copy.deepcopy(graph),cfg)
check(g['13']['inputs']['images']==['57',0],'output through compositor')
check(g['57']['inputs']['destination']==['12',0] and g['57']['inputs']['source']==['5',0],'keep source only under mask')
check(g['57']['inputs']['mask']==['56',0] and g['56']['inputs']['image']==['55',0],'compositor reads explicit mask')
check(graph['13']['inputs']['images']==['12',0] and '57' not in graph,'preset unchanged')
plain=cfg.copy();plain.pop('keep16')
check('57' not in z['graph'](copy.deepcopy(graph),plain),'no compositing by default')
for i,bad in enumerate(([],None,[[0,1,2,3,4]],[[0,0,10,20,True,30]],[[0,0,20,500,1001,2]],[[0,0,1,0,2,0]],shape*4,[[0,0,1000,0,1000,1000,0,1000]])):
    reject(lambda:z['keep16'](dict(cfg,keep16=bad),16/9,768,432),'reject invalid keep area '+str(i))
reject(lambda:z['keep16'](cfg,16/9,640,640),'cropped keep region')
with tempfile.TemporaryDirectory() as root:
    folder=Path(root)
    source=np.zeros((432,768,3),dtype=np.uint8)
    source[315:,282:393]=(234,180,146)
    origin=Image.fromarray(source)
    d=z['build'](cfg,folder,origin)
    keep=np.array(Image.open(d/'keep.png'))
    check(keep[372,311]==255 and keep[55,748]==255,'two opaque interiors')
    check(keep[200,384]==0 and np.all(keep[:313,:500]==0),'no area spills onto eyes')
    check(np.count_nonzero((keep>0)&(keep<255))>10,'feather inside outline')
    hand=np.array(Image.open(d/'hand.png'))
    check(hand[360,312]>hand[360,262] and hand[360,312]>210,'hand protection follows palm contrast')
    noise=np.array(Image.open(d/'noise.png'))
    check(noise[372,311]==0,'no noise at keep center')
    z['attach'](g,d,lambda f:f.name if f.exists() else 'missing')
    check(g['55']['inputs']['image']=='keep.png','attach mask')
    check(read(d/'layout.json')['keep16']==shape,'replay shapes recorded')
    check(np.array_equal(source,np.asarray(origin)),'input never overwritten')
check(abs(z['angle16'](marks,-100,1536,864)+13.2)<.1,'tilt uses actual aspect')
check(z['angle16'](marks,0,1536,864)==0,'straight gaze line')
obs=dict(t,hand15=rect)
check(not pt['compare'](t,obs),'same tilt')
check('tilt16' in pt['compare'](t,dict(obs,tilt16=10)),'opposite tilt blocked')
check('tilt16' in pt['compare'](t,dict(obs,tilt16=None)),'missing tilt flagged')
check(not pt['compare'](t,dict(obs,tilt16=-1.5)),'tilt tolerance boundary')
window=z['window16'](obs,t)
check(window[0]<335 and window[1]<709 and window[3]==1000,'close-up contains context clipped to frame')
check(z['window16'](dict(obs,side='right'),t)==None,'never inspect wrong hand')
for raw,expected in (('{}','unknown'),('not JSON','unknown'),('{"state":"normal","reason":"无法确认"}','unknown'),('{"state":"normal","reason":"连接自然"}','normal'),('{"state":"broken","reason":"穿入脸颊"}','broken')):
    check(z['detail16'](lambda q:raw,pt['query'],window)['state']==expected,'close-up '+raw)
row=dict(rows=[[10,'ok']]*6,observed14=obs,audit15=dict(left='yes',right='no',anatomy='normal',expression='natural',beauty=8),detail16=dict(state='normal'))
policy['assess'](row,cfg);check(row['eligible'],'normal visible junction can pass')
for state in ('broken','unknown',None):
    a=dict(row,detail16={'state':state});policy['assess'](a,cfg)
    check(not a['eligible'] and a['checks15'],'no hidden hand pass '+str(state))
for name in ('left','right','expression'):
    a=dict(row,audit15=dict(row['audit15'],**{name:'unknown'}));policy['assess'](a,cfg)
    check(not a['eligible'],'incomplete evidence '+name)
input_data=[dict(left_eye=[310,470,458,600],right_eye=[559,367,690,500],mouth=[488,699,583,762],face=[295,210,725,888]),
    dict(hands=1,boxes=[rect],cheek=1),{'位置':'画面左','动作':'轻触','眼睛':'睁眼','嘴':'微笑','可见手数':1},dict(eyes='open',mouth='smile',gaze='away',torso='absent')]
output=pt['measure'](lambda prompt:json.dumps(input_data.pop(0)))
check(output['gaze']=='away' and output['dy16']<0,'gaze away and signed slope')
check(not input_data,'no additional landmark request')
if len(sys.argv)>1:
    # Local regression fixture is optional. Never label this a fresh model evaluation.
    folder=Path(sys.argv[1])
    scores=read(folder/'review15/scores.json')
    ref=read(folder/'review15/job.json')
    earlier=[s['eligible'] for s in scores]
    for s in scores:policy['assess'](s,ref)
    check([s['eligible'] for s in scores]==earlier,'preserve old evaluation with original rules')
    check(len(scores)==13 and sum(earlier)==5,'five accepted and eight rejected in RC15 fixture')
    strict=dict(ref,detail16=True)
    for s in scores:policy['assess'](s,strict)
    check(all(not s['eligible'] for s in scores),'no unsupported pass under new rules without close-up evidence')
    for tag in ('si','jinhsi','lily','phoebe','jinhsi_old'):
        data=read(folder/'cross'/tag/'job.json')
        raw=Image.open(folder/'cross'/tag/'zones15/canvas.png').convert('RGB')
        with tempfile.TemporaryDirectory() as temp:
            data.update(keep16=shape,focus16=True)
            d=z['build'](data,Path(temp),raw)
            graph=z['graph'](copy.deepcopy(data['graph']),data)
            mask=np.array(Image.open(d/'keep.png'))
            check(mask.shape==(864,1536) and mask[745,630]==255 and mask[110,1485]==255 and mask[464,627]==0 and graph['57']['inputs']['source']==['5',0],'replay mask and graph '+tag)


# Verify the actual queue state machine in memory. Subprocesses and network are blocked above.
import contextlib,types
def stopped(fn,name):
    try:fn()
    except RuntimeError:check(True,name);return
    raise AssertionError(name)
with tempfile.TemporaryDirectory() as td:
    fold=Path(td)
    target=fold/'task';target.mkdir()
    path=target/'job.json';path.write_text(json.dumps(cfg))
    orig_argv=sys.argv
    sys.argv=['offline',str(path)]
    engine=runpy.run_path(str(here/'local10.py'))['main'].__globals__
    sys.argv=orig_argv
    engine['log']=lambda *_:None
    hand=z['build'](cfg,target,origin)
    draft=target/'draft_01.png'
    origin.save(draft)
    engine['finish16'](draft,'draft_01')
    check(engine['verify_keep16'](draft),'receipt binds pixels to canvas and keep mask')
    candidate=fold/'end';candidate.mkdir()
    engine.update(out=candidate)
    engine['carry16'](draft)
    check((candidate/'zones15/keep.png').read_bytes()==(hand/'keep.png').read_bytes(),'mask survives stage change')
    for name in ('up','final'):
        f=candidate/(name+'.png')
        Image.new('RGB',(1536,864),(20,30,225)).save(f)
        engine['finish16'](f,name)
        im=Image.open(f)
        check(im.getpixel((622,744))==(234,180,146) and im.getpixel((625,420))==(20,30,225),'interior preserved, eyes untouched '+name)
        check(engine['verify_keep16'](f) and (candidate/'zones15'/('raw_'+f.name)).is_file(),'raw and receipt '+name)
        im.close()
    (candidate/'zones15/keep.png').write_bytes(b'stale')
    stopped(lambda:engine['verify_keep16'](f),'no reuse of modified keep mask')
    key=engine['check16'](target,1)
    draft.write_bytes(b'new picture')
    stopped(lambda:engine['check16'](target,1,key),'no stale ranking for replaced image')
    stopped(lambda:engine['verify_keep16'](draft),'no carry to changed JPG or PNG')
    # Fake sampler, real queue policy. Ensure detail mode reaches the child reviewer.
    model=fold/'models/text_encoders/qwen3vl_4b_fp8_scaled.safetensors'
    model.parent.mkdir(parents=True);model.touch()
    refpic=fold/'ref.png';origin.save(refpic)
    queue=dict(cfg,reference=str(refpic),count=2,retry=0,seed=45,mode='auto',autoFinish=False,threshold=70)
    seen=[]
    def child(stage,options):
        folder=fold/('run_'+stage);folder.mkdir()
        seen.append(stage)
        if options['mode']=='draft':
            for n in (1,2):origin.save(folder/('draft_%02d.png'%n))
        elif options['mode']=='judge':
            assert options['detail16']
            (folder/'scores.json').write_text(json.dumps([dict(row,file=f,detail16=dict(state='normal' if i else 'broken')) for i,f in enumerate(options['files'])]))
        return folder
    new=fold/'run';new.mkdir()
    engine.update(out=new,cfg=queue,root=fold,child10=child)
    engine['flow10']()
    saved=read(new/'progress.json')
    check(saved['selected_seed']==46 and saved['selected'].endswith('draft_02.png'),'auto chooses clean hand and true second seed')
    check(len(saved['runs'][0]['hash16'])==2 and saved['runs'][0]['report16'],'finished batch and scores stamped')
    restart=fold/'restart';restart.mkdir()
    engine.update(out=restart,cfg=dict(queue,resume10=str(new)))
    engine['flow10']()
    check(read(restart/'progress.json')['selected_seed']==46 and len(seen)==2,'resume without generating again')
    report=fold/'run_judge0/scores.json';report.write_bytes(b'[]')
    stopped(engine['flow10'],'changed report suspends automatic finish')
    # Deterministic in-memory stand-ins. No ComfyUI or Torch is loaded.
    class FakeClip:
        def tokenize(self,q,image):
            if q==z['CONTACT16']:self.zoom_shape=image.shape
            return q
        def decode(self,s):return s
        def generate(self,q,**kw):
            if q==pt['LANDMARKS']:return json.dumps(dict(left_eye=[310,470,458,600],right_eye=[559,367,690,500],mouth=[488,699,583,762],face=[295,210,725,888]))
            if q==pt['HANDS']:return json.dumps(dict(hands=1,boxes=[rect],cheek=1))
            if q==pt['CONTACT']:return json.dumps({'位置':'画面左','动作':'轻触','眼睛':'睁眼','嘴':'微笑','可见手数':1})
            if q==pt['EXPRESSION']:return json.dumps(dict(eyes='open',mouth='smile',gaze='viewer',torso='absent'))
            if q==z['CHECK']:return json.dumps(dict(left='yes',right='no',anatomy='normal',expression='natural',beauty=8,reason='ok'))
            if q==z['CONTACT16']:return json.dumps(dict(state='broken',reason='手掌与耳环融合'))
            return '\n'.join('%s|9|ok'%i for i in range(1,7))
    mock=FakeClip()
    sd=types.SimpleNamespace(load_clip=lambda **kw:mock,CLIPType=types.SimpleNamespace(KREA2=1))
    sys.modules['comfy']=types.SimpleNamespace(sd=sd);sys.modules['comfy.sd']=sd
    sys.modules['torch']=types.SimpleNamespace(inference_mode=contextlib.nullcontext,from_numpy=lambda x:x,cuda=types.SimpleNamespace(is_available=lambda:False))
    judge=runpy.run_path(str(here/'judge10.py'))['main'].__globals__
    judge['root']=fold
    path.write_text(json.dumps(dict(queue,mode='judge',files=[str(refpic)])))
    sys.argv=['judge',str(path)]
    judge['main']()
    sys.argv=orig_argv
    row16=read(target/'scores.json')[0]
    assert not row16.get('error'),row16
    check(not row16['eligible'] and row16['detail16']['state']=='broken','localized artifact overrules strong full image score')
    check(mock.zoom_shape[2]<768 and mock.zoom_shape[1]<432,'local pass only sees cropped area')
    check('触脸局部放大' in (target/'report.txt').read_text(encoding='utf8'),'detail evidence in user report')

