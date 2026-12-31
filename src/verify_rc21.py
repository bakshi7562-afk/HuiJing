"""Deterministic reproductions for the primary profile. Uses no model weights or GPU."""
import contextlib,copy,io,json,os,runpy,sys,tempfile,types
from pathlib import Path
from unittest.mock import patch
from PIL import Image
import numpy  # preload before restoring mocked sys.modules between runs

base=Path(__file__).resolve().parent
def script(name):return runpy.run_path(str(base/(name+'.py')))
def read(p):return json.loads(p.read_text('utf-8-sig'))
def write(p,d):p.write_text(json.dumps(d,ensure_ascii=False),encoding='utf8')
def check(value,label):
    if not value:raise AssertionError(label)
    print('PASS',label)
def blocked(fn,label,expected=RuntimeError):
    try:fn()
    except expected as exc:
        check(True,label)
        return str(exc)
    raise AssertionError(label)
def gpu(total,*samples):
    it=iter(samples)
    def mem():return (next(it)*2**20,total*2**20)
    return types.SimpleNamespace(cuda=types.SimpleNamespace(is_available=lambda:True,mem_get_info=mem))

class Model:
    def __init__(self):self.idx=0;self.fault='oom'
    def tokenize(self,prompt,**kw):return prompt
    def decode(self,value):return value
    def generate(self,prompt,**kw):
        if self.fault=='anchor':raise RuntimeError('CUDA out of memory at anchor')
        self.idx+=1
        if self.idx==2 and self.fault=='oom':raise RuntimeError('CUDA out of memory in review')
        if self.idx==2 and self.fault=='bad':raise ValueError('broken response')
        if self.fault=='stop':(Path(sys.argv[1]).parent/'stop').touch()
        return '\n'.join('%d|%d|ok'%(i,8 if self.idx==1 else 9) for i in range(1,7))

