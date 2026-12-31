"""Exercise real queue state transitions against synthetic, deterministic local outputs."""
from pathlib import Path
import os,sys,copy,json,runpy,tempfile,io
from PIL import Image
from unittest.mock import patch

here=Path(__file__).resolve().parent
failures=[]
def check(v,label):
    if not v:failures.append(label)
    print(('PASS ' if v else 'FAIL ')+label)
def read(f):return json.loads(f.read_text('utf-8-sig'))
def write(f,x):f.write_text(json.dumps(x,ensure_ascii=False),encoding='utf8')
def png(f,size,c=22):Image.new('RGB',size,(c,5,8)).save(f)
def failure(fn):
    try:fn()
    except (RuntimeError,ValueError,OSError) as e:return str(e)
    return ''
with tempfile.TemporaryDirectory(prefix='续跑 22 ') as t,patch.dict(os.environ,{'HUIJING_PROFILE20':'standard'}):
    root=Path(t)
    qwen=root/'models/text_encoders/qwen3vl_4b_fp8_scaled.safetensors'
    qwen.parent.mkdir(parents=True);qwen.touch()
    source=root/'ref.png';png(source,(160,90))
    data=dict(mode='auto',seed=18446744073709551615,count=2,retry=0,threshold=70,role='silver hair, blue eyes',
       name10='test',standards=[],reference=str(source),source=str(source),width=1536,height=864,
       external=True,release10=False,autoFinish=True,detail='  city, city, sky  ',neg=' (noise:1.2) ',denoise=.23,
       graph={'3':{'inputs':{'text':' moon, moon, (light:1.1) '}},'11':{'inputs':{'seed':18446744073709551615}}})
    job=root/'job.json';write(job,data)
    with patch.object(sys,'argv',['local10.py',str(job)]):
        m=runpy.run_path(str(here/'local10.py'))['flow10'].__globals__
    events=[];fault=''
    def child(stage,task):
        folder=root/(m['out'].name+'_'+stage)
        folder.mkdir();write(folder/'job.json',task)
        events.append(task['mode'])
        if task['mode']=='draft':
            for i in [1,2]:png(folder/('draft_%02d.png'%i),(160,90),i)
        elif task['mode']=='judge':
            if fault=='judge':raise RuntimeError('CUDA out of memory')
            rows=[dict(file=f,rows=[[n,'ok'] for _ in range(6)]) for f,n in zip(task['files'],(8,9))]
            if fault=='broken':rows[1]['rows']=rows[1]['rows'][:-1]
            if fault=='missing':rows[1]['rows'][0]=[None,'NA']
            write(folder/'scores.json',rows)
        else:
            size=task['width'],task['height']
            if task['mode']=='final':png(folder/'up.png',size)
            if fault=='post':raise RuntimeError('CUDA out of memory')
            if fault=='badfinal':(folder/'final.png').write_bytes(b'not a picture')
            elif fault=='wrongsize':png(folder/'final.png',(32,32))
            else:png(folder/'final.png',size)
        return folder
    m.update(root=root,code20=root,child10=child,log=lambda *_:None)
    def run(name,previous=None,fail='',**kw):
        global fault
        events.clear();fault=fail
        out=root/name;out.mkdir()
        task=copy.deepcopy(data);task.update(kw)
        if previous:task['resume10']=str(root/previous)
        write(out/'job.json',task);m.update(cfg=task,out=out)
        error=failure(m['flow10'])
        state=read(out/'progress.json')
        return error,state
    error,st=run('paused',fail='judge')
    check(error and 'pending' in st and events==['draft','judge'],'pause keeps the complete draft set')
    for k,v in [('seed',1),('role','red hair'),('width',1280),('denoise',.37),('detail','city, city, sky'),('neg','noise'),
                ('standards',[str(source)]),('postSeed19','31'),('threshold',79),('counts19',{'moon':1}),
                ('graph',{'3':{'inputs':{'text':'moon'}},'11':data['graph']['11']})]:
        error,_=run('change_'+k,'paused',**{k:v})
        check(error and not events,'reject changed '+k+' before child execution')
    png(source,(160,90),127)
    error,_=run('other_photo','paused')
    check(error and not events,'reject replaced reference even at same size')
    png(source,(160,90))
    error,st=run('again','paused')
    check(not error and events==['judge','final'] and st.get('selected_seed')==0,'resume evaluates without another render and wraps uint64 seed')
    fin=read(root/'again_final/job.json')
    check(fin['seed']==0 and fin['detail']==data['detail'] and fin['neg']==data['neg'],'exact prompts and winning seed are preserved')
    for kind in ('broken','missing'):
        error,st=run('score_'+kind,fail=kind)
        check(error and 'pending' in st and 'final' not in events,'no automatic selection on '+kind+' applicable scores')
    for kind in ('badfinal','wrongsize'):
        error,st=run('final_'+kind,fail=kind)
        check(error and not st.get('final') and st.get('selected'),'reject '+kind+' output without losing selection')
    error,st=run('a',fail='post')
    check(error and 'selected' in st,'preserve selection after refine failure')
    error,st=run('b','a','post')
    check(error and events==['resume'],'first resume reuses verified upscale')
    error,st=run('c','b')
    check(not error and events==['resume'] and read(root/'c_final/job.json')['source']==str(root/'a_final/up.png'),'second resume reuses original verified upscale')
    up=root/'a_final/up.png'
    png(up,(2560,1440),186)
    error,st=run('replaced','a')
    check(not error and events==['final'],'changed same-size upscale triggers new upscale only')
    saved=read(root/'a/progress.json')
    modified=copy.deepcopy(saved);modified['runs'][0]['seed']=33;write(root/'a/progress.json',modified)
    error,_=run('reseed','a')
    check(error and not events,'cannot derive a seed from an altered batch record')
    write(root/'a/progress.json',saved)
    error,st=run('old',fail='judge')
    old={k:v for k,v in st.items() if not k.endswith('22')}
    write(root/'old/progress.json',old)
    error,_=run('legacy','old')
    check(not error and events==['judge','final'],'RC21 progress with matching original job remains usable')
    error,_=run('legacy_change','old',seed=401)
    check(error and not events,'legacy job must agree with imported queue')
    # Check the image transport using the actual local worker, without opening any socket.
    target=root/'transport';target.mkdir()
    m.update(out=target,cfg=dict(data,mode='draft'),proc=None,boot13=None)
    received=[]
    def api(route,data=None,raw=False):
        if route=='prompt':received.append(route);return {'prompt_id':'local123'}
        if route=='history/local123':return {'local123':dict(outputs={'13':{'images':[{'filename':'frame.png'}]}})}
        if route.startswith('view?'):return payload
        raise AssertionError(route)
    m.update(api=api)
    graph={'13':{'class_type':'SaveImage','inputs':{}}}
    payload=b'\x89PNG\r\n\x1a\ntruncated'
    e=failure(lambda:m['run'](graph,'13','draft_01'))
    check(e and not (target/'draft_01.png').exists() and not list(target.glob('*.part')),'truncated PNG is never committed')
    payload=source.read_bytes()
    m['run'](graph,'13','draft_02')
    check((target/'draft_02.png').read_bytes()==payload,'valid PNG is preserved byte for byte')
    e=failure(lambda:m['run'](graph,'13','draft_02'))
    check(e and len(received)==2,'refuse existing destination before sending prompt')
    # Lost responses and cancellations must survive a worker exit and a queue restart.
    posts=[]
    def disconnected(route,data=None,raw=False):
        if route=='prompt':
            posts.append('sent')
            raise TimeoutError('connection lost')
        raise AssertionError(route)
    def lost(stage,task):
        d=root/(m['out'].name+'_'+stage);d.mkdir()
        saved={k:m[k] for k in ('out','cfg','api')}
        try:
            m.update(out=d,cfg=task,api=disconnected)
            m['run'](graph,'13','draft_01')
        finally:m.update(saved)
    m['child10']=lost
    error,st=run('lost')
    marker=st.get('uncertain22',{})
    token=marker.get('token','')
    check(error and len(token)==32 and len(posts)==1,'lost POST writes a pending confirmation')
    error,_=run('wait','lost')
    check(error and len(posts)==1,'normal resume cannot duplicate an unconfirmed submission')
    error,_=run('wrong','lost',confirmed22='incorrect')
    check(error and len(posts)==1,'other attempt consent cannot authorize a retry')
    error,again=run('retry','lost',confirmed22=token)
    check(error and len(posts)==2 and again.get('uncertain22',{}).get('token') not in (token,None),'explicit retry is single-use and a new disconnect needs confirmation')
    m['child10']=child
    error,st=run('confirmed','lost',confirmed22=token)
    check(not error and st.get('selected_seed')==0,'confirmed retry completes normally')
    # The whole process tree exited before the parent could update its record.
    abrupt=root/'abrupt';abrupt.mkdir()
    write(abrupt/'progress.json',dict(runs=[],jobKey22=st['jobKey22']))
    worker=root/'abrupt_draft0';worker.mkdir()
    write(worker/'inflight22.json',marker)
    error,_=run('noResubmit','abrupt')
    check(error and not events,'worker receipt alone blocks a second submission')
    write(worker/'inflight22.json',{})
    error,_=run('damagedWorker','abrupt',confirmed22=token)
    check(error and not events,'unreadable worker receipt blocks automatic retry')
    write(worker/'inflight22.json',marker)
    png(worker/'draft_01.png',(160,90))
    stamp=m['digest16'](worker/'draft_01.png')
    write(worker/'done20.json',dict(folder=str(worker),files=[stamp],key=m['identity20'](data)))
    error,_=run('abruptRecovered','abrupt',confirmed22=token)
    check(not error and read(root/'abruptRecovered_draft0/job.json')['prefix20']['files']==[stamp],
        'after confirmation the verified prefix is recovered from the worker')
    png(worker/'draft_01.png',(160,90),55)
    error,_=run('wrongPrefix','abrupt',confirmed22=token)
    check(error and not events,'changed worker image rejected before resuming')
    guard=m['runtime20']['local_socket22']
    check(guard('socket.connect',(None,('127.0.0.1',8188))) is None,'loopback service permitted')
    check(failure(lambda:guard('socket.getaddrinfo',('test.invalid',443))),'external DNS refused')
    check(failure(lambda:guard('socket.connect',(None,('192.0.2.4',443)))),'external address refused')
    check(failure(lambda:guard('socket.sendto',(None,('2001:db8::1',123)))),'external IPv6 refused')
    m.update(out=target,cfg=dict(data,mode='draft',parent10='parent'))
    def ticket(route,data=None,raw=False):
        if route=='prompt':return {'prompt_id':'id-845'}
        if route.startswith('history/'):raise RuntimeError('history unavailable')
        raise AssertionError(route)
    m['api']=ticket
    error=failure(lambda:m['run'](graph,'13','draft_03'))
    path=target/'inflight22.json'
    check(error and path.exists() and read(path).get('pid')=='id-845','returned prompt ID remains available to check history')
    path.unlink(missing_ok=True);m.update(api=api)
    m['run'](graph,'13','draft_04')
    check(not path.exists(),'confirmed file clears only its own receipt')
    def rejected(route,data=None,raw=False):
        if route=='prompt':return {'prompt_id':'id-846'}
        return {'id-846':{'outputs':{},'status':{'messages':[['execution_error',{'exception_message':'CUDA out of memory'}]]}}}
    m.update(api=rejected)
    error=failure(lambda:m['run'](graph,'13','draft_05'))
    check('out of memory' in error and not path.exists(),'known server failure permits ordinary recovery')
    m.update(api=api,cfg=dict(data,mode='final',parent10='parent',width=2560,height=1440))
    error=failure(lambda:m['run'](graph,'13','final'))
    check(error and not (target/'final.png').exists(),'wrong-size post result cannot be published as a finished file')
    # Restart the actual queue controller in isolated interpreters. Only the
    # server responses and judge model are synthetic. No port is opened.
    import shutil,subprocess
    bundled=root/'resources';bundled.mkdir()
    for script in ('local10','runtime20','stability22','score13','zones15','portrait14'):
        shutil.copyfile(here/(script+'.py'),bundled/('local7.py' if script=='local10' else script+'.py'))
    runner=bundled/'runner.py'
    runner.write_text(r"""
import runpy,sys,json,os
from pathlib import Path
def offline(event,args):
    if event in ('socket.connect','socket.getaddrinfo'):raise AssertionError('offline only')
sys.addaudithook(offline)
home=Path(__file__).parent
m=runpy.run_path(str(home/'local7.py'))['flow10'].__globals__
m['__file__']=__file__
cfg=m['cfg']
if cfg['mode']=='auto':
    m['flow10']()
else:
    def mock(route,data=None,raw=False):
        if route=='prompt':
            with (home/'calls.txt').open('a',encoding='ascii') as f:f.write('post\n')
            if os.environ['FIXTURE22']=='lost':raise TimeoutError('no response')
            return dict(prompt_id='id22')
        if route=='history/id22':return {'id22':{'outputs':{'13':{'images':[{'filename':'demo.png'}]}}}}
        if route.startswith('view?'):return Path(cfg['reference']).read_bytes()
        raise AssertionError(route)
    m['api']=mock
    for i in range(cfg['count']):
        m['run']({'13':{'class_type':'SaveImage','inputs':{}}},'13','draft_%02d'%(i+1))
""",encoding='utf8')
    def start(name,fixture='ok',prev=None,confirm=None):
        out=root/name;out.mkdir()
        task=dict(data,autoFinish=False)
        if prev:task['resume10']=str(prev)
        if confirm:task['confirmed22']=confirm
        write(out/'job.json',task)
        (out/'judge10.py').write_text("""import sys,json
from pathlib import Path
p=Path(sys.argv[1]);cfg=json.loads(p.read_text(encoding='utf8'))
rows=[dict(file=f,rows=[[n,'ok']]*6) for f,n in zip(cfg['files'],(7,9))]
(p.parent/'scores.json').write_text(json.dumps(rows),encoding='utf8')
""",encoding='utf8')
        result=subprocess.run([sys.executable,'-I','-B','-X','utf8',str(runner),str(out/'job.json')],
           cwd=out,env=dict(os.environ,HUIJING_BASE20=str(root),HUIJING_CODE20=str(root),FIXTURE22=fixture),
           capture_output=True,encoding='utf8',errors='replace',timeout=35)
        if not (out/'progress.json').is_file():raise RuntimeError(result.stderr[-800:])
        return result.returncode,read(out/'progress.json'),len((bundled/'calls.txt').read_text().splitlines())
    rc,waiting,n=start('processA','lost')
    check(rc and n==1 and 'uncertain22' in waiting,'real child failure produces durable confirmation state')
    rc,pending,n=start('processB',prev=root/'processA')
    check(rc and n==1 and 'selected' not in pending,'a new interpreter still blocks duplicate submission')
    rc,ok,n=start('processC',prev=root/'processA',confirm=waiting['uncertain22']['token'])
    check(not rc and n==3 and ok['stage']=='完成' and ok['selected_seed']==0,'explicit confirmation survives process boundary and starts exactly two new renders')
    check(not (root/'processC_draft0/inflight22.json').exists() and read(root/'processC_draft0/job.json').get('confirmed22') is None,'confirmation is not propagated into worker snapshots')
if failures:raise AssertionError(failures)
