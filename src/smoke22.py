"""Small, platform-independent suite. Synthetic SDXL graph and mocked generation only."""
import json,sys,shutil,tempfile,subprocess,os
from PIL import Image
from pathlib import Path
here=Path(__file__).resolve().parent
def node(kind,**inputs):return dict(class_type=kind,inputs=inputs)
graph={
 '1':node('CheckpointLoaderSimple',ckpt_name='waiIllustriousSDXL_v170.safetensors'),
 '3':node('CLIPTextEncode',text='night sky',clip=['1',1]),
 '4':node('CLIPTextEncode',text='noise',clip=['1',1]),
 '5':node('LoadImage',image='ref.png'),
 '6':node('ImageScale',image=['5',0],width=1536,height=864,crop='center',upscale_method='lanczos'),
 '7':node('Canny',image=['6',0],low_threshold=.35,high_threshold=.75),
 '8':node('ControlNetLoader',control_net_name='controlnet-canny-sdxl-1.0-fp16.safetensors'),
 '9':node('ControlNetApplyAdvanced',image=['7',0],control_net=['8',0],positive=['3',0],negative=['4',0],vae=['1',2],strength=.45,start_percent=0,end_percent=.65),
 '10':node('EmptyLatentImage',width=1536,height=864,batch_size=1),
 '11':node('KSampler',seed=31415,steps=30,cfg=4,model=['1',0],latent_image=['10',0],positive=['9',0],negative=['9',1],sampler_name='dpmpp_2m',scheduler='karras',denoise=1),
 '12':node('VAEDecode',samples=['11',0],vae=['1',2]),
 '13':node('SaveImage',images=['12',0],filename_prefix='smoke'),
 '14':node('SaveImage',images=['7',0],filename_prefix='edges')}
preset=json.dumps(['waiIllustriousSDXL_v170.safetensors','1536 × 864','2','2','30','4','23','31415'])
plan=json.dumps(['','','','@05',json.dumps(['']*42),'@drawRC10:'+preset])
fixture=dict(graph=graph,threshold=72,seed=31415,count=2,width=1536,height=864,plan10=plan,preset10=preset,detail='refine',neg='noise',denoise=.23,external=True,role='',name10='',reference='',source='',standards=[],pose83='',adaptive=False)
manifest=json.loads((here/'regression22.json').read_text('utf-8-sig'))
tests=manifest['portable']
additional=manifest['additional']
known=set(tests)|set(additional)
found={p.stem for p in here.glob('verify*.py')}
if known!=found or len(tests)<13 or len(known)<21 or set(tests).intersection(additional):
 raise SystemExit('Regression manifest mismatch: '+str(sorted(known^found)))
print('Portable suites',len(tests),'Additional suites not run here:',', '.join(additional),flush=True)
with tempfile.TemporaryDirectory() as d:
 root=Path(d)
 for p in here.glob('*.py'):shutil.copyfile(p,root/p.name)
 Image.new('RGB',(64,36),'grey').save(root/'demo7.png')
 for name in ('final','up','resume'):
  (root/('offline_'+name+'.json')).write_text(json.dumps(dict(fixture,mode=name,source=str(root/'demo7.png'),width=2560,height=1440)),encoding='utf8')
 for name in ('draft','check'):
  (root/('offline_'+name+'.json')).write_text(json.dumps(dict(fixture,mode=name,canny=name=='check')),encoding='utf8')
 success=0;errors=[]
 for t in tests:
  result=subprocess.run([sys.executable,'-I','-B','-X','utf8',str(root/(t+'.py'))],cwd=root,env=dict(os.environ,PYTHONUTF8='1'),capture_output=True,encoding='utf8',timeout=100)
  passes=sum(s.startswith('PASS ') for s in result.stdout.splitlines())
  if result.returncode or passes<tests[t] or any(line.startswith('FAIL') for line in result.stdout.splitlines()):
   errors.append(t)
   print(t,'FAIL',passes,'of at least',tests[t],result.stderr[-530:],result.stdout[-145:])
  else:print(t,'PASS',passes);success+=passes
 print('Passed checks',success, 'Failed modules',errors)
 if errors:sys.exit(1)