with tempfile.TemporaryDirectory(prefix='绘境 21 ') as temp,patch.dict(os.environ,{},clear=False):
    root=Path(temp)
    os.environ.update(HUIJING_BASE20=str(root),HUIJING_CODE20=str(root),HUIJING_PROFILE20='standard')
    r=script('runtime20')
    check(r['flags20'](root,root)==['--reserve-vram','3'],'primary profile keeps the former full-size policy')
    for total in (12288,16384):
        sleeps=[]
        with contextlib.redirect_stderr(io.StringIO()):
            r['wait20'](gpu(total,4800,8000),sleep=sleeps.append)
        check(sleeps==[1],'transient shortage recovers on %d MiB'%total)
        r['wait20'](gpu(total,9800),sleep=sleeps.append)
        check(sleeps==[1],'immediate start with adequate free memory %d'%total)
    ticks=[]
    with contextlib.redirect_stderr(io.StringIO()):
        blocked(lambda:r['wait20'](gpu(16384,*([5500]*13)),sleep=ticks.append),'persistent shortage blocks model load')
    check(len(ticks)==12,'no unbounded wait on the primary profile')
    stop=root/'stop'
    with contextlib.redirect_stderr(io.StringIO()):
        blocked(lambda:r['wait20'](gpu(16384,2000),root,sleep=lambda _:stop.touch()),'cancel during memory wait',InterruptedError)
    stop.unlink()
    p=script('portrait14')
    def crash(_):raise RuntimeError('CUDA out of memory')
    blocked(lambda:p['query'](crash,'test'),'face geometry does not suppress a model OOM')
    check(p['query'](lambda _: 'bad JSON','test')=={},'invalid geometry still yields unknown')
    img=root/'sample.png';Image.new('RGB',(64,36),'grey').save(img)
    with patch.object(sys,'argv',['vision82.py',str(img),str(root/'metadata.txt'),'meta']):
        vision=script('vision82')
    with Image.open(img) as im:
        blocked(lambda:vision['details7'](im,{'face':[0,0,800,800]},lambda *_:crash(None)),'crop review bubbles up memory errors')

    model=Model()
    sd=types.SimpleNamespace(load_clip=lambda **kw:model,CLIPType=types.SimpleNamespace(KREA2=2))
    torch=types.SimpleNamespace(inference_mode=contextlib.nullcontext,from_numpy=lambda x:x,cuda=types.SimpleNamespace(is_available=lambda:False))
    modules={'torch':torch,'comfy':types.SimpleNamespace(sd=sd),'comfy.sd':sd}
    # Actual judge, report writer, policy and parent state machine. Only the external
    # render, the CUDA model and the child-process boundary are replaced.
    weights=root/'models/text_encoders/qwen3vl_4b_fp8_scaled.safetensors'
    weights.parent.mkdir(parents=True);weights.touch()
    cfg=dict(mode='auto',role='silver hair',reference='',standards=[],name10='test',seed=64,
             count=2,retry=0,threshold=72,width=1536,height=864,release10=False,external=True,
             autoFinish=True,detail='detail',neg='noise',denoise=.23,graph={'11':{'inputs':{'seed':64}}})
    job=root/'job.json';write(job,cfg)
    with patch.object(sys,'argv',['local10.py',str(job)]):
        m=script('local10')['flow10'].__globals__
    events=[]
    m.update(log=lambda *_:None,connect=lambda:events.append('connect'),
             api=lambda route,data=None:events.append(route) or dict(queue_pending=[],queue_running=[]),
             time=types.SimpleNamespace(sleep=lambda *_:None))
    def worker(stage,data):
        events.append(stage)
        target=root/(m['out'].name+'_'+stage);target.mkdir()
        location=target/'job.json';write(location,data)
        if data['mode']=='draft':
            for n in (1,2):Image.new('RGB',(160,90),(n*10,30,5)).save(target/('draft_%02d.png'%n))
        elif data['mode']=='judge':
            model.idx=0
            with patch.dict(sys.modules,modules),patch.object(sys,'argv',['judge10.py',str(location)]):
                script('judge10')['main']()
        else:Image.new('RGB',(data['width'],data['height'])).save(target/'final.png')
        return target
    def setup(s,**options):
        path=root/s;path.mkdir()
        m.update(child10=worker,cfg=dict(copy.deepcopy(cfg),**options),out=path)
        return path
    old=setup('first')
    blocked(m['flow10'],'second review OOM stops the whole batch')
    state=read(old/'progress.json')
    check(state.get('memory20') and 'pending' in state and 'selected' not in state,'saved pending state and no premature winner')
    check(events==['draft0','judge0'],'no refinement or retry after a partial score')
    check(len(read(root/'first_judge0/scores.json'))==1,'first valid review saved for inspection')
    model.fault=None
    nxt=setup('second',resume10=str(old),release10=True)
    m['flow10']()
    result=read(nxt/'progress.json')
    check(events[2:]==['connect','queue','free','judge0','final'],'authorized idle unload then re-evaluate without redrawing')
    check(result['selected_seed']==65 and result['score']==90,'second candidate can win after resuming')
    final=read(root/'second_final/job.json')
    check((final['width'],final['height'],final['seed'])==(2560,1440,65),'preserve the primary output size and winning seed')
    events.clear()
    setup('shared',resume10=str(old));m['flow10']()
    check(events==['judge0','final'],'no external unload without this run consent')
    path=setup('manual');files=[str(img),str(root/'first_draft0/draft_02.png')]
    model.fault='stop'
    blocked(lambda:worker('cancel',dict(cfg,mode='judge',files=files)),'cancel never reports partial success',InterruptedError)
    model.fault='anchor'
    blocked(lambda:worker('anchor',dict(cfg,mode='judge',files=files,reference=str(img))),'reference localization cannot hide OOM')
    model.fault='bad'
    blocked(lambda:worker('bad',dict(cfg,mode='judge',files=files)),'review exception cannot mark the batch complete')
    entries=[dict(file=f,rows=[[8,'ok']]*6) for f in files]
    for name,rows in [('missing',entries[:1]),('duplicate',entries[:1]*2),('foreign',[entries[0],dict(entries[1],file='old.png')]),
                      ('failed',[entries[0],dict(entries[1],error='CUDA out of memory')])]:
        blocked(lambda:m['best10'](rows,files),name+' report cannot drive automatic selection')
    check(m['best10'](entries[::-1],files)['eligible'],'report ordering is independent from file ordering')
