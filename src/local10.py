import urllib.parse,re,runpy
import sys, json, os, socket, subprocess, time, urllib.request as url, urllib.error, uuid, shutil, copy
from pathlib import Path
sys.stdout.reconfigure(encoding='utf-8',errors='replace')
runtime20=runpy.run_path(str(Path(__file__).resolve().with_name('runtime20.py')))
root,code20=runtime20['paths20']()
safe22=runpy.run_path(str(Path(__file__).resolve().with_name('stability22.py')))
job=Path(sys.argv[1]).resolve()
cfg=json.loads(job.read_text(encoding='utf-8-sig'))
out=job.parent
proc=None
policy13=runpy.run_path(str(Path(__file__).resolve().with_name('score13.py')))
class LocalOnly(url.HTTPRedirectHandler):
 def redirect_request(self,*args):return None
http=url.build_opener(url.ProxyHandler({}),LocalOnly())
prefix13='/api/'
boot13=None
bootRoute13="features"
def endpoint13(route):
 return base+prefix13+route
def connect_api13():
 global prefix13,boot13,bootRoute13
 prefix13='/api/'
 try:stats=api('system_stats')
 except MissingRoute13:
  # Negotiate on an idempotent GET only, never replay a POST.
  prefix13='/'
  stats=api('system_stats')
 if not isinstance(stats,dict) or not stats.get('devices'):raise RuntimeError('8188 返回的数据不是可用的 ComfyUI 服务。')
 boot13=boot_id13(stats)
 bootRoute13='system_stats'
 if not boot13:
  try:
   boot13=boot_id13(api('features'))
   bootRoute13='features'
  except MissingRoute13:pass
 return stats
def boot_id13(stats):
 return stats.get('server_boot_id') or (stats.get('system') or {}).get('server_boot_id')
def guard_boot13():
 if not boot13:return
 current=boot_id13(read_api(bootRoute13))
 if current!=boot13:raise RuntimeError('本地服务已重启或无法确认服务状态，已暂停提交。请先核对队列与历史记录。')
class MissingRoute13(RuntimeError):pass
def plugins13(job):
 nodes={v.get('class_type') for v in job.get('graph',{}).values()}
 required=[]
 if job.get('pose83')=='krea' or nodes.intersection(('Krea2OstrisEditModelPatch','TextEncodeKrea2OstrisEdit')):
  required.append('ComfyUI-Krea2-Ostris-Edit')
 if job.get('edit4') or nodes.intersection(('Krea2EditModelPatch','Krea2EditGroundedEncode')):
  required.append('comfyui-krea2edit')
 for name in required:
  if not (root/'custom_nodes'/name/'__init__.py').is_file():
   raise RuntimeError('独立服务缺少节点目录 '+name+'，请检查本机插件或使用已配置的 8188 服务。')
 return (['--whitelist-custom-nodes']+required) if required else []
def api(route,data=None,raw=False):
 b=None if data is None else json.dumps(data).encode()
 r=url.Request(endpoint13(route),b,{'Content-Type':'application/json'})
 try:
  with http.open(r,timeout=15) as f:
   x=f.read()
   return x if raw else json.loads(x or b'{}')
 except urllib.error.HTTPError as e:
  error=MissingRoute13 if e.code==404 else RuntimeError
  raise error(route+' HTTP '+str(e.code)+' '+e.read().decode(errors='replace')[:800]) from e
def log(s):print(s,flush=True)
def stop():
 if (out/'stop').exists() or (globals().get('_series_root51') and (_series_root51/'stop').exists()):raise RuntimeError('已停止后续任务。外部服务已接收的任务请在 ComfyUI 查看。')
def connect():
 global base,proc
 base='http://127.0.0.1:8188'
 try:
  with socket.create_connection(('127.0.0.1',8188),1):pass
 except OSError:
  if cfg.get('external'):raise RuntimeError('未连接 8188，请启动 ComfyUI 或切换服务选项')
  with socket.socket() as s:
   s.bind(('127.0.0.1',0));port=s.getsockname()[1]
  base='http://127.0.0.1:'+str(port)
  for x in ('user','input','temp'):(out/x).mkdir(exist_ok=True)
  args=[sys.executable,'-I','-B','-X','utf8',str(Path(__file__).resolve().with_name('runtime20.py')),'--serve22','--listen','127.0.0.1','--port',str(port),'--offline','--disable-auto-launch','--disable-all-custom-nodes','--user-directory',str(out/'user'),'--input-directory',str(out/'input'),'--output-directory',str(out),'--temp-directory',str(out/'temp')]
  runtime20['owned49'](out,stop,log)
  args+=runtime20['flags20'](root,code20)
  args+=plugins13(cfg)
  log('独立 ComfyUI · 低显存模式，预留 1 GB' if runtime20['low20']() else '独立 ComfyUI · 标准模式，预留 3 GB')
  with (out/'server.log').open('wb') as f:
   proc=subprocess.Popen(args,cwd=code20,stdout=f,stderr=f,creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0),env=dict(os.environ,HF_HUB_OFFLINE='1',TRANSFORMERS_OFFLINE='1',NUMBA_CACHE_DIR=str(out/'user'/'numba_cache'),PYTHONUTF8='1'))
  deadline=time.monotonic()+180
  while time.monotonic()<deadline:
   stop()
   if proc.poll()!=None:raise RuntimeError('启动失败，查看 server.log '+(out/'server.log').read_text(errors='replace')[-400:])
   try:
    with socket.create_connection(('127.0.0.1',port),1):break
   except OSError:time.sleep(1)
  else:raise RuntimeError('启动超时，请查看 '+str(out/'server.log'))
 stats=connect_api13()
 log('已连接 '+base+prefix13+'  '+stats.get('system',{}).get('comfyui_version','')+'  '+stats['devices'][0]['name'][:60]);monitor10()
def node(t,**kw):return dict(class_type=t,inputs=kw)
def save(i,n):return node('SaveImage',images=[str(i),0],filename_prefix=n)
def load(fn):return node('LoadImage',image=fn)
def upscale17(job):
 name=job.get('upscale17','4x-UltraSharp.pth')
 if name not in ('4x-UltraSharp.pth','RealESRGAN_x4plus_anime_6B.pth'):raise ValueError('放大模型无效，请重新选择')
 return name
def up(fn):
 return {'1':load(fn),'2':node('UpscaleModelLoader',model_name=upscale17(cfg)),'3':node('ImageUpscaleWithModel',upscale_model=['2',0],image=['1',0]),'4':node('ImageScale',image=['3',0],width=cfg['width'],height=cfg['height'],upscale_method='lanczos',crop='disabled'),'5':save(4,'up')}
def refine(fn):
 return {'1':node('UNETLoader',unet_name='krea2_turbo_fp8_scaled.safetensors',weight_dtype='default'),'2':node('CLIPLoader',clip_name='qwen3vl_4b_fp8_scaled.safetensors',type='krea2'),'3':node('VAELoader',vae_name='qwen_image_vae.safetensors'),'4':node('CLIPTextEncode',clip=['2',0],text=cfg['detail']),'5':node('CLIPTextEncode',clip=['2',0],text=cfg['neg']),'6':load(fn),'8':node('VAEEncode',pixels=['6',0],vae=['3',0]),'9':node('KSampler',model=['1',0],positive=['4',0],negative=['5',0],latent_image=['8',0],steps=10,cfg=1.0,sampler_name='euler',scheduler='simple',denoise=cfg['denoise'],seed=cfg['seed']),'10':node('VAEDecodeTiled',samples=['9',0],vae=['3',0],tile_size=512,overlap=64,temporal_size=64,temporal_overlap=8),'11':save(10,'final')}
def posefiles():
 base=root/'custom_nodes'/'comfyui_controlnet_aux'
 folder=base/'ckpts'/'yzd-v'/'DWPose'
 scripts=base/'src'/'custom_controlnet_aux'/'dwpose'/'dw_onnx'
 paths=[folder/'yolox_l.onnx',folder/'dw-ll_ucoco_384.onnx',scripts/'cv_ox_det.py',scripts/'cv_ox_pose.py']
 for p in paths:
  if not p.is_file():raise RuntimeError('缺少本地姿势组件 '+str(p))
 return paths
class WeakPose(RuntimeError):pass

def rotated5(frame,deg):
 import numpy as np,cv2
 h,w=frame.shape[:2]
 mat=cv2.getRotationMatrix2D((w/2,h/2),deg,1)
 x,y=np.abs(mat[:2,:2])@np.array([w,h])
 mat[:,2]+=[(x-w)/2,(y-h)/2]
 return cv2.warpAffine(frame,mat,(round(x),round(y)),borderValue=(127,127,127)),cv2.invertAffineTransform(mat)

def select5(frame,detect,estimate,adaptive):
 import numpy as np
 h,w=frame.shape[:2]
 for angle in (0,-45,45,-90,90,180):
  stop()
  if angle==-45:log('原方向定位不足，正在尝试其他角度…')
  view,inv=rotated5(frame,angle) if angle else (frame,None)
  boxes=detect(view)
  if boxes is None or not len(boxes):continue
  pts,score=estimate(boxes,view)
  found=[]
  for xy,prob in zip(pts,score):
   prob=prob.copy()
   if inv is not None:
    xy=xy@inv[:,:2].T+inv[:,2]
    prob[(xy[:,0]<0)|(xy[:,0]>=w)|(xy[:,1]<0)|(xy[:,1]>=h)]=0
   if sum(prob[:17]>.32)<4 or max(prob[5:7])<.32 or sum(prob[5:13]>.32)<3:continue
   if adaptive and sum(prob[:5]>.32)<2:continue
   found.append((xy,prob))
  if found:
   if angle:log('其他角度定位成功（%+d°），已还原到原图坐标'%angle)
   return zip(*found)
 raise WeakPose('多角度仍无法定位身体，请在结构控制中改选中轮廓，KREA2 可选自由创作')

def adaptive5(src):
 try:
  posemap(src,out/'pose.png',cfg['width'],cfg['height'])
  return True
 except WeakPose as ex:
  log('分区定位不可靠，自动使用普通中轮廓 0.45，保留原构图。')
  (out/'fallback.txt').write_text(str(ex),encoding='utf8')
  return False

def adaptive_edges(frame,xy,prob,dest):
 # Use the same fitted RGB frame and coordinates as posemap. Never send its skeleton as a second condition.
 import numpy as np,cv2
 from PIL import Image
 h,w=frame.shape[:2]
 edge=cv2.Canny(cv2.GaussianBlur(cv2.cvtColor(frame,cv2.COLOR_RGB2GRAY),(5,5),1.05),42,115,L2gradient=True)
 weight=np.ones((h,w),np.float32)
 face=xy[:5][prob[:5]>.32]
 shoulders=xy[5:7][prob[5:7]>.32]
 if len(face)<2 or not len(shoulders):raise WeakPose('头肩定位不可靠，请用普通轮廓或手绘蒙版')
 cx,cy=np.median(face,axis=0)
 span=max(float(np.ptp(face[:,0])),float(np.linalg.norm(xy[5]-xy[6]))*.46 if len(shoulders)==2 else 0)
 unit=max(span,float(np.linalg.norm(shoulders.mean(axis=0)-[cx,cy]))*.78)
 if unit<8 or not np.isfinite(unit):raise WeakPose('头部过小，请改用普通轮廓')
 yy,xx=np.ogrid[:h,:w]
 # Reduce hair, face and headgear edges. Keep distant scenery and hand contact.
 dist=((xx-cx)/(unit*1.23))**2+((yy-cy+unit*.40)/(unit*1.30))**2
 weight*=np.clip((dist-.43)/.65,.06,1)
 body=np.zeros((h,w),np.uint8)
 if len(shoulders)==2:
  p=tuple(map(int,shoulders.mean(axis=0)))
  hip=xy[11:13][prob[11:13]>.32]
  q=tuple(map(int,hip.mean(axis=0))) if len(hip) else (p[0],p[1]+int(unit*2.4))
  cv2.line(body,p,q,255,max(3,int(np.linalg.norm(xy[5]-xy[6])*.70)))
  weight*=1-.48*cv2.blur(body,(31,31))/255.
 for start in (91,112):
  hand=xy[start:start+21][prob[start:start+21]>.35]
  if len(hand)<4:continue
  region=np.zeros_like(body)
  cv2.fillConvexPoly(region,cv2.convexHull(hand.astype(np.int32)),255)
  n=max(3,int(unit*.22)|1)
  region=cv2.dilate(region,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(n,n)))
  weight[region>0]=1
 Image.fromarray((edge*weight).astype('uint8')).convert('RGB').save(dest)
def adaptive_graph(g):
 posefiles()
 g.pop('7')
 g['9']['inputs'].update(image=['6',0],strength=.64,end_percent=.68)
 return g

