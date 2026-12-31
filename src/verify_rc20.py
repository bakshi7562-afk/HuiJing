"""RC20 deterministic regression tests. No model or service is required."""
import json,sys,os,runpy,tempfile,copy,types
from pathlib import Path
from contextlib import redirect_stderr
from io import StringIO
from unittest.mock import patch
from PIL import Image
here=Path(__file__).resolve().parent
rt=runpy.run_path(str(here/'runtime20.py'))
def check(value,name):
    if not value:raise AssertionError(name)
    print('PASS',name)
def reject(fn,name):
    try:fn()
    except (RuntimeError,ValueError,InterruptedError,OSError):check(True,name)
    else:raise AssertionError(name)
def read(path):return json.loads(path.read_text('utf-8-sig'))
def write(path,value):path.write_text(json.dumps(value,ensure_ascii=False),encoding='utf8')
def gpu(free,total=8192):
    it=iter(free)
    return types.SimpleNamespace(cuda=types.SimpleNamespace(is_available=lambda:True,mem_get_info=lambda:(next(it)*2**20,total*2**20)))
with tempfile.TemporaryDirectory() as temp,patch.dict(os.environ,{},clear=False):
    lib=Path(temp);home=lib/'自定义 数据目录';src=lib/'ComfyUI'
    os.environ.update(HUIJING_PROFILE20='compact',HUIJING_BASE20=str(home),HUIJING_CODE20=str(src))
    check(rt['paths20']()==(home,src),'separate code and model directories with spaces')
    flags=rt['flags20'](home,src)
    check('--lowvram' in flags and flags[-2:]==['--base-directory',str(home)],'compact standalone flags')
    check('--base-directory' not in rt['flags20'](home,home),'ordinary installation')
    sleeps=[]
    with redirect_stderr(StringIO()) as waiting:
        rt['wait20'](gpu([2200,4600,5700]),sleep=sleeps.append)
    check(waiting.getvalue().count('12 秒')==1,'show wait message once only')
    check(sleeps==[1,1],'wait for prior model then accept boundary')
    sleeps.clear()
    with redirect_stderr(StringIO()):
        reject(lambda:rt['wait20'](gpu([5600]*13),sleep=sleeps.append),'timeout keeps 5700 MiB threshold')
    check(len(sleeps)==12,'wait is bounded')
    reject(lambda:rt['wait20'](gpu([3000],4000),sleep=sleeps.append),'impossible device fails immediately')
    (lib/'stop').touch()
    reject(lambda:rt['wait20'](gpu([7000]),lib),'stop while waiting')
    (lib/'stop').unlink()
    os.environ['HUIJING_PROFILE20']='standard'
    check(rt['flags20'](home,home)==['--reserve-vram','3'],'retain standard service flags')
    with redirect_stderr(StringIO()):
        reject(lambda:rt['wait20'](gpu([5699]*13),sleep=lambda x:None),'standard mode still enforces 5700 MiB after the release window')
    os.environ['HUIJING_PROFILE20']='compact'
    check(rt['is_oom20']('CUDA out of memory') and not rt['is_oom20']('显存可用 8 GB'),'classify resource errors only')
    cfg=dict(mode='auto',reference='',role='green hair',standards=[],name10='demo',retry=0,count=3,seed=2**64-2,
       width=1280,height=720,external=True,threshold=70,autoFinish=False,release10=False,
       graph={'11':{'class_type':'KSampler','inputs':{'seed':31}}})
    job=lib/'job.json';write(job,cfg)
    sys.argv=['local10.py',str(job)]
    env=runpy.run_path(str(here/'local10.py'))['main'].__globals__
    check(env['code20']==src and env['root']==home,'actual worker respects configured paths')
    calls=[]
    def api(route,data=None,raw=False):
        calls.append((route,data))
        return dict(queue_pending=[],queue_running=[])
    env.update(api=api,log=lambda s:None,time=types.SimpleNamespace(sleep=lambda _:None))
    check(not env['release10']() and not calls,'shared server never unloaded by default')
    check(not env['release10'](owned=True) and not calls,'stage change cannot override an existing server permission')
    env['cfg']['release10']=True
    check(env['release10']() and [v[0] for v in calls]==['queue','free'],'idle confirmed before authorized unload')
    for q in [dict(queue_pending=['other'],queue_running=[]),dict(queue_pending=[],queue_running=['other']),{},None]:
        env.update(api=lambda route:q)
        reject(env['release10'],'unknown or busy state blocked '+str(q))
    old_calls=len(calls)
    env.update(api=api,boot13="a",bootRoute13="features")
    reject(env['release10'],'absent previous boot identity blocks release')
    check(all(route!='free' for route,_ in calls[old_calls:]),'no model unload after a server identity change')
    env.update(proc=object(),api=api,boot13=None)
    check(not env['release10'](),'private draft service closes on its own')
    check(env['release10'](owned=True),'owned idle service can release between stages')
    env.update(proc=None)
    weights=home/'models/text_encoders/qwen3vl_4b_fp8_scaled.safetensors';weights.parent.mkdir(parents=True);weights.touch()
    with patch.dict(sys.modules,{'torch':None}):
        report=rt['probe20']()
        check(report['total']==0 and 'PyTorch 检测失败' in report['report'] and 'Qwen3-VL  已找到' in report['report'],'paths still checked when torch is missing')
    attempts=[];finished=[]
    def child(stage,task):
        folder=env['out'].parent/(env['out'].name+'_'+stage)
        folder.mkdir();write(folder/'job.json',task)
        if task['mode']=='judge':
            rows=[dict(file=f,rows=[[9,'ok'] for _ in range(6)]) for f in task['files']]
            write(folder/'scores.json',rows);return folder
        def generate(g,key,tag):
            seed=g['11']['inputs']['seed'];attempts.append(seed)
            if len(attempts) in (2,4):raise RuntimeError('CUDA out of memory')
            img=folder/(tag+'.png')
            Image.new('RGB',(16,16),(len(attempts),1,2)).save(img);finished.append(seed)
            write(img.with_suffix('.json'),g);return img
        write(job,task)
        sub=runpy.run_path(str(here/'local10.py'))['main'].__globals__
        sub.update(out=folder,connect=lambda:None,preflight=lambda gs:None,watch=types.SimpleNamespace(start=lambda:None),run=generate,log=lambda s:None)
        sub['main']()
        return folder
    env.update(child10=child)
    def setup(name,prev=None):
        folder=lib/name;folder.mkdir()
        current=copy.deepcopy(cfg)
        if prev:current['resume10']=str(prev)
        env.update(out=folder,cfg=current)
        return folder
    d=setup('first')
    reject(env['flow10'],'first OOM pauses batch')
    state=read(d/'progress.json')
    check(state['memory20'] and len(state['partial20']['files'])==1,'persist first completed image')
    b=setup('second',d)
    reject(env['flow10'],'second OOM pauses without replacing previous files')
    state=read(b/'progress.json')
    check(len(state['partial20']['files'])==2,'accumulate prior progress across pauses')
    c=setup('third',b)
    env['flow10']()
    check(read(c/'progress.json')['stage']=='完成','third attempt reaches selection')
    check(finished==[2**64-2,2**64-1,0],'no regeneration and correct uint64 wrap')
    check((lib/'first_draft0/draft_01.png').read_bytes()==(lib/'third_draft0/draft_01.png').read_bytes(),'copied output exactly matches original')
    check([read(lib/('third_draft0/draft_%02d.json'%n))['11']['inputs']['seed'] for n in [1,2,3]]==finished,'preserve original stage metadata')
    setup('modified',b);env['cfg']['width']=1024
    reject(env['flow10'],'changed resolution rejected before resuming')
    setup('tamper',b);(lib/'second_draft0/draft_01.png').write_bytes(b'changed')
    reject(env['flow10'],'modified candidate rejected before resuming')
    check(len(attempts)==5,'rejected resumes never submit any prompt')
