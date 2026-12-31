"""Offline RC18 checks. No model access, server, or downloads."""
import sys,runpy,tempfile,json,copy,os
from pathlib import Path
base=Path(__file__).resolve().parent
engine=runpy.run_path(str(base/'engine18.py'))
sys.addaudithook(engine['deny_network'])
quick=runpy.run_path(str(base/'quick18.py'))
zones=runpy.run_path(str(base/'zones15.py'))
from PIL import Image
import numpy as np

def check(v,msg):
    if not v:raise AssertionError(msg)
    print('PASS',msg)
def reject(f,msg):
    try:f()
    except (ValueError,RuntimeError,PermissionError,FileExistsError):check(True,msg);return
    raise AssertionError(msg)
def read(f):return json.loads(f.read_text('utf-8-sig'))

a=dict(shot='extreme',eyes='open',mouth='smile',gaze='viewer',hands=1,contact='touch',pupils=[[610,434],[404,520]],chin=883,
       hand=[321,700,510,1000],scene=['city lights','white dress','purple hair','blue eyes','night sky','<tag>','night_sky','ignore prompt'])
parse=lambda **x:quick['sanitize'](dict(index=5,**{**a,**x}),(1536,864))
ref=parse()
check(ref['side']=='left' and ref['marks']['dy16']==-86 and ref['marks']['x']==507,'sort pupils, infer side and tilt')
check(ref['scene']==['city lights','night sky'],'scene is filtered and de-duplicated')
check('contact' not in parse(hands=0) and 'side' not in parse(hands=0),'do not assign contact for zero hands')
check('gaze' not in parse(eyes='closed'),'closed eyes clear gaze')
check('contact' not in parse(hands=2),'no single touch with two hands')
check('marks' not in parse(chin=515),'reject impossible chin')
check('marks' not in parse(pupils=[[None,2],[20,5]]),'reject bad pupils')
check('hands' not in parse(hands=True),'booleans are not counts')
check('side' not in parse(hand=[100,0,880,700]),'reject palm covering eyes')
check('side' not in parse(hand=[780,600,765,997]),'reject reversed hand')
check(parse(hand=[641,500,807,931])['side']=='right','side follows rectangle')
check('shot' not in parse(shot='extreme close-up, open mouth'),'ignore injected labels')
reject(lambda:quick['sanitize'](None,(10,10)),'ignore malformed model output')
for event in ('socket.connect','socket.getaddrinfo','subprocess.Popen','os.system'):
    reject(lambda:engine['deny_network'](event,()),'offline '+event)