def posemap(src,dest,width,height):
 from PIL import Image,ImageOps
 import numpy as np,cv2,onnxruntime as ort,runpy,colorsys
 detector,estimator,detfn,posefn=posefiles()
 with Image.open(src) as im:
  frame=np.asarray(ImageOps.fit(ImageOps.exif_transpose(im).convert('RGB'),(width,height)))
 bgr=cv2.cvtColor(frame,cv2.COLOR_RGB2BGR)
 def session(path):
  opt=ort.SessionOptions();opt.intra_op_num_threads=4
  return ort.InferenceSession(str(path),opt,providers=['CPUExecutionProvider'])
 det=runpy.run_path(str(detfn))['inference_detector']
 est=runpy.run_path(str(posefn))['inference_pose']
 ds,es=session(detector),session(estimator)
 pts,score=select5(bgr,lambda im:det(ds,im),lambda b,im:est(es,b,im),cfg.get('adaptive'))
 canvas=np.zeros_like(frame)
 r=max(2,round(min(width,height)/145))
 def color(i,n=18):
  return tuple(int(v*255) for v in colorsys.hsv_to_rgb(i/n,1,1))
 valid=0
 def size83(item):
  xy,prob=item
  coords=xy[:17][prob[:17]>.32]
  return float(np.prod(np.ptp(coords,axis=0))) if len(coords)>2 else 0
 for xy,prob in sorted(zip(pts,score),key=size83,reverse=True):
  if valid:break
  if sum(prob[:17]>.32)<4 or max(prob[5:7])<.32 or sum(prob[5:13]>.32)<3:continue
  valid+=1
  if cfg.get("adaptive"):adaptive_edges(frame,xy,prob,out/"edges.png")
  body=[0,133,6,8,10,5,7,9,12,14,16,11,13,15,2,1,4,3]
  xy=np.vstack([xy,(xy[5]+xy[6])/2]);prob=np.append(prob,min(prob[5],prob[6]))
  def point(i):return tuple(map(int,xy[i]))
  for k,(a,b) in enumerate([(1,2),(1,5),(2,3),(3,4),(5,6),(6,7),(1,8),(8,9),(9,10),(1,11),(11,12),(12,13),(1,0),(0,14),(14,16),(0,15),(15,17)]):
   a,b=body[a],body[b]
   if min(prob[a],prob[b])>.32:cv2.line(canvas,point(a),point(b),tuple(int(v*.62) for v in color(k)),r*2,cv2.LINE_AA)
  for k,a in enumerate(body):
   if prob[a]>.32:cv2.circle(canvas,point(a),r,color(k),-1)
  for start in (91,112):
   for k in range(20):
    a=start+(k if k%4 else 0);b=start+k+1
    if min(prob[a],prob[b])>.35:
     cv2.line(canvas,point(a),point(b),color(k,20),max(1,r//2),cv2.LINE_AA)
     cv2.circle(canvas,point(b),max(1,r//2),(255,0,0),-1)
 if not valid:raise WeakPose('姿势置信度过低，未提交，请换图或使用 Canny')
 Image.fromarray(canvas).save(dest)
 return valid
def posegraph(g,both):
 if both:
  g['20']={'class_type':'LoadImage','inputs':{'image':'pose.png'}}
  g['21']={'class_type':'ControlNetLoader','inputs':{'control_net_name':'controlnet-openpose-sdxl-fp16.safetensors'}}
  c=copy.deepcopy(g['9']);g['22']=c
  c['inputs'].update(positive=['9',0],negative=['9',1],image=['20',0],control_net=['21',0],strength=.65,end_percent=.80)
  g['11']['inputs'].update(positive=['22',0],negative=['22',1])
 else:
  g.pop('7')
  g['8']['inputs']['control_net_name']='controlnet-openpose-sdxl-fp16.safetensors'
  g['9']['inputs'].update(image=['6',0],strength=.70,end_percent=.8)
 return g



def zones15():
 return runpy.run_path(str(Path(__file__).resolve().with_name('zones15.py')))
def draft():
 g=copy.deepcopy(cfg['graph'])
 g.pop('14',None)
 if cfg.get('zones15'):return zones15()['graph'](g,cfg)
 if cfg.get('turbo4'):
  if cfg.get('pose83')=='krea':posefiles()
  if cfg.get('edit4') and cfg.get('mask84'):raise RuntimeError('参考编辑与蒙版不可同时使用')
  return g
 if cfg.get('adaptive'):return adaptive_graph(g)
 if cfg.get('pose83'):
  posefiles()
  return posegraph(g,cfg['pose83']=='both')
 if not cfg.get('canny'):
  for i in range(5,10):g.pop(str(i),None)
  g['11']['inputs'].update(positive=['3',0],negative=['4',0])
 return g
def preflight(gs):
 seen={}
 for g in gs:
  for v in g.values():
   t=v['class_type']
   if t not in seen:seen[t]=api('object_info/'+t).get(t)
   if not seen[t]:raise RuntimeError('缺少节点 '+t+'，请检查本机 8188 服务的节点与插件版本。')
   if t=='CLIPLoader' and v['inputs'].get('type')=='krea2':
    choices=seen[t]['input']['required'].get('type',[None])[0]
    if isinstance(choices,list) and 'krea2' not in choices:raise RuntimeError('当前 ComfyUI 缺少 KREA2 编码器支持')
   if t in ('FaceDetailer','ConditioningSetMask','ConditioningCombine','DepthAnythingV2Preprocessor','IPAdapterUnifiedLoader','IPAdapterAdvanced','Krea2OstrisEditModelPatch','TextEncodeKrea2OstrisEdit','FluxKontextMultiReferenceLatentMethod','Krea2EditModelPatch','Krea2EditGroundedEncode'):
    specs=seen[t]['input'];req=specs.get('required',{});opts=specs.get('optional',{})
    for k in req:
     if k not in v['inputs']:raise RuntimeError('扩展节点版本不匹配 '+t+' / '+k)
    for k,x in v['inputs'].items():
     spec=req.get(k,opts.get(k))
     if not spec or (isinstance(spec[0],list) and x not in spec[0]):raise RuntimeError('扩展参数不支持 '+t+' / '+k)
     if spec[0]=='COMBO' and len(spec)>1 and spec[1].get('options') and x not in spec[1]['options']:raise RuntimeError('扩展选项不支持 '+t+' / '+k)
    continue
   for k,x in v['inputs'].items():
    if k not in ('ckpt_name','lora_name','model_name','control_net_name','unet_name','clip_name','vae_name'):continue
    spec=seen[t]['input']['required'].get(k)
    if not spec:raise RuntimeError('当前节点参数不兼容 '+t+' / '+k)
    opts=spec[0] if isinstance(spec[0],list) else (spec[1].get('options',[]) if len(spec)>1 else [])
    match=next((p for p in opts if isinstance(p,str) and p.replace(chr(92),'/').lower()==x.replace(chr(92),'/').lower()),None)
    if match:v['inputs'][k]=match
    else:raise RuntimeError('缺少模型 '+x)
    log('模型已确认 '+x)
def upload(path):
 import io
 from PIL import Image,ImageOps
 name='hj7_'+uuid.uuid4().hex+'.png'
 with Image.open(path) as im:
  b=io.BytesIO();ImageOps.exif_transpose(im).convert('RGB').save(b,'PNG')
 if proc:(out/'input'/name).write_bytes(b.getvalue())
 else:
  boundary=uuid.uuid4().hex
  body=('--'+boundary+'\r\nContent-Disposition: form-data; name="image"; filename="'+name+'"\r\nContent-Type: image/png\r\n\r\n').encode()+b.getvalue()+('\r\n--'+boundary+'--\r\n').encode()
  with http.open(url.Request(endpoint13('upload/image'),body,{'Content-Type':'multipart/form-data; boundary='+boundary}),timeout=45) as f:
   name=json.load(f)['name']
 return name
import asyncio,threading
class Watch:
 def __init__(self):
  self.client=uuid.uuid4().hex
  self.ready=threading.Event()
  self.pid=None
  self.sampling=None
 def start(self):
  if __name__!='__main__':return
  threading.Thread(target=self.worker,daemon=True).start()
  self.ready.wait(3)
 def worker(self):
  try:asyncio.run(self.listen())
  except Exception:pass
  finally:self.ready.set()
 async def listen(self):
  import aiohttp
  async with aiohttp.ClientSession(trust_env=False) as c:
   async with c.ws_connect(base.replace('http:','ws:')+'/ws?clientId='+self.client,heartbeat=20) as ws:
    self.ready.set()
    async for msg in ws:
     if msg.type==aiohttp.WSMsgType.TEXT:self.accept(json.loads(msg.data))
 def accept(self,obj):
  d=obj.get('data') or {}
  if not self.pid or obj.get('type')!='progress' or not isinstance(d,dict) or d.get('prompt_id')!=self.pid:return
  if str(d.get('node'))!=self.sampling:return
  n,total=d.get('value'),d.get('max')
  if type(n)==int and type(total)==int and 0<=n<=total and total>0:log('STEP %d %d'%(n,total))
watch=Watch()
def read_api(route,raw=False):
 for attempts in range(3):
  stop()
  try:return api(route,raw=raw)
  except (OSError,TimeoutError,ConnectionError):
   if attempts==2:raise
   log('本机读取中断，正在重新读取，不重复提交')
   time.sleep(1+attempts)


def run(g,key,tag,blend35=None):
 stop()
 f=out/(tag+'.png') if not blend35 else out/'style35'/'raw.png'
 if f.exists() or f.is_symlink():raise RuntimeError('已有同名作品，请使用新任务目录。')
 g[key]['inputs']['filename_prefix']=('HJPrivate24/' if os.environ.get('HUIJING_ADULT24')=='1' else '')+'HJ7_'+out.name+'_'+tag
 (out/(tag+'.json')).write_text(json.dumps(g,ensure_ascii=False,indent=2),encoding='utf8')
 watch.pid=None
 watch.sampling=next((k for k,v in g.items() if v['class_type']=='KSampler'),None)
 log('STEP 0 0')
 guard_boot13()
 receipt=out/'inflight22.json'
 tracked=bool(cfg.get('parent10'))
 if tracked:
  if receipt.exists():raise RuntimeError('同一任务目录仍有未确认的提交，已停止。')
  record={'token':uuid.uuid4().hex,'tag':tag,'pid':''}
  atomic10(receipt,record)
 try:
  pid=api('prompt',{'prompt':g,'client_id':watch.client})['prompt_id']
  if not isinstance(pid,str) or not re.fullmatch(r'[A-Za-z0-9_-]{1,160}',pid):raise ValueError('unknown prompt identifier')
 except (OSError,ValueError,KeyError,TypeError) as exc:raise RuntimeError('提交结果未知，请先检查本机队列，避免重复出图') from exc
 if tracked:
  record['pid']=pid;atomic10(receipt,record)
 watch.pid=pid
 (out/(tag+'.id')).write_text(pid)
 log('提交 '+tag+'  '+pid)
 start=time.monotonic()
 for i in range(3600):
  stop()
  h=read_api('history/'+pid).get(pid)
  if h:
   if key not in h['outputs']:
    errors=[str(x[1].get('exception_message',x[0])) for x in h['status']['messages'] if 'error' in x[0] or 'interrupt' in x[0]]
    if tracked and errors:receipt.unlink(missing_ok=True)
    raise RuntimeError('生成失败 '+' '.join(errors)[:600])
   im=h['outputs'][key]['images'][0]
   expected22=(cfg['width'],cfg['height']) if tracked and tag in ('up','final') else None
   if proc:
    src=out/im.get('subfolder','')/im['filename']
    if not src.resolve().is_relative_to(out.resolve()):raise RuntimeError('服务输出不在当前任务目录中')
    safe22['publish_png'](f,source=src,size=expected22)
   else:
    content=read_api('view?'+urllib.parse.urlencode(im),raw=True)
    if not content.startswith(b'\x89PNG\r\n\x1a\n'):raise RuntimeError('返回的不是 PNG，请检查服务输出目录')
    safe22['publish_png'](f,content=content,size=expected22)
   watch.pid=None
   if blend35:
    f=blend35(f)
    if (out/'swap84/mask.png').exists():(out/'swap84'/(f.name+'.ok')).write_text(digest16(f))
    if (out/'zones15/keep.png').exists():stamp16(f)
   else:
    composite84(f,tag)
    finish16(f,tag)
   if tracked:receipt.unlink(missing_ok=True)
   log('FILE '+f.name)
   return f
  if i%5==0:
   if i>0 and i%20==0:monitor10()
   guard_boot13()
   q=read_api('queue')
   msg='生成中' if any(x[1]==pid for x in q['queue_running']) else '等待队列'
   log(tag+'  '+msg+'  '+str(int(time.monotonic()-start))+' 秒')
  time.sleep(1)
 raise RuntimeError('等待超时，请核对队列')
def source84(path):
 from PIL import Image,ImageOps
 with Image.open(path) as f:
  if f.width*f.height>32000000:raise RuntimeError('参考图超过 3200 万像素，请先缩小')
  return ImageOps.exif_transpose(f).convert('RGB')
def hand28(im,box):
 # Estimate the contour inside a detector box so that a braid crossing a cuff
 # need not be left in a rectangular patch of the old character.
 import cv2,numpy as np
 x,y,r,b=box;w,h=r-x,b-y
 margin=max(4,round(min(w,h)*.12))
 l,t=max(0,x-margin),max(0,y-margin)
 patch=np.asarray(im)[t:b+margin,l:r+margin].copy()
 yy,xx=np.indices(patch.shape[:2])
 dist=((xx+l-(x+r)/2)/(.50*w))**2+((yy+t-(y+b)/2)/(.50*h))**2
 labels=np.where(dist<=1,cv2.GC_PR_FGD,cv2.GC_PR_BGD).astype('uint8')
 labels[dist<.25]=cv2.GC_FGD
 labels[dist>1.48]=cv2.GC_BGD
 try:
  cv2.setRNGSeed(28)
  cv2.grabCut(patch,labels,None,None,None,3,cv2.GC_INIT_WITH_MASK)
  inner=(labels&1).astype('uint8')
  count,ids,stats,_=cv2.connectedComponentsWithStats(inner,8)
  if count<2:raise ValueError()
  inner=(ids==ids[round((y+b)/2-t),round((x+r)/2-l)]).astype('uint8')
  if not .34*w*h<=inner.sum()<=.96*w*h:raise ValueError()
 except (ValueError,cv2.error,IndexError):
  inner=(dist<1.02).astype('uint8')
 k=max(2,round(min(w,h)*.035))
 kernel=cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(k*2+1,)*2)
 inner=cv2.dilate(cv2.morphologyEx(inner,cv2.MORPH_CLOSE,kernel),kernel)
 result=np.zeros((im.height,im.width),dtype='uint8')
 result[t:t+inner.shape[0],l:l+inner.shape[1]]=inner*255
 return result

def front28(im,box):
 # The model returns a rectangle. Never expose its center or lower surface,
 # but permit a strand of hair behind its top corners to be selected.
 import cv2,numpy as np
 l,t,u,d=box;w,h=u-l,d-t
 margin=max(4,round(min(w,h)*.12))
 x0,y0=max(0,l-margin),max(0,t-margin)
 patch=np.asarray(im)[y0:d+margin,x0:u+margin].copy()
 yy,xx=np.indices(patch.shape[:2])
 fx=(xx+x0-l)/w;fy=(yy+y0-t)/h
 inside=(fx>=0)&(fx<=1)&(fy>=0)&(fy<=1)
 lab=np.where(inside,cv2.GC_PR_FGD,cv2.GC_PR_BGD).astype('uint8')
 lab[(fy>.32)&(fy<.86)&(fx>.1)&(fx<.90)]=cv2.GC_FGD
 lab[(fx<-.025)|(fx>1.025)|(fy<-.035)|(fy>1.035)]=cv2.GC_BGD
 keep=np.zeros((im.height,im.width),dtype='uint8')
 keep[max(0,t-2):d+3,max(0,l-2):u+3]=255
 try:
  cv2.setRNGSeed(28)
  cv2.grabCut(patch,lab,None,None,None,3,cv2.GC_INIT_WITH_MASK)
  obj=lab&1
  if obj.sum()<.60*w*h:return keep
  k=max(2,round(min(w,h)*.02))
  safe=cv2.dilate(obj,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(k*2+1,)*2))
  corner=(np.abs(fx-.5)>.18)&(fy+.34*(.50-np.abs(fx-.5))<.30)
  region=keep[y0:y0+len(lab),x0:x0+lab.shape[1]]
  region[(safe==0)&corner]=0
 except cv2.error:pass
 return keep

def masklib29():
 return runpy.run_path(str(Path(__file__).resolve().with_name('selective29.py')))

def detector29():
 weights=root/'models/ultralytics/segm/person_yolov8m-seg.pt'
 if not weights.is_file():raise RuntimeError('本地人物分割模型缺失，请手绘蒙版')
 os.environ.update(YOLO_OFFLINE='true',YOLO_CONFIG_DIR=str(out/'yolo'),YOLO_AUTOINSTALL='false',YOLO_VERBOSE='false')
 from ultralytics import YOLO,settings
 settings.update({'sync':False})
 return YOLO(str(weights),task='segment')

def people29(detector,im,size):
 import numpy as np
 stop()
 row=detector.predict(source=im,device='cpu',imgsz=size,conf=.28,classes=[0],retina_masks=True,verbose=False)[0]
 if row.masks is None:return []
 return [m>.5 for m in row.masks.data.cpu().numpy() if m.shape==(im.height,im.width) and np.any(m>.5)]

from functools import lru_cache
@lru_cache(maxsize=2)
def pose49(path,modified):
 import onnxruntime as ort
 opt=ort.SessionOptions();opt.intra_op_num_threads=4
 return ort.InferenceSession(str(path),opt,providers=['CPUExecutionProvider'])
def arms29(im,subject):
 import numpy as np
 try:
  detector,estimator,detfn,posefn=posefiles()
  det,est=[pose49(str(path),Path(path).stat().st_mtime_ns) for path in (detector,estimator)]
  frame=np.asarray(im)[:,:,::-1].copy()
  rows=runpy.run_path(str(detfn))['inference_detector'](det,frame)
  if rows is None or not len(rows):return None
  poses,probs=runpy.run_path(str(posefn))['inference_pose'](est,rows,frame)
  candidates=[]
  for xy,prob in zip(poses,probs):
   hits=0
   for i in (0,5,6,7,8,9,10):
    if prob[i]<.4:continue
    x,y=map(round,xy[i])
    if 0<=x<im.width and 0<=y<im.height and subject[y,x]:hits+=1
   if hits>=3:candidates.append((hits,xy,prob))
  candidates.sort(key=lambda q:-q[0])
  if candidates and (len(candidates)==1 or candidates[0][0]>candidates[1][0]):
   return candidates[0][1:]
 except Exception as e:
  log('肘腕定位不可用，改用局部袖口保护 · '+type(e).__name__)
 return None

def precise29(im):
 import numpy as np
 from PIL import Image
 lib=masklib29()
 model=detector29()
 scales=[people29(model,im,n) for n in (960,640,1280)]
 avail=[stack for stack in scales if stack]
 if not avail:raise RuntimeError('三个分辨率均未检测到人物，请手绘蒙版')
 main=avail[0]
 pos=int(np.argmax([m.sum() for m in main]))
 mask,veto,n=lib['fuse'](im,main[pos],avail[1:],main[:pos]+main[pos+1:])
 other38=None
 if cfg.get('extent38'):
  flipped=[m[:,::-1] for m in people29(model,im.transpose(Image.Transpose.FLIP_LEFT_RIGHT),1024)]
  other38=lib['same_person'](mask,flipped,.68)
 fill52=None
 if cfg.get('fill52') and cfg.get('extent38')=='body':
  votes=[]
  for scale,mirror in [(512,False),(576,True),(704,False)]:
   sample=im.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if mirror else im
   stack=people29(model,sample,scale)
   votes.append([m[:,::-1] for m in stack] if mirror else stack)
  fill52=lib['recover52'](mask,votes,veto)
 del model,scales,avail,main
 log('精细选人 · %d 个尺度匹配同一主体'%n)
 locked=np.zeros_like(mask);boxes=[]
 if cfg.get('hands26'):
  path=root/'models/ultralytics/bbox/hand_yolov8s.pt'
  if not path.is_file():raise RuntimeError('未安装本机手部模型。可取消手部锁，改用橡皮保留双手。')
  from ultralytics import YOLO
  hand_model=YOLO(str(path),task='detect')
  def hand_rows(size):
   stop()
   result=hand_model.predict(source=im,device='cpu',imgsz=size,conf=.48,verbose=False)[0]
   return result.boxes.data.cpu().tolist()
  primary=hand_rows(960)
  boxes=lib['distinct_hands'](primary,mask) if fill52 is None else lib['hands52'](primary,hand_rows(448),hand_rows(512),mask|fill52)
  del hand_model
  for rect in boxes:
   locked|=lib['hand_detail'](im,rect,hand28(im,rect))
  (out/'hands26.txt').write_text(str(len(boxes)),encoding='ascii')
 fg=cfg.get('foreground26')
 rect=None;prop=np.zeros_like(mask)
 auto_prop53=False
 if fg is None and cfg.get('prop53') is True and cfg.get('hands26'):
  rect=lib['infer_prop53'](im,boxes)
  if rect is not None:
   prop=front28(im,rect)>0
   auto_prop53=True
   log('双手间检测到烛光前景，已保护主体和烛芯，请核对红区。')
 if fg is not None:
  if type(fg)!=list or len(fg)!=4 or any(type(p)!=int or not 0<=p<=1000 for p in fg):raise ValueError('无效的前景位置')
  x,y,r,b=fg
  if x>=r or y>=b or y<210 or b<480 or (r-x)*(b-y)>310000 or r-x>800:raise ValueError('请重新识别前景区域')
  rect=l,t,u,d=tuple(round(v*k/1000) for v,k in zip(fg,im.size*2))
  if u-l>=20 and d-t>=20:prop=front28(im,rect)>0
  else:prop[max(0,t-2):d+3,max(0,l-2):u+3]=True
 bridge=bool(cfg.get('bridge29'))
 pose=arms29(im,mask) if bridge and boxes else None
 stop()
 if cfg.get('report33'):
  for key,layer in [('subject33',mask),('veto33',veto),('rawprop33',prop)]:
   Image.fromarray(lib['u8'](layer)).save(out/(key+'.png'))
 mask,prop,links=lib['finish_selection'](im,mask,veto,boxes,locked,rect,prop,auto_prop53 or cfg.get('table28'),auto_prop53 or cfg.get('candle29'),bridge,pose)
 if rect and (auto_prop53 or (cfg.get('prop53') is True and cfg.get('candle29'))):
  prop=lib['connect_stems53'](im,rect,prop)
  mask &= ~prop
 if cfg.get('extent38'):
  mask=plus37()['extent38'](im,mask,veto|locked|prop,other38 if not cfg.get('table28') else None,root,cfg['extent38'])
  log('镜像复核 · '+cfg['extent38']+' · '+str(int(mask.sum()))+' px')
 count52=0
 if fill52 is not None:
  extra=fill52 & ~(locked|prop|veto|mask)
  if (auto_prop53 or cfg.get('table28')) and rect:
   extra[rect[1]:]=False
  count52=int(extra.sum())
  if count52:
   mask |= extra
   Image.fromarray(lib['u8'](extra)).save(out/'added52.png')
 for name,layer in [('hands28',locked),('prop29',prop)]:
  if not layer.any():continue
  overlay=Image.new('RGBA',im.size,(0,0,0,0))
  overlay.putalpha(Image.fromarray(lib['u8'](layer)))
  overlay.save(out/(name+'.png'))
 Image.fromarray(lib['u8'](mask)).save(out/'auto.png')
 (out/'areas29.txt').write_text(lib['hints'](boxes,rect,im.size),encoding='ascii')
 note='匹配 %d 个尺度 · 手部 %d 处'%(n,len(boxes))
 if bridge:note+=(' · 肘腕连接 %d 处'%links if links else ' · 袖口局部保护' if boxes else ' · 请核对手部')
 if fill52 is not None:note+=(' · 补回 %d 像素，请核对边缘'%count52 if count52 else ' · 补漏无可靠增量')
 if auto_prop53:note='手间烛光保护 · '+note
 if n==1:note+=' · 请核对轮廓'
 (out/'note29.txt').write_text(note,encoding='utf8')
 log(note)

def projected29(base,mask,merged):
 from PIL import Image
 import numpy as np
 lib=masklib29()
 # The same CPU detector is run on both frames. Do not treat a user mask
 # (which may exempt hands and props) as the detected body's silhouette.
 photo=base.copy();photo.thumbnail((1280,1280))
 target=merged.resize(photo.size,Image.Resampling.LANCZOS)
 allowed=lib['resize_mask'](np.asarray(mask)>127,photo.size)
 model=detector29()
 before=people29(model,photo,960)
 if not before:return None,'未找到原人物'
 orig=max(before,key=lambda a:(a&allowed).sum())
 after=lib['same_person'](orig,people29(model,target,960))
 if after is None:return None,'新人物轮廓不确定'
 if any(other is not orig and other.sum()>.08*orig.sum() for other in before):
  return None,'画面可能有多人'
 trace={}
 result=lib['shadow_delta'](photo,allowed,orig,after,cfg.get('areas29',''),trace)
 if cfg.get('report31'):
  for name,layer in [('before31',orig),('after31',after),('allowed31',allowed)]:
   Image.fromarray(lib['u8'](layer)).save(out/(name+'.png'))
  (out/'fit31.json').write_text(json.dumps(trace,default=float),encoding='utf8')
 return result

def match29(base,mask,merged,folder,f):
 from PIL import Image
 try:
  delta,msg=projected29(base,mask,merged)
 except Exception as e:
  stop()
  delta,msg=None,'定位失败，保留原背景 · '+type(e).__name__
 stop()
 log('投影贴合 · '+msg)
 (folder/(f.stem+'_shadow.txt')).write_text(msg,encoding='utf8')
 if delta is None:return merged
 result=masklib29()['apply_delta'](merged,mask,delta)
 if cfg.get('side51') is True:
  result.save(folder/(f.stem+'_projection_preview.png'))
  log('投影另存于 swap84，主图和后续采样保留原背景')
  return merged
 # Bind the actual rendered exterior to this candidate. Later stages read this
 # baseline instead of relighting the wall repeatedly.
 merged.save(folder/(f.stem+'_plain.png'))
 wall=masklib29()['apply_delta'](base,mask,delta)
 record=folder/(f.stem+'_wall.png')
 wall.save(record)
 (folder/(f.stem+'_wall.sha256')).write_text(digest16(record),encoding='ascii')
 return result

def wall29(folder,name):
 stem=Path(name).stem
 wall=folder/(stem+'_wall.png')
 sig=folder/(stem+'_wall.sha256')
 if not wall.exists() and not sig.exists():return None
 if wall.is_symlink() or sig.is_symlink() or not wall.is_file() or not sig.is_file() or sig.read_text(encoding='ascii')!=digest16(wall):
  raise RuntimeError('投影背景记录已变化，无法继续沿用')
 return wall


def segment84():
 from PIL import Image
 import numpy as np
 im=source84(cfg['source'])
 if not cfg.get('auto'):
  im.save(out/'original.png')
  return
 im.thumbnail((1600,1600))
 if cfg.get('precision29') and cfg.get('clean26'):
  return precise29(im)
 detector=detector29()
 from ultralytics import YOLO
 results=detector.predict(source=im,device='cpu',imgsz=960,conf=.28,classes=[0],retina_masks=True,verbose=False)[0]
 if results.masks is None:raise RuntimeError('没有检测到人物，请手绘蒙版')
 masks=results.masks.data.cpu().numpy()
 m=masks[np.argmax(masks.sum(axis=(1,2)))]
 mask=(m>.5).astype('uint8')*255
 if cfg.get('identity28') and cfg.get('clean26'):
  # Compare the same person at a second resolution, ignoring unrelated instances.
  other=detector.predict(source=im,device='cpu',imgsz=640,conf=.28,classes=[0],retina_masks=True,verbose=False)[0]
  if other.masks is not None:
   for extra in other.masks.data.cpu().numpy():
    candidate=(extra>.5).astype('uint8')*255
    if np.count_nonzero(mask&candidate)>.60*np.count_nonzero(mask|candidate):
     # Prefer the more detailed mask where there is overlap. Expand the outline
     # for lateral braids or sleeves lost by the higher-resolution detector.
     left,right=np.where(mask.any(axis=0))[0][[0,-1]]
     margin=round((right-left)*.08)
     candidate[:,left+margin:right-margin]=0
     candidate[:,:max(0,left-margin)]=0
     candidate[:,right+round(.22*im.height):]=0
     mask|=candidate
     break
 if cfg.get('clean26'):
  import cv2
  # Keep the principal connected component only, never take isolated parts of a foreground object.
  count,ids,stats,_=cv2.connectedComponentsWithStats(mask,8)
  if count<2:raise RuntimeError('没有可用人物区域')
  mask=(ids==(1+int(stats[1:,cv2.CC_STAT_AREA].argmax()))).astype('uint8')*255
  radius=max(2,round(min(im.size)*.009))
  disk=cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(2*radius+1,)*2)
  mask=cv2.dilate(cv2.morphologyEx(mask,cv2.MORPH_CLOSE,disk),disk)
  if cfg.get('hands26'):
   hands=root/'models/ultralytics/bbox/hand_yolov8s.pt'
   if not hands.is_file():raise RuntimeError('未安装本机手部模型。可取消保留手部，用橡皮保护双手。')
   boxes=YOLO(str(hands),task='detect').predict(source=im,device='cpu',imgsz=960,conf=.48,verbose=False)[0].boxes
   kept=0;locked28=np.zeros_like(mask);bounds28=[]
   for x,y,r,b,confidence,_ in boxes.data.cpu().tolist():
    if kept>=2 or min(r-x,b-y)<12 or (r-x)*(b-y)>im.width*im.height*.2:continue
    l,t=max(0,int(x)-2),max(0,int(y)-2)
    region=mask[t:min(im.height,int(b)+3),l:min(im.width,int(r)+3)]
    if region.size and region.mean()>30:
     if cfg.get('guard28'):
      keep=hand28(im,(l,t,min(im.width,int(r)+3),min(im.height,int(b)+3)))
      bounds28.append((x,y,r,b))
      locked28=np.maximum(locked28,keep)
      mask[keep!=0]=0
     else:region[:]=0
     kept+=1
   if cfg.get('guard28') and kept:
    overlay=Image.new('RGBA',im.size,(0,0,0,0))
    overlay.putalpha(Image.fromarray(locked28))
    overlay.save(out/'hands28.png')
   log("已避开 %d 处手部，请核对边界"%kept)
   (out/'hands26.txt').write_text(str(kept),encoding="ascii")
  fg=cfg.get("foreground26")
  if fg is not None:
   if type(fg)!=list or len(fg)!=4 or any(type(p)!=int or not 0<=p<=1000 for p in fg):raise ValueError("无效的前景位置")
   x,y,r,b=fg
   if x>=r or y>=b or y<210 or b<480 or (r-x)*(b-y)>310000 or r-x>800:raise ValueError("请重新识别前景区域")
   l,t,u,d=[round(v*k/1000) for v,k in zip(fg,im.size*2)]
   if cfg.get("identity28") and u-l>=20 and d-t>=20:mask[front28(im,(l,t,u,d))!=0]=0
   else:mask[max(0,t-2):d+3,max(0,l-2):u+3]=0
   if cfg.get("hands26") and cfg.get("guard28") and cfg.get("table28") and len(bounds28)==2:
    a,z=sorted(bounds28)
    if (a[0]+a[2])/2<l and (z[0]+z[2])/2>u and min(a[1],z[1])>t and max(a[3],z[3])<d:
     # A central prop flanked by both hands. Keep the table from being included as a sleeve.
     for x0,x1,box in ((0,l,a),(u,im.width,z)):
      edge=round(sum(y+(b-y)*.81 for x,y,r,b in (a,z))/2)
      mask[edge:,x0:x1]=0
     # Close slivers between the two silhouette estimates, then protect the hands again.
     k=max(2,round(min(im.size)*.023))
     disk=cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(2*k+1,)*2)
     mask=cv2.morphologyEx(mask,cv2.MORPH_CLOSE,disk)
     mask[locked28!=0]=0
  if cfg.get("hands26") or fg:
   # Protect hands and foreground even if segmentation previously connected to the torso.
   count,lab,stats,_=cv2.connectedComponentsWithStats(mask,8)
   for j in range(1,count):
    if stats[j,cv2.CC_STAT_AREA]<.009*mask.size:mask[lab==j]=0
  if mask.mean()<2 or mask.mean()>250:raise RuntimeError("人物区域过小或占满全图，请手绘选区")
 Image.fromarray(mask).save(out/'auto.png')
