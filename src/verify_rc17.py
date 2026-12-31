"""Offline graph, mask, adapter and ONNXRuntime checks. No downloaded assets."""
from pathlib import Path
import sys,copy,runpy,struct,json,tempfile
def offline(event,args):
    if event in ('socket.connect','socket.getaddrinfo','os.system','subprocess.Popen'):
        raise PermissionError('offline test only')
sys.addaudithook(offline)
import numpy as np
from PIL import Image

here=Path(__file__).resolve().parent
wd=runpy.run_path(str(here/'wd17.py'))
z=runpy.run_path(str(here/'zones15.py'))
def ok(v,name):
    if not v:raise AssertionError(name)
    print('PASS',name)
def reject(fn,label):
    try:fn()
    except (ValueError,RuntimeError):ok(True,label);return
    raise AssertionError(label)
def var(n):
    return bytes([(n&127)|128])+var(n>>7) if n>127 else bytes([n])
def proto(*fields):
    buf=b''
    for k,v in fields:
        if isinstance(v,str):v=v.encode()
        if isinstance(v,bytes):buf+=var(k*8+2)+var(len(v))+v
        else:buf+=var(k*8)+var(v)
    return buf
def tensor(name,dims):
    shape=proto(*[(1,proto((1,d))) for d in dims])
    return proto((1,name),(2,proto((1,proto((1,1),(2,shape))))))
def fixture(folder):
    # Tiny constant ONNX output exercises the real session and tag filter, not image quality.
    c=proto((1,1),(1,5),(2,1),(8,'output'),(9,struct.pack('<5f',.99,.91,.83,.998,.2)))
    graph=proto((2,'fixture'),(5,c),(11,tensor('image',[1,32,32,3])),(12,tensor('output',[1,5])))
    model=folder/'model.onnx'
    model.write_bytes(proto((1,8),(7,graph),(8,proto((2,13)))))
    table=folder/'selected_tags.csv'
    table.write_text('tag_id,name,category\n0,safe,9\n1,sky,0\n2,open_eyes,0\n3,character,4\n4,outdoors,0\n',encoding='utf8')
    im=folder/'test.png'
    Image.new('RGBA',(64,32),(90,40,20,255)).save(im)
    return dict(image=str(im),csv=str(table),model=str(model),percent=35)

def sample():
    def node(t,**kw):return dict(class_type=t,inputs=kw)
    g={'1':node('CheckpointLoaderSimple',ckpt_name='test.safetensors'),
       '2':node('LoraLoader',strength_model=.9,model=['1',0],clip=['1',1]),
       '3':node('CLIPTextEncode',clip=['2',1],text='one hand, close-up'),
       '4':node('CLIPTextEncode',clip=['2',1],text='blur'),
       '8':node('ControlNetLoader'),'9':node('ControlNetApplyAdvanced',positive=['3',0],negative=['4',0]),
       '11':node('KSampler',model=['2',0],positive=['9',0],negative=['9',1],sampler_name='dpmpp_2m',scheduler='karras',cfg=4,steps=30),
       '12':node('VAEDecode',vae=['1',2]),'13':node('SaveImage',images=['12',0])}
    return dict(graph=g,mode='draft',width=768,height=432,seed=456,external=True,zones15=True,canny=True,
        hand15=[335,709,517,1000],regions17=dict(hand='one relaxed hand',face='open eyes',background='night sky'),
        portrait14=dict(hands=1,contact='touch',side='left',marks=dict(x=504,y=484,chin=887,span=240)))

