"""Simulate the model and alpha paths, including mixed styles, without loading any weights."""
from pathlib import Path
from PIL import Image
import numpy as np
import runpy,copy,json
s=runpy.run_path(str(Path(__file__).resolve().with_name('style35.py')))
def check(condition,name):
    assert condition,name
    print('PASS',name)
def refuses(plan,name):
    try:s['validate'](plan)
    except ValueError:check(True,name);return
    raise AssertionError(name)

def plan(style=6,extra=2):
    return dict(style=style,face=False,hands=False,background=False,only=False,boxes=[[extra,5000,0,10000,10000]],
                layers={str(extra):dict(detail='paint',noise=39)},
                tune36={'recipe':1,'brushes':[i for i in [style,extra] if i in (2,6)]})
graph={'4':dict(inputs={}), '9':dict(inputs={'model':['1',0],'seed':777,'latent_image':['8',0]}),
       '10':dict(inputs={}), '11':dict(inputs={})}
before=copy.deepcopy(graph)
def render(p):return s['extend'](graph,p,{k:'image.png' for k in p['layers']})
p=plan()
g=render(p)
check(g['9']['inputs']['model']==['66',0] and g['41']['inputs']['model']==['62',0],'independent main and local style branches')
check(g['62']['inputs']['model']==g['66']['inputs']['model']==['1',0],'each style starts with base UNet')
check(g['62']['class_type']=='LoraLoaderModelOnly' and g['66']['class_type']=='LoraLoaderModelOnly','model-only adapter')
check(g['62']['inputs']['lora_name']=='krea2_darkbrush.safetensors' and g['66']['inputs']['lora_name']=='krea2_softwatercolor.safetensors','allowlisted filenames')
check(graph==before,'source graph untouched')
check(render(plan(3,6))['9']['inputs']['model']==['1',0],'style does not leak into CG')
check(render(plan(6,1))['41']['inputs']['model']==['1',0],'main watercolor does not leak into cel')
p['tune36']['brushes']=[]
check('62' not in render(p) and '66' not in render(p),'explicit opt out')
for key,t in [('arbitrary path',['x.safetensors']),('duplicate adapter',[2,2]),('unused adapter',[5]),('wrong type',[True])]:
    refuses(dict(p,tune36=dict(recipe=1,brushes=t)),key)
refuses(dict(plan(1,2),tune36=dict(recipe=1,brushes=[6])),'disabled branch')
refuses(dict(p,tune36=dict(recipe=1,brushes=[],file='other')),'no job-provided path')
refuses(dict(p,tune36=dict(recipe=0,brushes=[])),'version gate')
size=(300,200)
first=plan(0,3)
a,l=s['masks'](size,first,{})
check(a.getpixel((10,100)) in (76,77) and a.getpixel((260,100))==255,'fidelity primary with CG region')
check(0<l['3'].getpixel((150,100))<255,'transition compositing')
a,l=s['masks'](size,plan(3,0),{})
check(a.getpixel((10,100))==255 and a.getpixel((260,100)) in (76,77),'fidelity local only')
del first['tune36']
a,l=s['masks'](size,first,{})
check(a.getextrema()==(255,255) and '62' not in render(first),'old tasks keep old settings')
p=plan()
p['face']=True
test=dict(face=[[.10,.10,.40,.50,.88]])
a,l=s['masks'](size,p,test)
legacy=copy.deepcopy(p)
del legacy['tune36']
prior,_=s['masks'](size,legacy,test)
check(not np.any(np.asarray(a)[np.asarray(prior)==0]),'no lost face locks')
check(np.count_nonzero(np.asarray(a)<np.asarray(prior))>0,'softer transition outside face')
p['boxes'].append([-2,6000,100,6600,9500])
a,l=s['masks'](size,p,test)
check(not a.getpixel((190,80)),'manual lock inside alternate layer')
check(s['validate'](json.loads(json.dumps(p)))==p,'queue round trip')
refuses(dict(p,tune36=dict(recipe=1,brushes=[],ornaments='true')),'strict ornament switch')
grid=np.full((720,1280,3),200,dtype=np.uint8)
grid[314:390:7,575:651:7,:]=0
for i in range(314,390,7):
    for j in range(575,651,7):grid[i:i+3,j:j+3]=0
patch=Image.fromarray(grid)
auto=dict(p,boxes=[],only=False)
auto['tune36']=dict(recipe=1,brushes=[],ornaments=True)
auto['layers']={}
guard=s['ornament_guard36'](patch,auto)
check(guard is not None and guard.getpixel((610,350))==0,'compact corner group protected')
check(guard.getpixel((322,430))==255,'flat surfaces available')
check(np.any((np.asarray(guard)>0)&(np.asarray(guard)<255)),'soft outer boundary')
check(s['ornament_guard36'](patch,dict(auto,only=True)) is None,'manual-only bypass')
manual=dict(auto,boxes=[[-1,4200,3900,5600,6000]])
check(s['ornament_guard36'](patch,manual).getpixel((610,350))==255,'explicit inclusion takes priority over suggested locks')
check(s['ornament_guard36'](patch,auto,[[.39,.31,.61,.64,.9]]) is None,'face features cannot be ornamental peaks')
check(s['ornament_guard36'](Image.new('RGB',(256,256)),auto) is None,'no change on a featureless input')
check(s['ornament_guard36'](Image.new('RGB',(80,80)),auto) is None,'small images bypass')