def check26():
 level=cfg.get('feature54',0)
 if type(level)!=int or level not in (0,1,2,3) or (level and not cfg.get('pose53')):raise ValueError('角色特征需要动作优先')
 if (level==3)!=('identity55' in cfg) or level==3 and not isinstance(cfg['identity55'],dict):raise ValueError('立绘模式需要本地身份档案')
 if 'focus56' in cfg and (type(cfg['focus56']) is not bool or level!=3):raise ValueError('精细定位需先选立绘引导')
 if 'accent56' in cfg and (not cfg.get('focus56') or not isinstance(cfg['accent56'],dict)):raise ValueError('配饰定位参数无效')
 if 'crest54' in cfg and (level!=2 or cfg['crest54'] not in ('horns','hat')):raise ValueError('角帽定位参数无效')
 if 'pose53' in cfg and (type(cfg['pose53'])!=bool or (cfg['pose53'] and not (cfg.get('lock26') and cfg.get('identity28')))):raise ValueError('动作优先需要原图换角和角色优先')
 if cfg.get('shadow29') and not cfg.get('lock26'):raise ValueError('投影贴合需要原图换角')
 if 'side51' in cfg and (type(cfg['side51'])!=bool or (cfg['side51'] and not cfg.get('shadow29'))):raise ValueError('投影对照选项无效')
 if 'shadow29' in cfg and type(cfg['shadow29'])!=bool:raise ValueError('投影选项无效')
 if cfg.get("identity28") and cfg.get("mode")!="segment84" and not cfg.get("lock26"):raise ValueError("角色优先需要原图换角")
 if not cfg.get("lock26"):return False
 strength=cfg.get("redraw26",.75)
 if type(strength) not in (float,int) or not .45<=strength<=.92:raise ValueError("换角降噪超出范围")
 if not cfg.get("mask84") or not cfg.get("canny") or any(cfg.get(k) for k in ("adaptive","zones15","turbo4","adapter10","pose83","depth10","edit4")):
  raise ValueError("原图换角需要 SDXL、有效选区和基础轮廓控制")
 return True
