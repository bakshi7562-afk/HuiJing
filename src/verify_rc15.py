"""CPU-only checks for the RC15 guides, graph, selection, policy and retry boundaries."""
from pathlib import Path
import runpy,tempfile,copy,json
from PIL import Image
import numpy as np
here=Path(__file__).resolve().parent
policy=runpy.run_path(str(here/'score13.py'))
p=policy['portrait']
z=policy['zones']
def check(ok,n):
    if not ok:raise AssertionError(n)
    print('PASS',n)
def rejected(fn,name):
    try:fn()
    except ValueError:check(True,name);return
    raise AssertionError(name)
cfg=json.loads((here/'offline_check.json').read_text(encoding='utf-8-sig'))
m=dict(x=504,y=484,chin=887,span=240)
target=dict(marks=m,side='left',hands=1,contact='touch',eyes='open')
box=[335,709,517,1000]
cfg.update(zones15=True,review15=True,width=768,height=432,reference='sample',portrait14=target,hand15=box,canny=True,role='horns',adjust14=True)
cfg['graph']['2']={'class_type':'LoraLoader','inputs':{'strength_model':.9}}
graph=cfg['graph']
check(z['good_box'](box) and not z['good_box']([True,200,500,700]),'reject boolean coordinates')
check(z['map_box'](box,16/9,768,432)==box,'uncropped coordinates')
check(z['map_box'](box,16/9,768,768)==[207,709,530,1000],'center crop remaps hand')
check(z['map_box']([0,300,100,550],16/9,768,768)==None,'cropped hand cannot be used')
for key in ('mask84','adaptive','pose83','depth10','adapter10','turbo4','edit4'):
    rejected(lambda:z['config'](dict(cfg,**{key:True})),'reject incompatible mode '+key)
for key,bad in [('x',True),('chin',505),('span',0),('y',2000)]:
    rejected(lambda:z['config'](dict(cfg,portrait14=dict(target,marks=dict(m,**{key:bad})))),'reject bad '+key)
check(z['strength'](cfg)[0]<z['strength'](dict(cfg,role='hair'))[0],'silhouette changes contour strength')
check(z['strength'](cfg)[0]>z['strength'](dict(cfg,role='hat'))[0],'wide hats leave additional space')
light=copy.deepcopy(cfg);light['graph']['2']['inputs']['strength_model']=.5
check(z['strength'](light)[0]<z['strength'](cfg)[0],'actual model strength affects contour')
g=z['graph'](copy.deepcopy(graph),cfg)
check(g['9']['inputs']['image']==['50',0] and '7' not in g and '14' not in g,'spatial guide replaces single contour')
check(g['54']['inputs']['model']==graph['11']['inputs']['model'] and g['10']['inputs']['mask']==['52',0] and g['11']['inputs']['model']==['54',0],'LoRA model wrapped and spatial latent connected')
check('50' not in graph and graph['10']['class_type']=='EmptyLatentImage','source graph untouched')
with tempfile.TemporaryDirectory() as t:
    folder=Path(t);source=Image.new('RGB',(768,432),'#786552')
    dst=z['build'](cfg,folder,source)
    levels=z['light'](dst/'canvas.png',m)
    check(len(set(levels.values()))==1 and levels['edge'] is not None,'full height exterior lighting sample')
    noise=np.array(Image.open(dst/'noise.png'))
    check(noise[380,318]<noise[210,380]<noise[0,380] and noise[0,0]<noise[210,380],'separate hand, face, hair and background denoise')
    check(Image.open(dst/'guide.png').size==source.size and (dst/'preview.png').exists(),'preview and guide dimensions')
    z['attach'](g,dst,lambda f:'local_'+f.name)
    check([g[i]['inputs']['image'] for i in ('5','50','51')]==['local_canvas.png','local_guide.png','local_noise.png'],'upload only generated inputs')
    for i,bad in enumerate([None,[620,450,830,900],[230,300,640,888],[1,1,456,950]]):
        rejected(lambda:z['build'](dict(cfg,hand15=bad),folder,source),'reject missing, wrong or unsafe hand region '+str(i))
    for mode in ('erase','fix'):
        task=dict(cfg,repair15=dict(rect=[570,284,842,1000],protect=[550,275,700,490],action=mode))
        patch,dst=z['repair'](task,folder,source)
        mask=np.array(Image.open(dst/'mask.png'))
        check(mask[:200,:538].max()==0 and mask[:,660:].max()==0 and mask[335,540]>235,'mask and protected eyes '+mode)
        if mode=='erase':
            core=np.array(Image.open(dst/'inpaint.png'))
            check(np.all(core>=mask) and np.any(core>mask) and patch['10']['inputs']['mask']==['17',0],'separate core mask avoids hard latent boundary in visible patch')
        check(patch['13']['inputs']['images']==['15',0] and patch['15']['inputs']['destination']==['5',0] and '9' not in patch,'source compositing '+mode)
    source.save(folder/'ref.png')
    refjob=dict(cfg,reference=str(folder/'ref.png'),repair15=dict(action='erase',reference=True,rect=[570,284,842,1000]))
    guided,place=z['repair'](refjob,folder,source)
    check((place/'reference.png').is_file() and guided['11']['inputs']['positive']==['21',0] and guided['19']['class_type']=='Canny','reference guided hand removal')
    rejected(lambda:z['repair'](refjob,folder,Image.new('RGB',(512,512))),'incompatible hand repair reference')
    for bad in ([0,0,1000,1000],[10,10,19,12],None):
        rejected(lambda:z['repair'](dict(cfg,repair15=dict(action='erase',rect=bad)),folder,source),'reject unsafe repair '+str(bad))
    check(z['detect'](None,folder,folder)['state']=='unavailable','optional detector absent')
