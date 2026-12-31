"""Offline contract tests. This file never starts ComfyUI or connects to a port."""
from pathlib import Path
import sys,tempfile,runpy,json,copy
root=Path(__file__).resolve().parent
sys.argv=[sys.argv[0],str(root/'offline_draft.json')]
d=runpy.run_path(str(root/'local10.py'))
m=d['main'].__globals__
sent=[];checks=[]
def check(x,title):
 if not x:raise AssertionError(title)
 checks.append('PASS '+title)
def fake(route,data=None,raw=False):
 if route.startswith('object_info/'):
  t=route.split('/')[1]
  inputs={k:[[v]] for k,v in [('ckpt_name','waiIllustriousSDXL_v170.safetensors'),('control_net_name','controlnet-canny-sdxl-1.0-fp16.safetensors'),('model_name','4x-UltraSharp.pth'),('unet_name','krea2_turbo_fp8_scaled.safetensors'),('clip_name','qwen3vl_4b_fp8_scaled.safetensors'),('vae_name','qwen_image_vae.safetensors')]}
  if 'control_net_name' in inputs:inputs['control_net_name'][0].append('controlnet-openpose-sdxl-fp16.safetensors')
  return {t:{'input':{'required':inputs}}}
 if route=='prompt':
  g=copy.deepcopy(data['prompt']);sent.append(g)
  assert all(v[0] in g for n in g.values() for v in n['inputs'].values() if type(v)==list)
  return {'prompt_id':str(len(sent))}
 if route.startswith('history/'):
  return {'%d'%len(sent):{'outputs':{k:{'images':[{'filename':'example.png','type':'output','subfolder':''}]} for k,v in sent[-1].items() if v['class_type']=='SaveImage'}}}
 if route.startswith('view?'):return (root/'demo7.png').read_bytes()
 raise AssertionError(route)
m.update(connect=lambda:None,api=fake,upload=lambda f:'demo7.png',log=lambda s:None)
def cfg(mode):return json.loads((root/('offline_'+mode+'.json')).read_text(encoding='utf-8-sig'))
def fresh():
 # Each user action has its own task directory, just like the Windows application.
 if (m['out']/'stop').exists():return
 m['out']=Path(tempfile.mkdtemp(dir=path))
def go(mode):
 fresh()
 sent.clear();m['cfg']=cfg(mode);m['main']()
with tempfile.TemporaryDirectory() as path:
 m['out']=Path(path)
 go('check');check(not sent,'preflight no submission')
 go('draft');check([x['11']['inputs']['seed'] for x in sent]==[31415,31416],'two seeds')
 check(all('9' not in x and '7' not in x for x in sent),'bypass canny')
 check(all(x['11']['inputs']['positive']==['3',0] for x in sent),'direct conditioning')
 check((m['out']/'draft_02.png').is_file(),'history to file')
 fresh();m['cfg']=cfg('check');m['cfg']['mode']='draft';sent.clear();m['main']()
 check(sent[0]['9']['inputs']['strength']==0.45 and sent[0]['5']['inputs']['image']=='demo7.png','canny')
 go('final');check(len(sent)==2,'two stages')
 check(sent[0]['4']['inputs']['width']==2560 and sent[0]['4']['inputs']['height']==1440,'aspect')
 check(sent[1]['9']['inputs']['denoise']==.23,'denoise')
 check(sent[1]['10']['class_type']=='VAEDecodeTiled','tiled')
 check(not any(v['class_type']=='LoraLoader' for v in sent[1].values()),'no second lora')
 go('up');check(len(sent)==1 and '4x-UltraSharp' in str(sent),'up only')
 go('resume');check(len(sent)==1 and 'krea2_turbo' in str(sent),'resume only')
 m['cfg']=cfg('draft');m['cfg']['graph']['1']['inputs']['ckpt_name']='missing';sent.clear()
 try:m['main']();raise AssertionError()
 except RuntimeError as e:check('missing' in str(e) and not sent,'missing model')
 (m['out']/'stop').touch()
 try:go('draft');raise AssertionError()
 except RuntimeError:check(not sent,'cancel before queue')
 events=[]
 m['log']=events.append
 watcher=m['watch'];watcher.pid='mine';watcher.sampling='11'
 def step(pid,node,n,total):
  watcher.accept({'type':'progress','data':dict(prompt_id=pid,node=node,value=n,max=total)})
 step('other','11',3,30);step('mine','9',1,10);step('mine','11',88,20)
 check(not events,'ignore other jobs and invalid values')
 step('mine',11,4,30);check(events==['STEP 4 30'],'sample event')
 (m['out']/'stop').unlink()
 attempts=[]
 def flaky(route,data=None,raw=False):
  if route.startswith('history/'):
   attempts.append(route)
   if len(attempts)==1:raise TimeoutError()
  return fake(route,data,raw)
 m['api']=flaky
 go('up');check(len(sent)==1 and len(attempts)==2,'retry read only')
 attempts.clear()
 def unknown(route,data=None,raw=False):
  if route=='prompt':
   attempts.append(route);raise TimeoutError()
  return fake(route,data,raw)
 m['api']=unknown
 try:go('draft');raise AssertionError()
 except RuntimeError:check(len(attempts)==1,'no duplicate POST')
 def invalid(route,data=None,raw=False):
  if route.startswith('view?'):return b'error'
  return fake(route,data,raw)
 m['api']=invalid
 try:go('up');raise AssertionError()
 except RuntimeError:check(not (m['out']/'up.part').exists(),'reject invalid output')
 m['api']=fake
 m['cfg']=cfg('draft');m['cfg']['graph']['1']['inputs']['ckpt_name']='WAIILLUSTRIOUSSDXL_V170.SAFETENSORS'
 fresh();sent.clear();m['main']();check(sent[0]['1']['inputs']['ckpt_name']=='waiIllustriousSDXL_v170.safetensors','match server model casing')


 m['posefiles']=lambda:None
 m['posemap']=lambda *args:1
 m['upload']=lambda f:Path(f).name
 for mode in ['pose','both']:
  fresh();sent.clear();m['cfg']=cfg('check');m['cfg'].update(mode='draft',pose83=mode,source='original.png')
  m['main']();g=sent[0]
  check(g['11']['inputs']['positive']==(['22',0] if mode=='both' else ['9',0]),mode+' conditioning')
  check(g['20' if mode=='both' else '5']['inputs']['image']=='pose.png',mode+' skeleton upload')
  check(('7' in g)==(mode=='both'),mode+' canny routing')
  check(g['21' if mode=='both' else '8']['inputs']['control_net_name'].startswith('controlnet-openpose'),mode+' control model')
  if mode=='both':check(g['5']['inputs']['image']=='original.png' and g['22']['inputs']['negative']==['9',1],'combined source')
 sent.clear();m['cfg']['mode']='skeleton'
 m['connect']=lambda:(_ for _ in ()).throw(AssertionError())
 m['main']();check(not sent,'preview stays offline')
 m['connect']=lambda:None
 m['cfg']['mode']='draft'
 m['posefiles']=lambda:(_ for _ in ()).throw(RuntimeError('missing'))
 try:m['main']();raise AssertionError()
 except RuntimeError:check(not sent,'missing pose stops before submission')
print('\n'.join(checks))