def graph84(g):
 g['30']=load('background.png')
 g['31']=load('mask.png')
 g['32']=node('ImageToMask',image=['31',0],channel='red')
 if check26():
  # Reuse the source latent. A plain inpaint encoder would blank the face.
  g['33']=node('VAEEncode',pixels=['30',0],vae=g['12']['inputs']['vae'])
  g['10']=node('SetLatentNoiseMask',samples=['33',0],mask=['32',0])
  g['11']['inputs'].update(latent_image=['10',0],denoise=cfg.get('redraw26',.75))
  if not .01<=g['9']['inputs']['strength']<=1:raise ValueError("请开启轮廓控制")
  g['9']['inputs']['end_percent']=.72 if cfg.get('identity28') else .82
  if cfg.get('shape40')==4 and cfg.get('identity28'):g['9']['inputs']['end_percent']=.84
  if cfg.get('pose53') and cfg.get('identity28'):
   inp=g['9']['inputs']
   inp.update(strength=round(min(.95,inp['strength']*1.33),3),end_percent=.87)
   g['7']['inputs'].update(low_threshold=.22,high_threshold=.50)
  return g
 g['10']=node('VAEEncodeForInpaint',pixels=['30',0],mask=['32',0],vae=g['12']['inputs']['vae'],grow_mask_by=0)
 g['11']['inputs'].update(latent_image=['10',0],denoise=1.0)
 return g
def prepare28(work,cut,folder):
 # Keep pose, broad shading and background, but do not encode the source hair dye
 # or trace every petal of the old headpiece into the replacement character.
 import cv2,numpy as np
 from PIL import Image
 frame=np.asarray(work)
 gray=cv2.cvtColor(frame,cv2.COLOR_RGB2GRAY)
 r=max(.8,min(work.size)/750)
 alpha=cv2.GaussianBlur(np.asarray(cut),(0,0),r).astype('float32')[:,:,None]/255
 neutral=cv2.GaussianBlur(gray,(0,0),1.65*r)[:,:,None]
 # Outside the selection, the original pixels still supply light and color context.
 for name,guide in [('tone28',neutral),('pose28',cv2.GaussianBlur(frame,(0,0),r*.83))]:
  blended=np.rint(frame*(1-alpha)+guide*alpha).clip(0,255).astype('uint8')
  Image.fromarray(blended).save(folder/(name+'.png'))

def prepare84():
 from PIL import Image,ImageOps
 import numpy as np,base64,io
 folder=out/'swap84';folder.mkdir(exist_ok=True)
 im=source84(cfg['source'])
 with Image.open(io.BytesIO(base64.b64decode(cfg['mask84'],validate=True))) as f:
  if f.width*f.height>5000000:raise RuntimeError('蒙版过大')
  mask=f.convert('L').resize(im.size,Image.Resampling.NEAREST).point(lambda v:255 if v>127 else 0)
 if mask.getextrema()!=(0,255):raise RuntimeError('蒙版不能全黑或全白，请保留背景并涂出人物')
 im.save(folder/'base.png');mask.save(folder/'mask.png')
 scale=min(cfg['width']/im.width,cfg['height']/im.height)
 w,h=max(1,round(im.width*scale)),max(1,round(im.height*scale))
 x,y=(cfg['width']-w)//2,(cfg['height']-h)//2
 box=(x,y,x+w,y+h)
 (folder/'crop.json').write_text(json.dumps(box))
 work=Image.new('RGB',(cfg['width'],cfg['height']),(127,127,127));work.paste(im.resize((w,h),Image.Resampling.LANCZOS),(x,y))
 work.save(folder/'canvas.png')
 cut=Image.new('L',work.size);cut.paste(mask.resize((w,h),Image.Resampling.NEAREST),(x,y))
 if not cut.getbbox():raise RuntimeError('蒙版太小，请扩大选区')
 cut.save(folder/'cut.png')
 if cfg.get('identity28'):
  prepare28(work,cut,folder)
  if cfg.get('pose53'):
   note53=masklib29()['layout53'](work,cut,folder,box,cfg)
   log('动作优先 · '+note53)
   if cfg.get('feature54')==3:log('身份档案 · '+masklib29()['portrait55'](cut,folder,box,cfg,root))
   if cfg.get('feature54')==2:log('头饰定位 · '+masklib29()['crown54'](cut,folder,box,cfg))
  if cfg.get('face34'):
   note=masklib29()['expression34'](work,cut,folder,box,cfg['face34'])
   log('五官引导 · '+note)
   (folder/'face34.txt').write_text(note,encoding='utf8')
  if cfg.get('bridge29') and cfg.get('areas29'):
   lib=masklib29()
   hands,_=lib['read_hints'](cfg['areas29'],(w,h))
   local=lib['hints']([(l+x,t+y,r+x,b+y) for l,t,r,b in hands],None,work.size)
   lib['cuff_guide'](work,cut,folder,local,bool(cfg.get('feature54')==3 and cfg.get('clear55')))
  log('角色优先 · 淡化原发色与细小装饰，保留明暗和姿态。')
 return folder
def carry84(path):
 f=Path(path);old=f.parent/'swap84'
 if not (old/(f.name+'.ok')).is_file():return
 import hashlib
 if (old/(f.name+'.ok')).read_text()!=hashlib.sha256(f.read_bytes()).hexdigest():raise RuntimeError('底图已修改，无法沿用原蒙版')
 folder=out/'swap84';folder.mkdir(exist_ok=True)
 wall=wall29(old,f.name)
 shutil.copyfile(wall or old/'base.png',folder/'base.png')
 shutil.copyfile(old/'mask.png',folder/'mask.png')
 log('已继承换角蒙版，放大和细化后会还原蒙版外背景')
def composite84(f,tag):
 folder=out/'swap84'
 if not folder.is_dir():return
 import numpy as np,hashlib
 from PIL import Image,PngImagePlugin
 with Image.open(folder/'base.png') as im:base=im.convert('RGB')
 with Image.open(folder/'mask.png') as im:mask=im.convert('L')
 with Image.open(f) as im:
  gen=im.convert('RGB');meta=PngImagePlugin.PngInfo()
  for key in ['prompt','workflow']:
   if isinstance(im.info.get(key),str):meta.add_text(key,im.info[key])
 if tag.startswith('draft_'):
  gen=gen.crop(tuple(json.loads((folder/'crop.json').read_text()))).resize(base.size,Image.Resampling.LANCZOS)
 else:
  base=base.resize(gen.size,Image.Resampling.LANCZOS)
  mask=mask.resize(gen.size,Image.Resampling.NEAREST)
 try:
  import cv2
 except ImportError:
  from scipy.ndimage import distance_transform_edt
  dist=distance_transform_edt(np.asarray(mask))
 else:dist=cv2.distanceTransform(np.asarray(mask),cv2.DIST_L2,5)
 alpha=Image.fromarray(np.clip(dist*255/max(2,round(min(gen.size)*.006)),0,255).astype('uint8'))
 if tag.startswith('draft_') and cfg.get('lock26') and cfg.get('light41'):
  Image.composite(gen,base,alpha).save(folder/(tag+'_unlit.png'))
  gen=plus37()['relight41'](base,gen,alpha,cfg['light41'])
  log('原图明暗 · 选区内匹配，保留未校色版本')
 if tag.startswith('draft_') and cfg.get('focus56') and cfg.get('feature54')==3:
  Image.composite(gen,base,alpha).save(folder/(tag+'_before56.png'))
  gen=masklib29()['finish56'](gen,mask,folder,json.loads((folder/'crop.json').read_text()),bool(cfg.get('clear55')),cfg.get('areas29',''))
  log('精细定位 · 已另存局部修整前对照')
 merged=Image.composite(gen,base,alpha)
 if tag.startswith('draft_') and cfg.get('lock26') and cfg.get('identity28') and cfg.get('shape40')==5 and cfg.get('face34'):
  aligned,stats=masklib29()['register51'](base,merged,mask,cfg['face34'])
  if stats:
   merged.save(folder/(tag+'_before_face.png'))
   atomic10(folder/(tag+'_face.json'),stats)
   merged=aligned
  log('表情局部对齐 · '+('、'.join(stats) if stats else '未达到匹配条件，保留采样结果'))
 if tag.startswith('draft_') and cfg.get('shadow29') and cfg.get('lock26'):
  merged=match29(base,mask,merged,folder,f)
 tmp=folder/(tag+'.tmp')
 merged.save(tmp,format='PNG',pnginfo=meta)
 f.replace(folder/('raw_'+f.name));tmp.replace(f)
 (folder/(f.name+'.ok')).write_text(hashlib.sha256(f.read_bytes()).hexdigest())


