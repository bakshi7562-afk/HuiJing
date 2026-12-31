"""RC19 regressions. Uses only temporary images and job records."""
import sys,runpy,json,tempfile
from pathlib import Path
from PIL import Image
base=Path(__file__).resolve().parent
def save(path,record):path.write_text(json.dumps(record),encoding='utf8')
def check(value,title):
 if not value:raise AssertionError(title)
 print('PASS',title)
with tempfile.TemporaryDirectory() as tmp:
 root=Path(tmp);lib=root/'works';lib.mkdir()
 job=root/'job.json';save(job,dict(mode='catalog',library=str(lib)))
 sys.argv=['local',str(job)]
 env=runpy.run_path(str(base/'local10.py'))
 def fixture(name,redraw):
  f=lib/name;f.mkdir()
  Image.new('RGB',(64,64)).save(f/'draft_01.png')
  data=dict(seed=91,mode='draft')
  if redraw:data['redraw18']=[[0,0,300,0,300,300]]
  save(f/'job.json',data)
 def catalog():
  env['catalog10']()
  return [json.loads(s) for s in (root/'index.jsonl').read_text('utf8').splitlines()]
 fixture('b',True)
 for i in range(3):
  if i:fixture('a' if i==1 else 'z',False)
  rows=catalog()
  check(len(rows)==i+1 and sum('手绘重绘区 1 个' in r['extensions17'] for r in rows)==1,'redraw order '+str(i))
  check(next(r for r in rows if '手绘重绘区' in r['extensions17'])['file']==str(lib/'b/draft_01.png'),'redraw matched '+str(i))

 cfg19=dict(reference='reference',counts19={'moon':1})
 z=runpy.run_path(str(base/'zones15.py'))
 score=runpy.run_path(str(base/'score13.py'))
 good=dict(file='single',seen19={'moon':1},rows=[[9,'a'] for _ in range(6)])
 bad=dict(file='double',seen19={'moon':2},rows=[[10,'a'] for _ in range(6)])
 unsure=dict(file='unknown',seen19={'moon':None},rows=good['rows'])
 ambiguous=dict(file='geometry',seen19={'moon':1},sky19=[[88,120],[250,35]],rows=good['rows'])
 ranked=score['ranked']([bad,unsure,ambiguous,good],cfg19)
 check(ranked[0]['file']=='single' and good['decision19']=='达标','correct count preferred over higher score')
 check(not bad['eligible'] and bad['decision19']=='未达标' and bad['quantityMismatch19'],'wrong count cannot auto finish')
 check(not unsure['eligible'] and unsure['decision19']=='待核对' and unsure['score']==good['score'],'unknown not marked wrong')
 check(ambiguous['decision19']=='待核对','pixel evidence alone is inconclusive')
 check(z['counts19']({'moon':True,'tray':7,'dog':1,'book':2})=={'book':2},'strict object schema')
 audit={'left':'yes','right':'unknown'}
 ob=dict(hands=1,side='left',marks=dict(x=500,y=460,span=200))
 test=Image.new('RGB',(520,480))
 seen=z['side19'](test,ob,audit,lambda *a:None,lambda *a:{'contact':'no'})
 check(seen=={'right':'no'} and audit['left']=='yes','recheck missing side only')
 audit={'left':'unknown','right':'no'}
 z['side19'](test,ob,audit,lambda *a:None,lambda *a:{'contact':'no'})
 check(audit['left']=='unknown','crop disagreement preserves uncertainty')
 def node(t,**kw):return {'class_type':t,'inputs':kw}
 g={'1':node('CheckpointLoaderSimple',ckpt_name='a.safetensors'),'2':node('LoraLoader',model=['1',0],lora_name='role.safetensors',strength_model=.68,strength_clip=.63),
    '3':node('CLIPTextEncode',text=' a, a '),'4':node('CLIPTextEncode',text='b'),'5':node('EmptyLatentImage',width=1536,height=864),
    '6':node('KSampler',model=['2',0],positive=['3',0],negative=['4',0],latent_image=['5',0],seed=9876,steps=24,cfg=4.8,denoise=1.0)}
 parsed=env['sampler19'](g)
 check(parsed['positive']==' a, a ' and parsed['negative']=='b' and parsed['weight19']=='0.68' and parsed['clip19']=='0.63' and parsed['resolution19']=='1536 × 864','known sampler and linked model')
 check(env['sampler19'](dict(g,other=g['6']))=={},'ambiguous samplers never mixed')
 for control in (0,4,9):
  path=base/('offline_k%d_draft.json'%control)
  if path.is_file():
   k=json.loads(path.read_text('utf-8-sig'))['graph']
   info=env['sampler19'](k)
   check(info.get('krea19')=='1' and info.get('positive')==k['3']['inputs'].get('text',k['3']['inputs'].get('prompt')),'KREA2 sampler and text '+str(control))
 f=lib/'post';f.mkdir();test.save(f/'final.png')
 save(f/'job.json',dict(mode='final',source=str(lib/'b/draft_01.png'),seed=9876))
 save(f/'final.json',g)
 meta=next(r for r in catalog() if r['stage']=='成品')
 check(meta['seed']=='91' and meta['post19_seed']=='9876' and meta['post19_cfg']=='4.8','different seeds on two stages')