normal=dict(anatomy='normal',expression='natural',left='yes',right='no',beauty=8)
row=dict(rows=[[10,'ok'] for _ in range(6)],observed14=target,seen19=cfg.get('counts19',{}),detect15=dict(state='uncertain',boxes=[]),audit15=normal)
policy['assess'](row,cfg)
check(row['eligible'],'missed detector alone does not mean zero hands')
for k,v in [('right','yes'),('left','no'),('beauty',4),('anatomy','broken'),('expression','strained'),('beauty',True)]:
    x=dict(row,audit15=dict(normal,**{k:v}));policy['assess'](x,cfg)
    check(not x['eligible'] and x['checks15'],'review rejects '+k+' '+str(v))
x=dict(row,detect15=dict(state='observed',boxes=[dict(rect=[605,400,780,990],conf=.8)]))
policy['assess'](x,cfg);check(not x['eligible'],'conflicting independent hand locations veto auto selection')
x=dict(row);x.pop('audit15');policy['assess'](x,cfg)
check(not x['eligible'],'missing review cannot bypass gates on resume')
check(z['audit'](lambda q:'{}',p['query'])['beauty'] is None,'no invented score from malformed answer')
a=copy.deepcopy(cfg);before=copy.deepcopy(a['graph'])
for i in range(4):p['retry'](a,[dict(row,observed14=dict(target,hands=2))])
check(a['boost15']==2 and a['graph']==before and z['strength'](a)[0]<=.65,'bounded retry, no base preset changes')
check(z['lighting_delta']({},{}).endswith('不足'),'unavailable lighting not invented')

# Exercise the public repair path, with only service transport mocked.
import sys
sys.argv=['local10.py',str(here/'offline_check.json')]
service=runpy.run_path(str(here/'local10.py'))['main'].__globals__
with tempfile.TemporaryDirectory() as t:
    records=[]
    job=dict(cfg,mode='repair15',repair15=dict(action='erase',count=3,rect=[570,284,842,1000]),seed=2**64-1,source='original')
    service.update(cfg=job,out=Path(t),connect=lambda:None,preflight=lambda graphs:None,upload=lambda path:path.name,
        source84=lambda path:source,run=lambda g,n,tag:records.append((tag,g['11']['inputs']['seed'],g['16']['inputs']['image'])))
    service['main']()
    check(records==[('repair_01',2**64-1,'inpaint.png'),('repair_02',0,'inpaint.png'),('repair_03',1,'inpaint.png')],'three separate repair runs with bounded consecutive seeds')
    job['repair15']['count']=5
    rejected(service['main'],'unexpected repair batch size')