def atomic10(path,value):
 tmp=path.with_suffix('.tmp')
 tmp.write_text(json.dumps(value,ensure_ascii=False,indent=2),encoding='utf8')
 tmp.replace(path)
def digest16(path):
 import hashlib
 checksum=hashlib.sha256()
 with Path(path).open('rb') as data:
  for block in iter(lambda:data.read(1024*1024),b''):checksum.update(block)
 return checksum.hexdigest()

def check16(folder,count,expected=None):
 if folder.resolve().parent!=out.resolve().parent:raise RuntimeError('续跑目录与作品库不匹配')
 actual=[digest16(folder/('draft_%02d.png'%(n+1))) for n in range(count)]
 if expected is not None and actual!=expected:
  raise RuntimeError('候选图在生成后已变化，不能沿用旧评分。请单独评估修改后的图片。')
 return actual

def stamp16(f):
 # A user-authored keep area is allowed to follow this exact file, never a neighbour.
 p=f.parent/'zones15'
 files=(f,p/'keep.png',p/'canvas.png')
 atomic10(p/(f.name+'.keep16'),[digest16(x) for x in files])

def verify_keep16(f):
 p=f.parent/'zones15'
 marker=p/(f.name+'.keep16')
 if not marker.is_file():return False
 hashes=json.loads(marker.read_text(encoding='utf8'))
 if hashes!=[digest16(x) for x in (f,p/'keep.png',p/'canvas.png')]:
  raise RuntimeError('底图、保留区或参考图副本已被修改，请重新确认底图')
 return True

def carry16(file):
 f=Path(file)
 if not verify_keep16(f):return
 if (out/'swap84').exists():raise RuntimeError('同一图片不应同时继承换角蒙版和特写保留区')
 p=out/'zones15';p.mkdir(exist_ok=True)
 for name in ('keep.png','canvas.png'):shutil.copyfile(f.parent/'zones15'/name,p/name)
 log('沿用底图的原图保留区，放大或细化后复原标注内容')

def alignment18(f):
 if not cfg.get('zones15') or not (cfg.get('portrait14') or {}).get('marks'):return
 try:
  script=Path(__file__).with_name('quick18.py')
  if not script.is_file():return
  report=runpy.run_path(str(script))['alignment'](cfg,f)
  if not report:return
  report.update(draft=digest16(f),source=digest16(cfg['source']))
  atomic10(f.with_name(f.stem+'_alignment.json'),report)
  log(report['note'])
 except Exception as exc:log('已保存作品，双眼定位不可用。'+str(exc)[:110])

def finish16(f,tag):
 if tag.startswith('draft_'):alignment18(f)
 # Retain raw generated files and the PNG workflow, use the unmodified oriented canvas
 # as the source at each size instead of repeatedly resampling a previous composite.
 p=out/'zones15'
 if not (p/'keep.png').exists():return
 if tag.startswith('draft_'):
  # ComfyUI has already composited the draft.
  if cfg.get('keep16'):stamp16(f)
  return
 if tag not in ('up','final','wai2','wai3'):return
 from PIL import Image,PngImagePlugin
 with Image.open(p/'canvas.png') as ref,Image.open(p/'keep.png') as mask,Image.open(f) as current:
  if ref.size!=mask.size or abs(ref.width*current.height/(ref.height*current.width)-1)>.02:
   raise RuntimeError('保留区与成图比例不匹配，已留下未合成的原始结果')
  meta=PngImagePlugin.PngInfo()
  for k in ('prompt','workflow'):
   if isinstance(current.info.get(k),str):meta.add_text(k,current.info[k])
  refit=ref.convert('RGB').resize(current.size,Image.Resampling.LANCZOS)
  alpha=mask.convert('L').resize(current.size,Image.Resampling.BILINEAR)
  composed=Image.composite(refit,current.convert('RGB'),alpha)
 temp=p/(tag+'.tmp')
 composed.save(temp,format='PNG',pnginfo=meta)
 raw=p/('raw_'+f.name)
 if raw.exists():raise RuntimeError('已有同名原始结果，请使用新任务目录')
 try:os.link(f,raw)
 except OSError:shutil.copyfile(f,raw)
 temp.replace(f)
 stamp16(f)


def best10(rows,files):
 if not files:return None
 if not isinstance(rows,list) or len(rows)!=len(files):
  raise RuntimeError('整批评图记录不完整，保留候选，等待重新评估。')
 valid=[x for x in rows if isinstance(x,dict) and isinstance(x.get('file'),str) and x['file'] in files]
 if len(valid)!=len(files) or len({x['file'] for x in valid})!=len(files):
  raise RuntimeError('评图记录重复或不属于当前批次，不能自动入选。')
 for x in valid:
  if 'error' in x:
   error=str(x['error'])
   if runtime20['is_oom20'](error):raise RuntimeError('显存不足，评图未完成。请释放显存后续跑。')
   raise RuntimeError('候选评图失败，等待重新评估。'+error[:180])
 ranked=policy13['ranked'](valid,cfg)
 if any(x.get('score') is None for x in ranked):
  raise RuntimeError('本批有候选缺少必要评分。保留全部候选，请重新评估或手选。')
 return next((x for x in ranked if x['eligible']),None)
def recheck13(rec):
 folder=Path(rec['folder'])
 report=Path(rec['scores']).resolve()
 if folder.resolve().parent!=out.resolve().parent or report.parent!=out.resolve().parent:
  raise RuntimeError('历史批次目录与作品库不匹配')
 files=[str(folder/('draft_%02d.png'%(i+1))) for i in range(cfg['count'])]
 if 'hash16' in rec:check16(folder,cfg['count'],rec['hash16'])
 if 'report16' in rec and digest16(report/'scores.json')!=rec['report16']:
  raise RuntimeError('已保存的评分记录发生变化，请重新评估')
 rows=json.loads((report/'scores.json').read_text(encoding='utf8'))
 return best10(rows,[f for f in files if Path(f).is_file()])
def child10(stage,data):
 stop()
 import threading
 folder=out.parent/(out.name+'_'+stage)
 folder.mkdir()
 path=folder/'job.json'
 atomic10(path,data)
 script=out/'judge10.py' if data['mode']=='judge' else Path(__file__).resolve()
 proc10=subprocess.Popen([sys.executable,'-I','-B','-X','utf8',str(script),str(path)],cwd=folder,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,encoding='utf8',errors='replace',creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0),env=dict(os.environ,PYTHONUTF8='1'))
 def route():
  with (folder/'run.log').open('w',encoding='utf8') as trace:
   for s in proc10.stdout:
    if s.startswith('Generating tokens:') or not s.strip():continue
    trace.write(s);trace.flush()
    if s.startswith('FILE '):log('FILE '+folder.name+'/'+Path(s[5:].strip()).name)
    else:log(s.rstrip())
 reader=threading.Thread(target=route);reader.start()
 while proc10.poll() is None:
  if (out/'stop').exists():(folder/'stop').touch()
  time.sleep(.25)
 reader.join();stop()
 if proc10.returncode:
  with (folder/'run.log').open('rb') as stream49:
   stream49.seek(max(0,stream49.seek(0,2)-65536))
   tail=stream49.read().decode('utf8','replace').lower()
  if runtime20['is_oom20'](tail):
   raise RuntimeError('显存不足，已暂停。请释放空闲模型后续跑，或降低分辨率另建任务。')
  raise RuntimeError(stage+' 未完成，已保留现有结果。请查看 '+str(folder/'run.log'))
 return folder
def draft_record10(cfg,seed,parent):
 # Rewrite the per-batch replay fields without modifying the live interactive preset.
 data=dict(cfg,mode='draft',seed=seed,parent10=str(parent),precheck10=True)
 data['graph']=copy.deepcopy(cfg['graph'])
 data['graph']['11']['inputs']['seed']=seed
 if str(cfg.get('plan10','')).lstrip().startswith('['):
  plan=json.loads(cfg['plan10'])
  preset=json.loads(cfg['preset10'])
  if len(plan)>=5 and plan[3]=='@05' and len(preset)==8:
   details=json.loads(plan[4])
   details[31]=preset[7]=str(seed)
   data['preset10']=json.dumps(preset,ensure_ascii=False)
   plan[4]=json.dumps(details,ensure_ascii=False)
   for n in range(5,len(plan)):
    if plan[n].startswith('@drawRC10:'):plan[n]='@drawRC10:'+data['preset10']
   data['plan10']=json.dumps(plan,ensure_ascii=False)
 return data
def identity20(task):
 import hashlib
 # Deliberately exclude output locations, release consent and transient uploads.
 fields=('seed','count','graph','width','height','source','reference','refKey11','filesRC10','mask84',
         'regions17','keep16','redraw18','zones15','boost15','hand15','portrait14','adaptive','pose83',
         'canny','turbo4','depth10','adapter10','edit4','name10','preset10')
 if task.get('lock26'):fields=fields+('lock26','redraw26')
 if task.get('feature54'):fields+=('feature54','crest54','points34')
 if task.get('feature54')==3:fields+=('identity55','clear55')
 if task.get('focus56'):fields+=('focus56','accent56','areas29')
 for k in ('light41','shape40','side51','pose53'):
  if task.get(k):fields+=(k,)
 if task.get('face34'):fields+=('face34',)
 if task.get('identity28'):fields=fields+('identity28',)
 if task.get('shadow29') or task.get('bridge29'):fields+=('shadow29','bridge29','areas29')
 body=json.dumps({k:task.get(k) for k in fields},ensure_ascii=False,sort_keys=True,separators=(',',':'))
 return hashlib.sha256(body.encode('utf8')).hexdigest()

def inspect_prefix20(record,task):
 from PIL import Image
 if not isinstance(record,dict) or record.get('key')!=identity20(task):
  raise RuntimeError('候选参数已经改变，不能沿用原批次')
 folder=Path(record['folder'])
 hashes=record.get('files')
 if folder.resolve().parent!=out.resolve().parent or not isinstance(hashes,list) or not 0<len(hashes)<=task['count']:
  raise RuntimeError('候选续跑记录无效')
 for i,digest in enumerate(hashes):
  p=folder/('draft_%02d.png'%(i+1))
  if p.is_symlink() or digest16(p)!=digest:raise RuntimeError('候选图已改变，不能续跑')
  with Image.open(p) as im:
   if im.format!='PNG':raise RuntimeError('候选格式错误')
   im.verify()
  if task.get('mask84') and (folder/'swap84'/(p.name+'.ok')).read_text()!=digest:
   raise RuntimeError('候选蒙版记录不完整')
  if task.get('keep16') and not verify_keep16(p):raise RuntimeError('候选保留区不完整')
 return folder

def restore_prefix20(record,task):
 previous=inspect_prefix20(record,task)
 if previous.resolve()==out.resolve():raise RuntimeError('不允许覆盖原候选目录')
 for i,digest in enumerate(record['files']):
  stop()
  name='draft_%02d.png'%(i+1);dst=out/name
  if dst.exists():raise RuntimeError('续跑目标文件已存在')
  shutil.copyfile(previous/name,dst)
  if digest16(dst)!=digest:raise RuntimeError('候选图复制后不匹配')
  if task.get('mask84'):
   if task.get('shadow29') and wall29(previous/'swap84',name):
    for ext in ('_wall.png','_wall.sha256','_plain.png','_shadow.txt'):
     extra=previous/'swap84'/(Path(name).stem+ext)
     if extra.is_file() and not extra.is_symlink():shutil.copyfile(extra,out/'swap84'/extra.name)
   (out/'swap84'/(name+'.ok')).write_text(digest)
  if task.get('keep16'):stamp16(dst)
  for suffix in ('.json','_alignment.json'):
   side=previous/(Path(name).stem+suffix)
   if side.is_file() and not side.is_symlink() and side.stat().st_size<=20000000:shutil.copyfile(side,out/side.name)
  log('FILE '+name)
 log('沿用已完成的 %d 张候选图，原文件保持不变'%len(record['files']))
 return list(record['files'])