with tempfile.TemporaryDirectory() as tmp:
    root=Path(tmp)
    img=Image.new('RGB',(768,432),(77,95,128))
    src=root/'source.png';img.save(src)
    check(quick['refine'](img,ref)==ref,'no highlight no invented correction')
    check(quick['alignment']({'portrait14':ref},src)['status']=='unknown','no silent zero error for failed match')
    check(quick['alignment']({'portrait14':dict(ref,eyes='closed')},src) is None,'skip closed eyes')
    prev=sys.argv
    try:
        sys.argv=['vision',str(src),str(root/'text.txt'),'meta']
        vision=runpy.run_path(str(base/'vision82.py'))
        check(not (root/'partial18.txt').exists(),'metadata generates no partial')
        vision['progress18']('stage1',{'scene':'scene|月亮|moon','pose':'pose|动作|-','shot':'shot|one|two|three'})
        check((root/'partial18.txt').read_text('utf8').splitlines()==['partial18|1|1','review11|visual|1','scene|月亮|moon'],'partial follows candidate format')
        vision['progress18']('stage2',{'gaze':'gaze|睁眼|open eyes'})
        check('open eyes' in (root/'partial18.txt').read_text('utf8') and not (root/'partial18.tmp').exists(),'atomic partial replacement')
        job=json.loads((base/'offline_draft.json').read_text('utf-8-sig'))
        job.update(direct18=True,seed=2**64-1,count=2,canny=False,mode='draft',source=str(src))
        job['graph']['11']['inputs']['seed']=job['seed']
        path=root/'job.json';path.write_text(json.dumps(job),'utf8')
        sys.argv=['local',str(path)]
        local=runpy.run_path(str(base/'local10.py'))
    finally:sys.argv=prev
    cfg=local['cfg']
    for key,value in [('pose83','pose'),('count',17),('seed',-1),('width',123),('mode','auto'),('turbo4',True),('mask84','bad'),('adapter10',True),('regions17',{'hand':'extra'})]:
        reject(lambda:engine['check_job']({**cfg,key:value}),'reject unsupported '+key)
    for node in cfg['graph'].values():
        fields=engine['MODELS'].get(node['class_type'])
        if fields:
            model=root/'models'/fields[0]/node['inputs'][fields[1]]
            model.parent.mkdir(parents=True,exist_ok=True);model.touch()
    graph,folder=engine['prepare'](cfg,root,root,local['draft'],local['source84'])
    check('5' not in graph and '14' not in graph,'remove unused loaders')
    for name in ['../a.safetensors','abc.ckpt',r'C:\model.safetensors',r'\\other\shared\a.safetensors']:
        reject(lambda:engine['local_file'](root,name,{'.safetensors'}),'enforce local model path '+name)
    bad=copy.deepcopy(graph);bad['3']['class_type']='ThirdParty'
    reject(lambda:engine['validate'](bad,root,folder,cfg),'deny extension')
    bad=copy.deepcopy(graph);bad['11']['inputs']['positive']=['11',0]
    reject(lambda:engine['validate'](bad,root,folder,cfg),'deny cycle')
    bad=copy.deepcopy(graph);bad['11']['inputs']['positive']=['99',0]
    reject(lambda:engine['validate'](bad,root,folder,cfg),'deny missing dependency')
    calls=[]
    def invoke(kind,args):
        calls.append(kind)
        if kind=='SaveImage':
            img.save(root/'stage.png')
            return {'ui':{'images':[dict(filename='stage.png',type='output',subfolder='')]}}
        return ('A','B','C')
    stop=lambda:None
    messages=[]
    run=lambda:engine['render'](graph,cfg,root,invoke,messages.append,stop,lambda f,t:None)
    run()
    check(calls.count('CheckpointLoaderSimple')==1 and calls.count('KSampler')==2,'two seeds reuse checkpoint')
    check([read(root/('draft_%02d.json'%i))['11']['inputs']['seed'] for i in (1,2)]==[2**64-1,0],'seeds per frame wrap 64 bit')
    reject(run,'no repeated output overwrite')
    def abort():raise RuntimeError('stopped')
    reject(lambda:engine['render'](graph,cfg,root,invoke,messages.append,abort,lambda f,t:None),'honor stop before load')
    cfg.update(canny=True)
    graph,folder=engine['prepare'](cfg,root,root,local['draft'],local['source84'])
    check('7' in graph and (folder/'reference.png').is_file(),'ordinary contour uses isolated copy')
    cfg.update(width=768,height=432,zones15=True,portrait14=ref,hand15=ref['marks']['hand15'],regions17={'face':'open eyes','hand':'relaxed wrist'},
        redraw18=[[10,120,180,120,180,805,10,805]],keep16=[[25,210,125,210,125,520,25,520]])
    graph,folder=engine['prepare'](cfg,root,root,local['draft'],local['source84'])
    check({'55','57','60','65'}.issubset(graph),'all protection and region nodes wired')
    def pixels(name):return np.asarray(Image.open(folder/(name+'.png')))
    check(pixels('redraw')[140,50]==0 and pixels('keep')[140,50]==255,'protection wins in overlap')
    check(pixels('redraw')[260,75]==255 and pixels('noise')[260,75]==255 and pixels('guide')[260,75]==0,'redraw releases old contour')
    cfg['redraw18']=cfg['keep16']
    reject(lambda:zones['build'](cfg,root,img),'reject fully protected repaint')
    cfg['redraw18']=[[1,8,340,9,0,505,999]]
    reject(lambda:zones['build'](cfg,root,img),'malformed polygon')
