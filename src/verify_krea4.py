"""After --test6 and --testK. Mock ComfyUI routes, exercise native generation branches and model checks."""
from pathlib import Path
import tempfile,json,sys,runpy,copy
root=Path(__file__).resolve().parent
sys.argv=['local10.py',str(root/'offline_k0_draft.json')]
m=runpy.run_path(str(root/'local10.py'))['main'].__globals__
def check(x,msg):
 assert x,msg
 print('PASS',msg)
def schema(name):
 types={
 'Krea2OstrisEditModelPatch':'model kv_cache',
 'TextEncodeKrea2OstrisEdit':'clip prompt vae image1',
 'FluxKontextMultiReferenceLatentMethod':'conditioning reference_latents_method',
 'Krea2EditModelPatch':'model source_latent source_image target_latent vae fit_mode ref_boost ref_position',
 'Krea2EditGroundedEncode':'clip image prompt grounding_px system_prompt'}
 req={k:['ANY'] for k in types.get(name,'').split()}
 for k,opts in dict(unet_name=['krea2_turbo_fp8_scaled.safetensors'],clip_name=['qwen3vl_4b_fp8_scaled.safetensors'],type=['krea2'],vae_name=['qwen_image_vae.safetensors'],lora_name=['krea2_furina.safetensors','krea2/krea2_turbo_openpose_controlnet.safetensors','krea2_general_edit_v2_r128.safetensors']).items():
  if k in modelfields.get(name,[]):req[k]=[opts]
 if name==missing:return {}
 return {name:dict(input=dict(required=req))}
modelfields={'CLIPLoader':['clip_name','type'],'VAELoader':['vae_name'],'UNETLoader':['unet_name'],'LoraLoaderModelOnly':['lora_name']}
def api(route):
 assert route.startswith("object_info/")
 return schema(route.split('/')[-1])
def verify(g,key,tag):
 assert key=='13'
 for node in g.values():
  for v in node['inputs'].values():
   if isinstance(v,list):assert v[0] in g
 submitted.append(copy.deepcopy(g))
with tempfile.TemporaryDirectory() as tmp:
 m.update(connect=lambda:None,posefiles=lambda:None,posemap=lambda *a:1,upload=lambda p:Path(p).name,run=verify,api=api,log=lambda s:None,out=Path(tmp))
 for control in [0,4,9]:
  cfg=json.loads((root/f'offline_k{control}_draft.json').read_text(encoding='utf-8-sig'))
  role=root/f'krole{control}.json'
  if role.exists():cfg['graph']=json.loads(role.read_text(encoding='utf-8-sig'))
  cfg.update(source='reference.png',count=2)
  m.update(cfg=cfg)
  submitted=[];missing=''
  m['main']()
  g=submitted[0];k=g['11']['inputs']
  check([v['11']['inputs']['seed'] for v in submitted]==[31415,31416],'seed '+str(control))
  check(k['steps']==8 and k['cfg']==1 and k['sampler_name']=='euler' and k['scheduler']=='simple','sampling '+str(control))
  check(not any('SDXL' in str(v) or 'strength_clip' in str(v) for v in g.values()),'clean graph '+str(control))
  if control==4:check(g['5']['inputs']['image']=='pose.png' and k['positive']==['23',0],'pose route')
  if control==9:check(g['5']['inputs']['image']=='reference.png' and g['19']['inputs']['target_latent']==['10',0],'source route')
  if not control:
   check('5' not in g and k['positive']==['3',0],'native text')
   m['graph84'](g)
   check(g['10']['inputs']['vae']==['16',0],'mask vae')
  submitted.clear()
  missing={0:'CLIPLoader',4:'Krea2OstrisEditModelPatch',9:'Krea2EditGroundedEncode'}[control]
  try:m['main']();assert False
  except RuntimeError as exc:check(not submitted and missing in str(exc),'missing node '+str(control))
  missing=''
  cfg['graph']['1']['inputs']['unet_name']='missing.safetensors'
  try:m['main']();assert False
  except RuntimeError as exc:check(not submitted and 'missing.safetensors' in str(exc),'missing model '+str(control))