def flow10():
 from PIL import Image
 state={'stage':'准备','runs':[],'upscale17':upscale17(cfg)}
 def stage(msg):
  state['stage']=msg;atomic10(out/'progress.json',state);log(msg)
 def render22(label,task):
  task.pop('confirmed22',None)
  receipt=out.parent/(out.name+'_'+label)/'inflight22.json'
  try:return child10(label,task)
  except Exception as exc:
   if receipt.exists():
    try:
     record=json.loads(receipt.read_text(encoding='utf8'))
     if not isinstance(record,dict) or not re.fullmatch('[0-9a-f]{32}',str(record.get('token',''))):raise ValueError()
    except (OSError,ValueError):record={'token':uuid.uuid4().hex,'pid':'','tag':label}
    state['uncertain22']=record
    raise RuntimeError('提交状态未确认，请先检查 ComfyUI 的队列和历史记录。'+str(record.get('pid',''))) from exc
   raise
 try:
  policy13['policy'](cfg)
  if 'wai27' in cfg:
   passes27()['settings'](cfg)
   if cfg['wai27']['start']!=2:raise ValueError('队列必须从二采开始')
  if cfg.get('name10') and not (cfg['role'].strip() or cfg.get('standards')):
   raise RuntimeError('缺少可对照的角色特征或标准图。请补充角色档案，或手动生成候选。')
  if not 1<=int(cfg['count'])<=16 or not 0<=int(cfg['retry'])<=2:raise ValueError('队列参数超出范围')
  for f in cfg.get('standards',[])+([cfg['reference']] if cfg.get('reference') else []):
   with Image.open(f) as im:im.verify()
  if not (root/'models/text_encoders/qwen3vl_4b_fp8_scaled.safetensors').is_file():raise RuntimeError('缺少评图模型 Qwen3-VL')
  images22=safe22['inputs'](cfg)
  state['jobKey22']=safe22['job_key'](cfg,root,code20,images22)
  def check_inputs22():
   if safe22['inputs'](cfg)!=images22:raise RuntimeError('任务执行期间参考图或标准图已变化，请恢复原图后续跑。')
  best=None
  pending=None;partial=None;prev={}
  previous=cfg.get('resume10')
  if previous:
   last=Path(previous)
   if last.resolve().parent!=out.resolve().parent:raise RuntimeError('恢复目录与作品库不匹配')
   prev=json.loads((last/'progress.json').read_text(encoding='utf8'))
   safe22['verify_previous'](prev,last,cfg,state['jobKey22'])
   state['runs']=prev.get('runs',[])
   for rec in state['runs']:
    chosen=rec['best']=recheck13(rec)
    if chosen and Path(chosen['file']).is_file() and (best is None or chosen['score']>best['score']):best=chosen
   pending=prev.get('pending')
   partial=prev.get('partial20')
   if partial and not pending:state['partial20']=partial
   if pending:
    state['pending']=pending
    if 'pending16' in prev:
     state['pending16']=prev['pending16']
     check16(Path(pending),cfg['count'],state['pending16'])
   stage('恢复上次任务 · 已完成 %d 批'%len(state['runs']))
  for r in range(len(state['runs']),int(cfg['retry'])+1):
   if best and best['score']>=cfg['threshold']:break
   stop();seed=(int(cfg['seed'])+r*int(cfg['count']))%2**64
   check_inputs22()
   stage('第 %d 批 · 生成候选图'%(r+1))
   data=draft_record10(cfg,seed,out)
   if r and not pending and cfg.get('adjust14') and cfg.get('portrait14'):
    # Replay the bounded history on a fresh graph, including after resume.
    for prior in state['runs']:
     review=json.loads((Path(prior['scores'])/'scores.json').read_text(encoding='utf8'))
     valid_files={str(Path(prior['folder'])/('draft_%02d.png'%(i+1))) for i in range(cfg['count'])}
     review=[x for x in review if isinstance(x,dict) and x.get('file') in valid_files]
     policy13['ranked'](review,cfg)
     policy13['portrait']['retry'](data,review)
    if data.get('correction14'):log(data['correction14'])
   if pending:
    folder=Path(pending);pending=None
    if folder.resolve().parent!=out.resolve().parent:raise RuntimeError('上一批目录不匹配')
    if cfg.get('external') is True and cfg.get('release10') is True:
     connect();release10()
   else:
    folder=out.parent/(out.name+'_draft'+str(r))
    if folder.exists():raise RuntimeError('候选目录已存在，请检查任务记录')
    if previous and not partial and r==len(prev.get('runs',[])):
     old=last.with_name(last.name+'_draft'+str(r))
     if (old/'done20.json').is_file():
      saved22=json.loads((old/'done20.json').read_text(encoding='utf8'))
      if inspect_prefix20(saved22,data).resolve()!=old.resolve():raise RuntimeError('子任务候选目录与进度不一致')
      partial=state['partial20']=saved22
    if partial:
     inspect_prefix20(partial,data)
     data['prefix20']=partial
    try:folder=render22('draft'+str(r),data)
    except Exception:
     receipt=folder/'done20.json'
     if receipt.is_file():
      try:
       progress=json.loads(receipt.read_text(encoding='utf8'))
       if inspect_prefix20(progress,data).resolve()==folder.resolve() and len(progress['files'])<cfg['count']:
        state['partial20']=progress
        log('进度已保留 · 完成 %d / %d 张，续跑时从下一张开始'%(len(progress['files']),cfg['count']))
      except (OSError,ValueError,KeyError,TypeError,RuntimeError):pass
     # A stop or a release failure may arrive after the last image was saved.
     # Only completed sets from this exact job are eligible for re-ranking.
     try:
      for i in range(cfg['count']):
       image=folder/('draft_%02d.png'%(i+1))
       with Image.open(image) as im:im.verify()
       if cfg.get('mask84'):
        import hashlib
        stamp=folder/'swap84'/(image.name+'.ok')
        if stamp.read_text()!=hashlib.sha256(image.read_bytes()).hexdigest():raise ValueError('incomplete mask')
       if cfg.get('keep16') and not verify_keep16(image):raise ValueError('incomplete preservation')
      state.pop('partial20',None)
      state['pending']=str(folder)
      state['pending16']=check16(folder,cfg['count'])
     except Exception:pass
     raise
   partial=None;state.pop('partial20',None)
   files=[str(folder/('draft_%02d.png'%(i+1))) for i in range(cfg['count'])]
   if not all(Path(f).is_file() for f in files):raise RuntimeError('候选不完整，停止评估')
   state['pending']=str(folder)
   state['pending16']=check16(folder,cfg['count'],state.get('pending16'))
   stage('第 %d 批 · 对照评估'%(r+1))
   options={k:cfg[k] for k in ('role','reference','standards','name10','roleMin','frameMin','actionMin','threshold','portrait14','review15','detail16','sourceMarks15','hand15','zones15','width','height','counts19') if k in cfg}
   check_inputs22()
   scores=child10('judge'+str(r),dict(mode='judge',files=files,**options))
   check_inputs22()
   report16=digest16(scores/'scores.json')
   rows=json.loads((scores/'scores.json').read_text(encoding='utf8'))
   check16(folder,cfg['count'],state['pending16'])
   log('RANK10 '+scores.name)
   x=best10(rows,files)
   if not any(isinstance(row,dict) and row.get('file') in files and row.get('score') is not None for row in rows):raise RuntimeError('缺少有效评分，请手动选择或重试评估')
   if not x:
    reasons=list(dict.fromkeys(reason for row in rows if isinstance(row,dict) and row.get('file') in files for reason in row.get('reasons',[])))
    state['reasons']=reasons
    log('本批未入选 · '+'，'.join(reasons)[:250])
   else:state.pop('reasons',None)
   state.pop('pending',None)
   state['runs'].append(dict(seed=seed,folder=str(folder),scores=str(scores),best=x,hash16=state.pop('pending16'),report16=report16))
   if x and (best is None or x['score']>best['score']):best=x
   if best and best['score']>=cfg['threshold']:break
   atomic10(out/'progress.json',state)
  if not best or best['score']<cfg['threshold']:raise RuntimeError('无达标候选，请手选 · '+'，'.join(state.get('reasons',[])[:6]))
  winner=Path(best['file'])
  source_run=next((item for item in state['runs'] if Path(item['folder'])==winner.parent),None)
  idx=re.fullmatch(r'draft_([0-9]{2})\.png',winner.name)
  if not source_run or not idx or not 1<=int(idx[1])<=cfg['count']:raise RuntimeError('入选图与候选批次不匹配，无法恢复种子')
  if 'hash16' in source_run:check16(winner.parent,cfg['count'],source_run['hash16'])
  state['selected_seed']=(int(source_run['seed'])+int(idx[1])-1)%2**64
  state['selected']=best['file'];state['score']=best['score']
  log('FILE '+Path(best['file']).parent.name+'/'+Path(best['file']).name)
  check_inputs22()
  post_source=best['file']
  if 'wai27' in cfg:
   lib=passes27()
   phase=cfg['wai27']['last']
   task=lib['queue_job'](cfg,winner,state['selected_seed'],out)
   task['hash27']=digest16(winner)
   task['protected27']=bool(cfg.get('mask84') or cfg.get('keep16'))
   with Image.open(winner) as im:size27=lib['dimensions'](im.size,cfg['wai27']['long'+str(phase)])
   stage('达标图 · WAI V17 '+('二采' if phase==2 else '二采与三采'))
   def verified27(f,expected=None):
    if f.name!='wai%d.png'%phase or f.resolve().parent.parent!=out.parent.resolve():raise ValueError('WAI 输出路径错误')
    safe22['verify_png'](f,size27)
    sha=digest16(f)
    if expected and sha!=expected:raise ValueError('WAI 成图已改动')
    if cfg.get('mask84') and (f.parent/'swap84'/(f.name+'.ok')).read_text()!=sha:raise ValueError('WAI 蒙版记录不一致')
    if cfg.get('keep16') and not verify_keep16(f):raise ValueError('WAI 保留区记录不完整')
    return dict(file=str(f),hash=sha,winner=str(winner))
   rec=prev.get('wai27')
   cached=None
   if isinstance(rec,dict) and rec.get('winner')==str(winner) and rec.get('hash'):
    try:cached=verified27(Path(rec['file']),rec['hash'])
    except (OSError,TypeError,KeyError,ValueError,RuntimeError):log('WAI 阶段记录已变化，重新加采。')
   if not cached:
    folder=render22('wai',task)
    cached=verified27(folder/('wai%d.png'%phase))
   else:log('已核对 WAI 结果，跳过已完成的加采。')
   state['wai27']=cached
   post_source=cached['file']
   log('FILE '+Path(post_source).parent.name+'/'+Path(post_source).name)
   atomic10(out/'progress.json',state)
   check_inputs22()
  if cfg.get('autoFinish',True):
   stage('择优 %.1f 分 · 放大与细化'%best['score'])
   with Image.open(post_source) as im:
    w,h=im.size
    scale=2560/max(w,h)
   task={k:cfg[k] for k in ['external','detail','neg','denoise','seed']}
   if 'style35' in cfg:task['style35']=cfg['style35']
   task.update(upscale17=upscale17(cfg),seed=int(cfg.get('postSeed19',state['selected_seed'])),mode='final',source=post_source,width=max(16,16*round(w*scale/16)),height=max(16,16*round(h*scale/16)),parent10=str(out),release10=cfg.get('release10',False))
   record=prev.get('up22')
   if record:
    try:
     upfile=safe22['reuse_up'](record,task,out.parent)
     if upfile and cfg.get('keep16') and not verify_keep16(upfile):upfile=None
     if upfile and cfg.get('mask84') and (upfile.parent/'swap84/up.png.ok').read_text()!=record['hash']:upfile=None
    except (KeyError,TypeError,RuntimeError,OSError,ValueError):upfile=None
    if upfile:
     state['up22']=record
     task.update(mode='resume',source=str(upfile));stage('已核对放大图片 · 恢复细化')
    else:log('放大记录已变化，从已核对的入选图重新放大。')
   dest=out.parent/(out.name+'_final')
   if dest.exists():raise RuntimeError('后期目录已存在，停止以保护原作品')
   try:
    final=render22('final',task)
    safe22['verify_png'](final/'final.png',(task['width'],task['height']))
   except Exception:
    if task['mode']=='final' and (dest/'up.png').is_file():
     try:state['up22']=safe22['up_record'](dest/'up.png',task)
     except (RuntimeError,OSError,ValueError):pass
    raise
   state['final']=str(final/'final.png')
  stage('完成')
 except Exception as exc:
  if runtime20['is_oom20'](exc):state['memory20']=True
  stage('已暂停 · '+str(exc)[:300]);raise
def release10(owned=False):
 if proc is not None and not owned:return False
 if proc is None and cfg.get('release10') is not True:return False
 guard_boot13()
 q=api('queue')
 if not isinstance(q,dict) or any(not isinstance(q.get(k),list) or q[k] for k in ('queue_running','queue_pending')):
  raise RuntimeError('本机服务忙碌或未能确认空闲，未释放模型。请稍后续跑。')
 guard_boot13()
 api('free',{'unload_models':True,'free_memory':True})
 log('已请求释放空闲模型');time.sleep(2)
 return True
def monitor10():
 try:
  dev=api('system_stats')['devices'][0]
  log('显存可用 %.1f / %.1f GB'%(dev['vram_free']/2**30,dev['vram_total']/2**30))
 except Exception:pass
def optional10(g):
 if cfg.get('depth10'):
  basefolder=root/'custom_nodes/comfyui_controlnet_aux/ckpts'
  models=list((root/'models/controlnet').rglob('*.safetensors'))
  matches=[p for p in models if 'depth' in p.name.lower() and 'xl' in p.name.lower()]
  if len(matches)!=1:raise RuntimeError('需要一个文件名含 depth 和 XL 的 SDXL 深度控制模型')
  found=None
  for k,variant in [('s','Small'),('b','Base'),('l','Large'),('g','Giant')]:
   p=basefolder/'depth-anything'/('Depth-Anything-V2-'+variant)/('depth_anything_v2_vit'+k+'.pth')
   if p.is_file():found=p;break
  if not found:raise RuntimeError('缺少本地 Depth Anything V2 预处理权重')
  g['7']=node('DepthAnythingV2Preprocessor',image=['6',0],ckpt_name=found.name,resolution=768)
  g['8']['inputs']['control_net_name']=str(matches[0].relative_to(root/'models/controlnet'))
  g['9']['inputs'].update(strength=.55,end_percent=.8)
 if cfg.get('adapter10'):
  if not any((root/'models/ipadapter').rglob('*sdxl*.safetensors')) or not any((root/'models/clip_vision').rglob('*.safetensors')):raise RuntimeError('缺少本地 IP-Adapter SDXL 或 CLIP Vision 权重')
  g['40']=load('style.png')
  g['41']=node('IPAdapterUnifiedLoader',model=g['11']['inputs']['model'],preset='STANDARD (medium strength)')
  g['42']=node('IPAdapterAdvanced',model=['41',0],ipadapter=['41',1],image=['40',0],weight=.35,weight_type='style transfer',combine_embeds='concat',start_at=0.,end_at=.75,embeds_scaling='V only')
  g['11']['inputs']['model']=['42',0]
 return g