with tempfile.TemporaryDirectory() as temp:
    folder=Path(temp)
    job=fixture(folder)
    ary=wd['inputs17'](job['image'],32)
    ok(ary.shape==(1,32,32,3) and ary.dtype==np.float32 and list(ary[0,16,16])==[20,40,90],'BGR NHWC input')
    ok(np.all(ary[0,0]==255),'white pad')
    res=wd['run17'](job)
    ok([x['tag'] for x in res]==['sky','open_eyes'],'ONNXRuntime fixture excludes rating, identity and low values')
    ok(wd['run17'](dict(job,percent=95))==[],'threshold without guessed labels')
    reject(lambda:wd['score17']([[.89]],[],.38),'count mismatch')
    reject(lambda:wd['score17']([[float('nan')]],[(1,0)],.38),'invalid scores')
    reject(lambda:wd['score17']([[.55]],[(1,0)],0),'threshold bounds')
    ok(wd['trusted']('https://huggingface.co/a') and wd['trusted']('https://cas-bridge.xethub.hf.co/ok'),'official hosts')
    ok(not any(wd['trusted'](x) for x in ('http://huggingface.co','https://hf.co.example.org','https://example.net','file:///local')),'reject unexpected hosts')
    fake=wd['install17'].__globals__
    def wrong(path,limit):
        path.write_bytes((folder/path.name).read_bytes());return 'wrong'
    fake['fetch17']=wrong
    reject(lambda:wd['install17'](folder/'cache'),'offline simulated download rejects wrong hash')
    ok(not list((folder/'cache').iterdir()),'bad download not published')
    cfg=sample()
    src=Image.new('RGB',(768,432))
    masks=z['build'](cfg,folder,src)
    g=z['graph'](copy.deepcopy(cfg['graph']),cfg)
    ok(g['9']['inputs']['positive']==['74',0] and g['9']['inputs']['negative']==['4',0],'regional chain before ControlNet')
    ok(g['64']['inputs']['conditioning_1']==['3',0] and g['74']['inputs']['conditioning_1']==['69',0],'base prompt preserved')
    ok(all(g[str(k)]['inputs']['clip']==['2',1] for k in (62,67,72)),'regional prompts retain LoRA clip')
    ok(all(g[str(k)]['inputs']['text']==text for k,text in [(62,'open eyes'),(67,'one relaxed hand'),(72,'night sky')]),'distinct region texts')
    ok(g['3']==cfg['graph']['3'] and g['4']==cfg['graph']['4'],'unchanged global prompts')
    def upload(path):
        assert path.is_file()
        with Image.open(path) as im:assert im.size==src.size
        return 'local/'+path.name
    z['attach'](g,masks,upload)
    ok(all(g[str(i)]['inputs']['image'].startswith('local/region_') for i in [60,65,70]),'three real masks attached')
    def mask(name):
        with Image.open(masks/('region_'+name+'.png')) as pic:return np.asarray(pic)
    ok(mask('hand')[345,321]>220 and mask('face')[345,321]<5,'hand and jaw separated')
    ok(mask('face')[210,380]>220 and mask('background')[210,380]<10,'face and scenery separated')
    kept=dict(cfg,keep16=[[381,741,470,741,470,861,381,861]])
    z['build'](kept,folder,src)
    ok(mask('hand')[345,321]==0,'protected pixels excluded')
    ok(z['graph'](copy.deepcopy(cfg['graph']),kept)['13']['inputs']['images']==['57',0],'preserve final composite')
    ok('60' not in z['graph'](copy.deepcopy(cfg['graph']),dict(cfg,regions17={})),'RC16 empty region behavior')
    reject(lambda:list(z['prompts17'](dict(cfg,hand15=None))),'missing hand')
    reject(lambda:list(z['prompts17'](dict(cfg,regions17=dict(unknown='x')))),'bad prompt zones')
    reject(lambda:list(z['prompts17'](dict(cfg,regions17=dict(face='x'*601)))),'prompt too long')
    def repair(kind,**kw):
        task=dict(cfg,repair15=dict(action=kind,reference=False,count=3));task.update(kw)
        return z['impact17'](task,src.size)
    for kind,model in [('hand17','hand_yolov8s.pt'),('face17','face_yolov8m.pt')]:
        g=repair(kind)
        ok(g['6']['inputs']['model_name']=='bbox/'+model,kind+' detector')
        ok(g['11']['class_type']=='FaceDetailer' and g['11']['inputs']['model']==['2',0] and g['11']['inputs']['positive']==['3',0],kind+' LoRA chain')
        ok(g['13']['inputs']['images']==['11',0] and g['11']['inputs']['seed']==456,kind+' output + seed')
        ok(g['11']['inputs']['noise_mask'] and 0<g['11']['inputs']['denoise']<.4,kind+' masked low denoise')
    reject(lambda:repair('face17',turbo4=True),'KREA2 not routed to Impact')
    reject(lambda:repair('hand17',external=False),'no autostart for Impact')
    reject(lambda:repair('hand17',repair15=dict(action='hand17',count=1,protect=[])),'do not ignore protection')
    jobfile=folder/'job.json';jobfile.write_text(json.dumps(cfg),encoding='utf8')
    old=sys.argv;sys.argv=['local',str(jobfile)]
    local=runpy.run_path(str(here/'local10.py'))['main'].__globals__
    sys.argv=old
    model='RealESRGAN_x4plus_anime_6B.pth'
    ok(local['up']('x')['2']['inputs']['model_name']=='4x-UltraSharp.pth','legacy scaler')
    local['cfg']['upscale17']=model
    ok(local['up']('x')['2']['inputs']['model_name']==model,'anime scaler')
    reject(lambda:local['upscale17']({'upscale17':'not-a-model'}),'unknown model')
    batch=local['draft_record10'](local['cfg'],123,folder)
    ok(batch['regions17']==cfg['regions17'] and batch['upscale17']==model,'retry preserved regions and scaler')
    local['api']=lambda route:{}
    reject(lambda:local['preflight']([repair('face17')]),'missing node rejected')
    local['api']=lambda route:{'FaceDetailer':{'input':{'required':{'new_input':['INT']}}}}
    reject(lambda:local['preflight']([{'11':g['11']}]),'plugin upgrade detection')
    jobs=folder/'jobs';stage=jobs/'trial';stage.mkdir(parents=True)
    Image.new('RGB',(192,128)).save(stage/'repair_02.png')
    (stage/'job.json').write_text(json.dumps(dict(cfg,mode='repair15',source='orig.png',repair15=dict(action='hand17'))),encoding='utf8')
    local['cfg']={'library':str(jobs)}
    local['catalog10']()
    record=json.loads((folder/'index.jsonl').read_text(encoding='utf8'))
    ok(record['stage']=='细修' and record['seed']=='457','repair in gallery, seed increments')
    ok('Impact' in record['extensions17'] and record['origin']=='orig.png','repair origin and mode')
    # Exercise public entry points using an in-memory transport, never a live server.
    from types import SimpleNamespace
    logs=[];submissions=[]
    def record(graph,key,tag):
        submissions.append((tag,copy.deepcopy(graph)))
        return folder/'test.png' if not tag.startswith('draft') else None
    local.update(watch=SimpleNamespace(start=lambda:None),connect=lambda:None,log=logs.append,
        cfg=dict(cfg,source='test',count=1),out=folder,preflight=lambda graphs:None,
        source84=lambda _:Image.new('RGB',(768,432)),upload=upload,run=record)
    local['main']()
    ok(len(submissions)==1 and submissions[0][1]['65']['inputs']['image']=='local/region_hand.png','regional graph reaches submission')
    submissions.clear()
    local.update(cfg=dict(cfg,mode='repair15',source=str(folder/'test.png'),repair15=dict(action='hand17',reference=False,count=3)),
        source84=lambda _:Image.new('RGB',(256,128)),upload=lambda f:f.name)
    def result(graph,key,tag):
        submissions.append((tag,copy.deepcopy(graph)))
        p=folder/(tag+'.png');Image.new('RGB',(256,128)).save(p);return p
    local['run']=result
    local['main']()
    ok([obj['11']['inputs']['seed'] for tag,obj in submissions]==[456,457,458],'Impact multiple actual seeds via main')
    ok(all(obj['5']['inputs']['image']=='before.png' for tag,obj in submissions),'each repair starts from the original')
    ok(sum('没有像素变化' in line for line in logs)==3,'detect unchanged result')
    local['cfg']['external']=False
    reject(local['main'],'block unapproved auto boot before connect')
    if '--schema' in sys.argv:
        # Parse installed node signatures without importing ComfyUI or executing custom nodes.
        import ast
        root=Path(sys.argv[sys.argv.index('--schema')+1])
        plugins=root/'custom_nodes'
        pack=plugins/'ComfyUI-Impact-Pack'/'modules'/'impact'/'impact_pack.py'
        provider=next(x for x in (plugins/'ComfyUI-Impact-Subpack').rglob('*.py') if 'class UltralyticsDetectorProvider' in x.read_text('utf-8-sig'))
        def required(file,name):
            tree=ast.parse(file.read_text('utf-8-sig'))
            cls=next(obj for obj in tree.body if isinstance(obj,ast.ClassDef) and obj.name==name)
            fn=next(obj for obj in cls.body if isinstance(obj,ast.FunctionDef) and obj.name=='INPUT_TYPES')
            types=next(obj.value for obj in ast.walk(fn) if isinstance(obj,ast.Return))
            req=next(v for k,v in zip(types.keys,types.values) if k.value=='required')
            return set(k.value for k in req.keys)
        full=z['graph'](copy.deepcopy(cfg['graph']),cfg)
        for file,req in [(pack,g['11']),(provider,g['6']),(root/'nodes.py',full['63']),(root/'nodes.py',full['64'])]:
            name=req['class_type']
            fields=required(file,name)
            ok(fields==set(req['inputs']),'local signature '+name+' '+str(len(fields)))
        for file in ('ultralytics/bbox/face_yolov8m.pt','ultralytics/bbox/hand_yolov8s.pt','upscale_models/'+model):
            ok((root/'models'/file).is_file(),'installed file '+file)
    if '--local' in sys.argv:
        file=Path(sys.argv[sys.argv.index('--local')+1])
        from PIL import ImageOps
        with Image.open(file) as src:
            real=ImageOps.exif_transpose(src).convert('RGB')
        cfg.update(width=1536,height=864)
        z['build'](cfg,folder,real)
        ok(all(mask(t).shape==(864,1536) and mask(t).max()>0 for t in cfg['regions17']),'local reference 1536 x 864')

