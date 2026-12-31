"""Run after --test6. Supply an original image and matching binary mask to test a local case."""
from pathlib import Path
import runpy,json,sys,tempfile,io,base64,copy
import numpy as np
from PIL import Image,ImageDraw
root=Path(__file__).resolve().parent
sources=sys.argv[1:]
sys.argv=['local10.py',str(root/'offline_check.json')]
m=runpy.run_path(str(root/'local10.py'))['main'].__globals__
def check(ok,name):
 assert ok,name
 print('PASS',name)
def encode(im):
 buf=io.BytesIO();im.save(buf,format='PNG')
 return base64.b64encode(buf.getvalue()).decode()
with tempfile.TemporaryDirectory() as tmp:
 t=Path(tmp);d=t/'draft';d.mkdir()
 if sources:
  base=m['source84'](sources[0]);mask=Image.open(sources[1]).convert('L').resize(base.size,Image.Resampling.NEAREST)
 else:
  base=Image.fromarray(np.random.default_rng(123).integers(0,255,(379,257,3),dtype='uint8'))
  mask=Image.new('L',base.size);ImageDraw.Draw(mask).ellipse((40,20,220,360),fill=255)
 base.save(t/'src.png')
 cfg=m['cfg']
 cfg.update(source=str(t/'src.png'),mask84=encode(mask),width=768,height=432,count=1,mode='draft')
 graphs=[]
 def fake(route,data=None,raw=False):
  if route.startswith('object_info/'):
   key=route.split('/')[1]
   inputs={n:[[v]] for n,v in [('ckpt_name','waiIllustriousSDXL_v170.safetensors'),('control_net_name','controlnet-canny-sdxl-1.0-fp16.safetensors'),('model_name','4x-UltraSharp.pth'),('unet_name','krea2_turbo_fp8_scaled.safetensors'),('clip_name','qwen3vl_4b_fp8_scaled.safetensors'),('vae_name','qwen_image_vae.safetensors')]}
   inputs['control_net_name'][0].append('controlnet-openpose-sdxl-fp16.safetensors')
   return {key:{'input':{'required':inputs}}}
  if route=='prompt':
   g=data['prompt'];graphs.append(copy.deepcopy(g))
   assert all(v[0] in g for n in g.values() for v in n['inputs'].values() if isinstance(v,list))
   return {'prompt_id':'mock'}
  if route.startswith('history/'):
   return {'mock':{'outputs':{k:{'images':[{'filename':'result.png'}]} for k,v in graphs[-1].items() if v['class_type']=='SaveImage'}}}
  if route.startswith('view?'):
   return base64.b64decode(encode(Image.new('RGB',(cfg['width'],cfg['height']),(239,12,225))))
  raise AssertionError(route)
 m.update(out=d,connect=lambda:None,api=fake,log=lambda s:None,upload=lambda f:Path(f).name,posefiles=lambda:None,posemap=lambda *args:1)
 old=copy.deepcopy(cfg)
 for mode in ['','pose','both']:
  if mode:
   d=t/('draft_'+mode);d.mkdir();m['out']=d
  cfg.update(old);cfg.update(pose83=mode,canny=bool(mode))
  m['main']();g=graphs[-1]
  check(g['10']['class_type']=='VAEEncodeForInpaint' and g['11']['inputs']['latent_image']==['10',0],'inpaint '+mode)
  check(g['31']['inputs']['image']=='cut.png' and g['32']['inputs']['channel']=='red','mask '+mode)
  check(g['11']['inputs']['positive'][0]==({'':'3','pose':'9','both':'22'}[mode]),'route '+mode)
 def compare(path):
  with Image.open(path) as f:
   got=np.array(f)
   bg=np.array(base.resize(f.size,Image.Resampling.LANCZOS))
   outside=np.array(mask.resize(f.size,Image.Resampling.NEAREST))==0
   check(np.array_equal(got[outside],bg[outside]),path.name+' background '+str(outside.sum()))
   check(np.any(got[~outside]!=bg[~outside]),path.name+' foreground')
 draft=d/'draft_01.png';compare(draft)
 check(Image.open(draft).size==base.size,'original aspect')
 f=t/'final';f.mkdir();m['out']=f
 cfg.update(source=str(draft),mode='final',width=1024,height=576)
 m['main']();compare(f/'up.png');compare(f/'final.png')
 cfg['source']=str(f/'up.png');cfg['mode']='resume'
 r=t/'resume';r.mkdir();m['out']=r;m['main']();compare(r/'final.png')
 cfg.update(old);cfg['mask84']=encode(Image.new('L',base.size,0));graphs.clear()
 try:m['main']();raise AssertionError()
 except RuntimeError:check(not graphs,'empty mask blocked')
 cfg['mask84']=encode(Image.new('L',base.size,255))
 try:m['main']();raise AssertionError()
 except RuntimeError:check(not graphs,'full mask blocked')