def sampler19(g):
 """Extract inert metadata only. Follow the sampler's inputs, never run a PNG graph."""
 if not isinstance(g,dict) or len(g)>1500:return {}
 def node19(edge,types,index=0):
  if not isinstance(edge,list) or len(edge)!=2 or edge[1]!=index:return {}
  node=g.get(str(edge[0]),{})
  return node.get('inputs',{}) if node.get('class_type') in types else {}
 try:
  samplers=[n['inputs'] for n in g.values() if n.get('class_type')=='KSampler']
  if len(samplers)!=1:return {}
  v=samplers[0]
  out19={k:str(v[k]) for k in ('seed','steps','cfg','sampler_name','scheduler','denoise') if type(v.get(k)) in (int,float,str)}
  latent=node19(v.get('latent_image'),('EmptyLatentImage','EmptySD3LatentImage'))
  if latent and all(type(latent.get(k)) is int for k in ('width','height')):
   out19['resolution19']=f"{latent['width']} × {latent['height']}"
  for label,side in [('positive',0),('negative',1)]:
   edge=v.get(label)
   for _ in range(5):
    control=node19(edge,('ControlNetApplyAdvanced',),side)
    if not control:break
    edge=control.get(label)
   multi=node19(edge,('FluxKontextMultiReferenceLatentMethod',))
   if multi:edge=multi.get('conditioning')
   encoder=node19(edge,('CLIPTextEncode','TextEncodeKrea2OstrisEdit','Krea2EditGroundedEncode'))
   s=encoder.get('text',encoder.get('prompt'))
   if isinstance(s,str) and len(s)<=16000:out19[label]=s
  edge=v.get('model')
  lora={};loaders=[]
  for _ in range(8):
   modifier=node19(edge,('Krea2EditModelPatch','Krea2OstrisEditModelPatch'))
   if modifier:edge=modifier.get('model');continue
   loader=node19(edge,('LoraLoader','LoraLoaderModelOnly'))
   if not loader:break
   if not any(s in str(loader.get('lora_name','')).lower() for s in ('turbo_openpose_controlnet','general_edit_v2_r128')):
    loaders.append(loader)
   edge=loader.get('model')
  if len(loaders)==1:lora=loaders[0]
  model=node19(edge,('CheckpointLoaderSimple','CheckpointLoader','UNETLoader'))
  ckpt=model.get('ckpt_name') or model.get('unet_name')
  if isinstance(ckpt,str):out19['ckpt_name']=ckpt
  if model.get('unet_name')=='krea2_turbo_fp8_scaled.safetensors':
   out19['krea19']='1'
   if lora and isinstance(lora.get('lora_name'),str) and type(lora.get('strength_model')) in (int,float) and 0<=lora['strength_model']<=2:
    out19.update(lora19=lora['lora_name'],lora_name=lora['lora_name'],weight19=str(lora['strength_model']),clip19='0')
  if model.get('ckpt_name') and isinstance(ckpt,str):
   out19['base19']=ckpt
   if lora and isinstance(lora.get('lora_name'),str) and all(type(lora.get(t)) in (int,float) and 0<=lora[t]<=2 for t in ('strength_model','strength_clip')):
    out19.update(lora19=lora['lora_name'],lora_name=lora['lora_name'],weight19=str(lora['strength_model']),clip19=str(lora['strength_clip']))
  return out19
 except (KeyError,TypeError,AttributeError,ValueError):
  return {}

def catalog10():
 from PIL import Image
 library=Path(cfg['library'])
 def readjson(f):
  try:
   if f.is_file() and f.stat().st_size<=20000000:return json.loads(f.read_text(encoding='utf-8-sig'))
  except Exception:pass
  return {}
 ratings={}
 folders=sorted((x for x in library.iterdir() if x.is_dir()),reverse=True) if library.is_dir() else []
 for fld in folders:
  rows=readjson(fld/'scores.json')
  if isinstance(rows,list):
   for row in rows:
    if isinstance(row,dict) and row.get('score') is not None:ratings.setdefault(row.get('file'),row['score'])
 def source(f):
  path=f.absolute()
  for i in range(5):
   j=readjson(path.parent/'job.json')
   if not isinstance(j,dict):return path,{}
   if j.get('mode') not in ['final','up','resume']:return path,j
   try:
    nxt=Path(j['source'])
    if not nxt.is_absolute() or not nxt.resolve().is_relative_to(library.resolve()):break
    path=nxt
   except Exception:break
  return f,{}
 def extract(path,j):
  g=j.get('graph',{})
  if not g:
   with Image.open(path) as im:g=json.loads(im.info.get('prompt','{}'))
  if not isinstance(g,dict):return {}
  meta={}
  for node in g.values():
   v=node.get('inputs',{})
   if v.get('unet_name'):meta.setdefault('ckpt_name',str(v['unet_name']))
   if node.get('class_type')=='KSampler' and g.get('1',{}).get('inputs',{}).get('unet_name'):
    for label,key in [('positive','3'),('negative','4')]:
     attrs=g.get(key,{}).get('inputs',{})
     value=attrs.get('prompt',attrs.get('text'))
     if isinstance(value,str):meta[label]=value[:3500]
   for k in ('ckpt_name','lora_name','seed','steps','cfg','sampler_name','scheduler'):
    if k=='lora_name' and any(s in str(v.get(k,'')) for s in ('turbo_openpose_controlnet','general_edit_v2_r128')):continue
    if k in v and isinstance(v[k],(str,int,float)):meta[k]=str(v[k])
   for k in ['positive','negative']:
    edge=v.get(k)
    if isinstance(edge,list) and edge:
     text=g.get(str(edge[0]),{}).get('inputs',{}).get('text')
     if isinstance(text,str):meta[k]=text[:3500]
  detail=sampler19(g)
  if not j:
   # Never mix seed/prompts from unrelated branches of an external workflow.
   for k in ('seed','steps','cfg','positive','negative','ckpt_name','lora_name','scheduler','sampler_name'):
    if k not in detail:meta.pop(k,None)
   if not detail:meta['extensions17']='采样器不唯一或缺少参数，无法可靠复用'
  meta.update(detail)
  return meta
 def files():
  for fld in folders:
   for f in fld.glob('*.png'):
    if f.name in ['final.png','up.png'] or f.name.startswith(('draft_','repair_')):yield f,True
  if cfg.get('includeOutput') and os.environ.get('HUIJING_ADULT24')!='1':
   discover=runpy.run_path(str(Path(__file__).resolve().with_name('history81.py')))['output_files24']
   for f in discover(root/'output'):yield f,False
 import datetime
 skipped=0
 index=[]
 for f,local in files():
  if (out/'stop').exists():return
  try:
   m=f.stat().st_mtime
   src,j=source(f) if local else (f,{})
   try:meta=extract(src,j)
   except Exception:meta={}
   if local:
    indexmatch=re.fullmatch(r'(?:draft|repair)_(\d+)',src.stem)
    if indexmatch and 'seed' in j:meta['seed']=str((int(j['seed'])+int(indexmatch[1])-1)%2**64)
    if j.get('plan10'):meta['job']=str(src.parent/'job.json')
    meta['alias']=j.get('name10','')
    meta['origin']=j.get('source','') if j.get('canny') or j.get('mask84') or j.get('reference') or j.get('repair15') else ''
    meta['draft']=str(src)
    mode17=(j.get('repair15') or {}).get('action','')
    detail17={'face17':'Impact 自动修脸','hand17':'Impact 自动修手','fix':'手动修手','erase':'框选去手'}.get(mode17,'')
    info17=[detail17,'离线直绘' if j.get('direct18') else '']
    if j.get('redraw18'):info17.append('手绘重绘区 %d 个'%len(j['redraw18']))
    if mode17:meta['origin']=j.get('source','')
    for zone,label in [('face','面部'),('hand','手部'),('background','背景')]:
     if (j.get('regions17') or {}).get(zone):info17.append(label+'  '+j['regions17'][zone])
    params=readjson(f.parent/'job.json') if f.name in ('up.png','final.png') else j
    if isinstance(params,dict) and params.get('upscale17') and params.get('mode')!='resume':
     info17.append(('放大模型  ' if f.name in ('up.png','final.png') else '预设放大  ')+params['upscale17'])
    if isinstance(params,dict) and params.get('upscale17') and params.get('mode')!='resume':
     meta['scale18']=params['upscale17']
    meta['extensions17']='  ·  '.join(v for v in info17 if v)
    if f.name=='final.png':
     finaljob=readjson(f.parent/'job.json')
     finalgraph=readjson(f.with_suffix('.json'))
     plan35=finaljob.get('style35') if isinstance(finaljob,dict) else None
     if isinstance(plan35,dict):
      name35='KREA2 '+str(plan35.get('name',''))+' · %d 轮'%(1+len(plan35.get('layers',{})))
      if isinstance(plan35.get('tune36'),dict):
       adapters=plan35['tune36'].get('brushes') or []
       if 2 in adapters:name35+=' · 厚涂 LoRA'
       if 6 in adapters:name35+=' · 水彩 LoRA'
       if plan35.get('style')==0 or '0' in plan35.get('layers',{}):name35+=' · 保真区融合 30%'
       if plan35.get('style')==5:name35+=' · '+('保留原脸' if plan35.get('face') else '重绘面部')
      meta['extensions17']='  ·  '.join(v for v in [meta['extensions17'],name35] if v)
      if isinstance(finalgraph,dict) and '9' in finalgraph:
       finalgraph={k:v for k,v in finalgraph.items() if not str(k).isdigit() or int(k)<40}
     stage=sampler19(finalgraph)
     if stage:
      meta.update({'post19_'+k:v for k,v in stage.items()})
      meta['post19_from']='final.json'
     elif isinstance(finaljob,dict) and finaljob.get('mode') in ('final','resume'):
      for wanted,k in [('positive','detail'),('negative','neg'),('seed','seed'),('denoise','denoise')]:
       if type(finaljob.get(k)) in (str,int,float):meta['post19_'+wanted]=str(finaljob[k])
      meta['post19_from']='任务记录，缺少实际工作流'
     if isinstance(finaljob,dict):
      upfile=Path(finaljob.get('source','')) if finaljob.get('mode')=='resume' else f.parent/'up.png'
      if upfile.is_file() and upfile.resolve().is_relative_to(library.resolve()):meta['up10']=str(upfile)
    if j.get('parent10') and f.name.startswith('draft_'):
     parent=Path(j['parent10'])
     if parent.parent.resolve()==library.resolve():
      progress=readjson(parent/'progress.json')
      if isinstance(progress,dict) and progress.get('selected')==str(f):
       upfile=library/(parent.name+'_final')/'up.png'
       meta['up10']=str(upfile)
       meta['final10']=str(upfile.parent/'final.png')
   meta.update(file=str(f),time=datetime.datetime.fromtimestamp(m).strftime('%Y-%m-%d %H:%M:%S'),score=str(ratings.get(str(src),'')),stage=('成品' if f.name=='final.png' else '放大' if f.name=='up.png' else '细修' if f.name.startswith('repair_') else '底图') if local else 'ComfyUI')
   index.append(meta)
  except (OSError,ValueError,TypeError,KeyError,AttributeError):skipped+=1
 log('已索引 %d 张，跳过 %d 张'%(len(index),skipped))
 index.sort(key=lambda a:a['time'],reverse=True)
 with (out/'index.jsonl').open('w',encoding='utf8') as fp:
  for item in index:fp.write(json.dumps(item,ensure_ascii=False)+'\n')


def passes27():
 return runpy.run_path(str(Path(__file__).resolve().with_name('multipass27.py')))

def wai27():
 lib=passes27()
 stages=lib['settings'](cfg)
 post=cfg.get('post27','none')
 direct=cfg.get('direct18',False)
 if post not in ('none','up','krea','upkrea') or direct and post!='none':raise ValueError('放大或 KREA2 后期请使用本机 8188 服务')
 src=Path(cfg['source'])
 if not src.is_file() or str(src).startswith(('//','\\\\')):raise ValueError('请先选择本地底图')
 stop()
 photo=source84(src)
 size=lib["basis"](src,photo.size,digest16) if stages.start==3 else photo.size
 if cfg.get('hash27') and digest16(src)!=cfg['hash27']:raise ValueError('选中的图片已变化，请重新选择')
 carry84(src)
 carry16(src)
 mask=next((p for p in (out/'swap84/mask.png',out/'zones15/keep.png') if p.is_file()),None)
 if not mask and cfg.get('protected27'):raise RuntimeError('缺少原图保留记录，请回到原任务选择图片')
 data=out/'inputs27'
 data.mkdir()
 photo.save(data/'source.png')
 current=data/'source.png'
 if direct:
  engine=runpy.run_path(str(Path(__file__).resolve().with_name('engine18.py')))
  def finish(f,tag):
   composite84(f,tag)
   finish16(f,tag)
 else:
  connect()
  watch.start()
  probes=[lib['build'](cfg,i,size,'source.png','mask.png' if mask else None) for i in stages]
  preflight(probes)
 for i in stages:
  stop()
  tag='wai'+str(i)
  previous43=current
  graph=lib['build'](cfg,i,size,current.relative_to(out).as_posix(),mask.relative_to(out).as_posix() if mask else None)
  params=graph['11']['inputs']
  w,h=lib['dimensions'](size,cfg['wai27']['long'+str(i)])
  log('WAI V17 '+('二采' if i==2 else '三采')+' · %d × %d · %d 步 · 降噪 %d%% · 种子 %d'%(w,h,params['steps'],round(params['denoise']*100),params['seed']))
  if direct:
   opts=dict(mode='draft',width=w,height=h,count=1,seed=params['seed'],stage27=i)
   engine['direct'](opts,out,root,lambda:graph,log,source84,finish)
   current=out/(tag+'.png')
  else:
   graph['5']['inputs']['image']=upload(current)
   if mask:graph['8']['inputs']['image']=upload(mask)
   preflight([graph])
   current=run(graph,'13',tag)
  safe22['verify_png'](current,(w,h))
  from PIL import Image
  target43=source84(current)
  prev43=source84(previous43).resize(target43.size,Image.Resampling.LANCZOS)
  quality43=plus37()['metrics'](prev43,target43)
  atomic10(out/(tag+'.compare.json'),quality43)
  log('本轮与前一阶段 · 轮廓保留 %s%% · 亮度偏移 %+.2f'%(quality43['edge'],quality43['light']))
  atomic10(out/(tag+'.stage.json'),dict(stage=i,seed=params['seed'],denoise=params['denoise'],
            steps=params['steps'],width=w,height=h,basis=list(size),hash=digest16(current),protected=bool(mask)))
 if post=='none':
  if not direct and cfg.get('release10'):release10()
  return
 stop()
 cfg.update(seed=int(cfg.get('postSeed19',cfg['seed'])),width=w,height=h)
 enlarge=post in ('up','upkrea')
 if enlarge:
  w,h=lib['dimensions'](size,2560)
  cfg.update(width=w,height=h)
 if post!='up' and (not 0<cfg['denoise']<=1 or not 0<=cfg['seed']<2**64):raise ValueError('细化参数错误，WAI 图片已保存')
 log('WAI 采样完成 · '+('检查放大模型' if post=='up' else '检查 KREA2 与后期模型'))
 preflight(([up('')] if enlarge else [])+([] if post=='up' else [refine('')]))
 release10(owned=True)
 if enlarge:
  current=run(up(upload(current)),'5','up')
  if post=='up':
   if cfg.get('release10'):release10()
   return
  stop()
  release10(owned=True)
 final35(current)

def stylelib35():
 return runpy.run_path(str(Path(__file__).resolve().with_name('style35.py')))

def final35(source):
 if 'style35' not in cfg:return run(refine(upload(source)),'11','final')
 lib=stylelib35()
 plan=cfg['style35']
 photo=source84(source)
 alpha,layers=lib['prepare'](photo,plan,root,out,log,stop)
 stop()
 # Upload the exact oriented image used to compute the masks.
 folder=out/'style35'
 photo.save(folder/'input.png')
 paths={k:upload(folder/('layer_'+k+'.png')) for k in layers}
 graph=lib['extend'](refine(upload(folder/'input.png')),plan,paths)
 preflight([graph])
 def finish(raw):
  dst=out/'final.png'
  lib['publish'](photo,alpha,raw,dst)
  return dst
 return run(graph,'11','final',finish)

def series51():
 global cfg,out,job,_series_root51
 parent=out
 initial=cfg
 oldjob=job
 rows=cfg.get('tasks51')
 if not isinstance(rows,list) or not 1<=len(rows)<=16:raise ValueError('批量需要 1 至 16 个角色')
 jobs=[]
 engine=runpy.run_path(str(Path(__file__).resolve().with_name('engine18.py')))
 for row in rows:
  if not isinstance(row,dict) or row.get('mode')!='draft' or not row.get('direct18') or row.get('count')!=1 or not row.get('lock26'):
   raise ValueError('快速批量只接受单张本地换角任务')
  data=dict(row)
  for name in ('mask84','source'):
   if name in initial:data[name]=initial[name]
  if not data.get('mask84') or not data.get('source'):raise ValueError('缺少换角蒙版或底图')
  if str(data['source']).startswith(('//',chr(92)*2)):raise ValueError('只支持本机图片')
  if not Path(data['source']).is_file():raise ValueError('批量底图不可用')
  g=data['graph']
  for index,key,kind in [('1','ckpt_name','checkpoints'),('2','lora_name','loras'),('8','control_net_name','controlnet')]:
   path=g[index]['inputs'][key]
   folder=(root/'models'/kind).resolve()
   item=(folder/path).resolve()
   if folder not in item.parents or not item.is_file() or item.suffix.lower()!='.safetensors':raise ValueError('模型缺失或路径不符合本机配置 '+str(index))
  engine['check_job'](data)
  jobs.append(data)
 progress=parent/'series51.json'
 state={'total':len(jobs),'completed':[]}
 if progress.exists():raise ValueError('请为新批次使用独立目录')
 atomic10(progress,state)
 profile=os.environ.get('HUIJING_PROFILE20')
 _series_root51=parent
 try:
  os.environ['HUIJING_PROFILE20']='compact'
  runtime20['owned49'](parent,stop,log)
  for i,data in enumerate(jobs,1):
   if (parent/'stop').exists():raise InterruptedError('已停止后续角色')
   cfg=data;out=parent/('role%02d'%i);out.mkdir()
   job=out/'job.json'
   atomic10(job,data)
   state.update(active=i);atomic10(progress,state)
   log('角色 %d / %d · %s'%(i,len(jobs),Path(cfg['graph']['2']['inputs']['lora_name']).stem))
   if not check26():raise ValueError('换角参数缺失')
   engine['check_job'](cfg)
   prepare84()
   def build():
    g=graph84(draft())
    g['5']['inputs']['image']='pose28.png' if cfg.get('identity28') else 'canvas.png'
    g['30']['inputs']['image']='tone28.png' if cfg.get('identity28') else 'canvas.png'
    g['31']['inputs']['image']='cut.png'
    return g
   def finish(path,tag):
    composite84(path,tag)
    finish16(path,tag)
   def relay(line):
    if line.startswith('FILE '):line='FILE '+out.name+'/'+line[5:]
    log(line)
   engine['direct'](cfg,out,root,build,relay,source84,finish)
   f=out/'draft_01.png'
   state['completed'].append(dict(index=i,hash=digest16(f),sourceHash=digest16(cfg['source']),seed=cfg['seed']))
   state.pop('active',None);atomic10(progress,state)
   import gc
   gc.collect()
 except Exception as ex:
  state['error']=str(ex)[:400];atomic10(progress,state);raise
 finally:
  cfg=initial;out=parent;job=oldjob;_series_root51=None
  if profile is None:os.environ.pop('HUIJING_PROFILE20',None)
  else:os.environ['HUIJING_PROFILE20']=profile

def plus37():
 return runpy.run_path(str(Path(__file__).resolve().with_name('plus.py')))
def main():
 if cfg['mode']=='series51':return series51()
 if cfg['mode']=='lab37':return plus37()['lab'](cfg,out,globals())
 if 'style35' in cfg:
  stylelib35()['validate'](cfg['style35'])
  if cfg.get('source35') and digest16(cfg['source'])!=cfg['source35']:
   raise ValueError('底图已变化，请重新核对细化区域')
 if cfg['mode']=='preview35':
  source=cfg['source']
  carry84(source)
  carry16(source)
  preview=source84(source)
  if preview.width*preview.height>16000000:preview.thumbnail((2560,2560))
  stylelib35()['prepare'](preview,cfg['style35'],root,out,log,stop,True)
  return
 if cfg['mode']=='wai27':return wai27()
 if check26() and cfg.get('direct18'):
  if cfg.get('mode') not in ('draft','check'):raise ValueError("离线换角仅支持底图")
  engine=runpy.run_path(str(Path(__file__).resolve().with_name('engine18.py')))
  engine['check_job'](cfg)
  folder=prepare84()
  def build26():
   g=graph84(draft())
   g['5']['inputs']['image']='pose28.png' if cfg.get('identity28') else 'canvas.png'
   g['30']['inputs']['image']='tone28.png' if cfg.get('identity28') else 'canvas.png'
   g['31']['inputs']['image']='cut.png'
   return g
  def finish26(f,tag):
   composite84(f,tag)
   finish16(f,tag)
  return engine['direct'](cfg,out,root,build26,log,source84,finish26)
 if cfg.get('direct18'):
  engine=runpy.run_path(str(Path(__file__).resolve().with_name('engine18.py')))
  return engine['direct'](cfg,out,root,draft,log,source84,finish16)
 if cfg['mode']=='catalog':
  catalog10();return
 if cfg['mode']=='auto':
  flow10()
  return
 if cfg['mode']=='segment84':
  segment84()
  return
 if cfg['mode']=='skeleton':
  if cfg.get('zones15'):
   zones15()['build'](cfg,out,source84(cfg['source']))
   log('分区预览已生成')
   return
  if cfg.get('pad84'):
   from PIL import ImageOps
   folder=out/'swap84';folder.mkdir(exist_ok=True)
   frame=ImageOps.pad(source84(cfg['source']),(cfg['width'],cfg['height']),color=(127,127,127))
   frame.save(folder/'preview.png');cfg['source']=str(folder/'preview.png')
  if cfg.get('adaptive'):
   if not adaptive5(cfg['source']):raise RuntimeError('无法显示分区预览，生成时将使用普通中轮廓 0.45')
   return
  n=posemap(cfg['source'],out/'pose.png',cfg['width'],cfg['height'])
  log('已保留主体数 '+str(n))
  return
 auto17=cfg['mode']=='repair15' and cfg.get('repair15',{}).get('action') in ('face17','hand17')
 if auto17 and cfg.get('external') is not True:raise RuntimeError('Impact 细修仅连接已开启的本机 8188 服务')
 connect()
 mode=cfg['mode']
 if mode!='check':watch.start()
 if mode=='repair15':
  if auto17:
   image=source84(cfg['source'])
   g=zones15()['impact17'](cfg,image.size)
   preflight([g])
   dst=out/'repair15';dst.mkdir(exist_ok=True)
   image.convert('RGB').save(dst/'before.png')
   g['5']['inputs']['image']=upload(dst/'before.png')
   for i in range(cfg['repair15'].get('count',1)):
    stop()
    g['11']['inputs']['seed']=(int(cfg['seed'])+i)%2**64
    log('Impact 自动细修 · 所有命中区域 · 第 %d 张'%(i+1))
    result=run(g,'13','repair_%02d'%(i+1))
    from PIL import Image,ImageChops
    with Image.open(result) as edited:
     if edited.size!=image.size:raise ValueError('细修返回的图片尺寸异常')
     if not ImageChops.difference(image.convert('RGB'),edited.convert('RGB')).getbbox():
      log('本张没有像素变化，可能未检出目标，建议改用框选修复。')
   return
  g,dst=zones15()['repair'](cfg,out,source84(cfg['source']))
  preflight([g])
  for k,name in [('5','before.png'),('6','mask.png')]:g[k]['inputs']['image']=upload(dst/name)
  if '16' in g:g['16']['inputs']['image']=upload(dst/'inpaint.png')
  log('仅重绘选区，底图和蒙版保存在 repair15 目录')
  if '18' in g:g['18']['inputs']['image']=upload(dst/'reference.png')
  number=cfg['repair15'].get('count',1)
  if type(number)!=int or number not in (1,3):raise ValueError('局部修手可选 1 或 3 张')
  for i in range(number):
   stop()
   g['11']['inputs']['seed']=(int(cfg['seed'])+i)%2**64
   log('修手候选 %s / %s  Seed %s'%(i+1,number,g['11']['inputs']['seed']))
   run(g,'13','repair_%02d'%(i+1))
  return
 if mode not in ('check','draft','final','resume','up'):raise RuntimeError('未知任务')
 if mode in ('check','draft'):
  original20=copy.deepcopy(cfg)
  g=optional10(draft())
  if cfg.get('adaptive'):
   preflight([{'7':cfg['graph']['7']}])
  if cfg.get('mask84'):graph84(g)
  preflight([g]+([up(''),refine('')] if mode=='check' or (cfg.get('precheck10') and cfg.get('autoFinish',True)) else []))
  if cfg.get('zones15'):
   z=zones15()
   folder=z['build'](cfg,out,source84(cfg['source']))
   log('特写分区 · 轮廓 %.3f · 查看 zones15/preview.png'%g['9']['inputs']['strength'])
   if cfg.get('keep16'):log('已启用 %d 个原图保留区，仅应用于底图'%len(cfg['keep16']))
   if mode!='check':z['attach'](g,folder,upload)
  if mode=='check':return
  if cfg.get('mask84'):
   folder=prepare84()
   cfg['source']=str(folder/('pose28.png' if cfg.get('identity28') else 'canvas.png'))
   g['30']['inputs']['image']=upload(folder/'tone28.png' if cfg.get('identity28') else cfg['source'])
   g['31']['inputs']['image']=upload(folder/'cut.png')
  if cfg.get('adapter10'):g['40']['inputs']['image']=upload(cfg['source'])
  if cfg.get('pose83'):
   stop()
   log('本地 CPU 正在提取身体与手部姿势…')
   pose=out/'pose.png'
   n=posemap(cfg['source'],pose,cfg['width'],cfg['height'])
   log('保留 %s 个主体，骨架已保存至 pose.png'%n)
   stop()
   if cfg['pose83']=='both':
    g['20']['inputs']['image']=upload(pose)
    g['5']['inputs']['image']=upload(cfg['source'])
   else:g['5']['inputs']['image']=upload(pose)
  elif cfg.get('adaptive'):
   stop()
   if adaptive5(cfg['source']):
    log('分区轮廓已保存至 edges.png，已减弱头部与躯干内部线条')
    g['5']['inputs']['image']=upload(out/'edges.png')
   else:
    g['7']=copy.deepcopy(cfg['graph']['7'])
    g['9']['inputs'].update(image=['7',0],strength=.45,end_percent=.65)
    g['5']['inputs']['image']=upload(cfg['source'])
  elif cfg.get('canny') and not cfg.get('zones15'):g['5']['inputs']['image']=upload(cfg['source'])
  g['11']['inputs']['seed']=int(cfg['seed'])%2**64
  (out/'submitted_graph.json').write_text(json.dumps(g,ensure_ascii=False),encoding='utf-8')
  # Hash the submitted parameters before any branch rewrites source paths.
  saved=original20
  hashes=restore_prefix20(cfg['prefix20'],saved) if cfg.get('prefix20') else []
  for i in range(len(hashes),cfg['count']):
   stop()
   g['11']['inputs']['seed']=(cfg['seed']+i)%2**64
   log('候选 %s / %s  Seed %s'%(i+1,cfg['count'],g['11']['inputs']['seed']))
   file15=run(g,'13','draft_%02d'%(i+1))
   if cfg.get('precheck10') and file15:
    hashes.append(digest16(file15))
    atomic10(out/'done20.json',dict(key=identity20(saved),folder=str(out),files=hashes))
   if cfg.get('zones15') and file15:
    detection=z['detect'](file15,root,out)
    detection['note']=z['detector_note'](detection,cfg['portrait14'])
    atomic10(folder/(file15.stem+'_hands.json'),detection)
    log(detection['note'])
  if cfg.get('precheck10') or cfg.get('release10'):release10()
 else:
  preflight(([up('')] if mode!='resume' else [])+([refine('')] if mode!='up' else []))
  f=cfg['source']
  carry84(f)
  carry16(f)
  if runtime20['low20']() and mode!='resume':release10(owned=True)
  if mode!='resume':f=run(up(upload(f)),'5','up')
  if mode=='up' and cfg.get('release10'):release10()
  if mode!='up':
   stop()
   release10(owned=True)
   final35(f)
if __name__=='__main__':
 runtime20['offline22']()
 try:main();log('完成')
 except Exception as e:
  log('失败  '+('显存不足，请释放空闲模型或减小画幅。' if runtime20['is_oom20'](e) else '')+str(e));sys.exit(1)
 finally:
  if proc and proc.poll()==None:proc.terminate();proc.wait(timeout=15)


