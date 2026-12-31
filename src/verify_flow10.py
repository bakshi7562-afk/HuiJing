"""Offline integration tests. Mock image generation and ranking live in temporary child processes."""
from pathlib import Path
import sys, json, runpy, tempfile, copy
from PIL import Image
folder=Path(__file__).resolve().parent
sys.argv=['local10.py',str(folder/'offline_draft.json')]
m=runpy.run_path(str(folder/'local10.py'))['flow10'].__globals__
def check(value,title):
 if not value:raise AssertionError(title)
 print('PASS',title)
fake=r'''
from pathlib import Path
import json,sys
from PIL import Image
job=Path(sys.argv[1])
d=job.parent
cfg=json.loads(job.read_text(encoding='utf8'))
mode=cfg['mode']
if mode=='draft':
 for n in range(cfg['count']):
  f=d/('draft_%02d.png'%(n+1));Image.new('RGB',(120,68)).save(f);print('FILE '+f.name)
 if 'late_stop' in d.name:raise RuntimeError('stop after saving all images')
elif mode=='judge':
 def marks(n):
  role,body,clean=(10,2,10) if n==0 else ((7,8,8) if d.name.endswith('0') else (9,9,7))
  return [[v,'ok'] for v in [role,None,None,body,None,clean]]
 scores=[{'file':v,'score':(76 if n==0 else (74 if d.name.endswith('0') else 88)),'rows':marks(n)} for n,v in enumerate(cfg['files'])]
 if 'invalid' in d.name:scores=[]
 (d/'scores.json').write_text(json.dumps(scores))
elif mode=='final':
 if 'failure' in d.name:raise RuntimeError('mock failure')
 Image.new('RGB',(cfg['width'],cfg['height'])).save(d/'final.png')
'''
with tempfile.TemporaryDirectory() as t:
 root=Path(t)
 weights=root/'models/text_encoders/qwen3vl_4b_fp8_scaled.safetensors';weights.parent.mkdir(parents=True);weights.touch()
 script=root/'fake10.py';script.write_text(fake)
 m.update(root=root,__file__=str(script),log=lambda s:None)
 retry=m['draft_record10'](m['cfg'],777,root)
 plan=json.loads(retry['plan10'])
 check(json.loads(plan[4])[31]==json.loads(retry['preset10'])[7]==json.loads(plan[-1].split(':',1)[1])[7]=='777','batch replay metadata')
 base=copy.deepcopy(m['cfg']);base.update(mode='auto',threshold=82,retry=1,role='hair',standards=[],reference='',seed=100,count=2,plan10='test',preset10='test')
 def setup(name,**opts):
  out=root/name;out.mkdir();(out/'judge10.py').write_text(fake)
  m.update(out=out,cfg=dict(base,**opts));return out
 def status(d):return json.loads((d/'progress.json').read_text(encoding='utf8'))
 def fails(d):
  try:m['flow10']()
  except RuntimeError:return status(d)['stage'].startswith('已暂停')
  return False
 d=setup('complete');m['flow10']();s=status(d)
 check(s['stage']=='完成' and Path(s['final']).is_file(),'end to end')
 check([x['seed'] for x in s['runs']]==[100,102],'retry advances seeds')
 check(s['score']==88 and s['selected'].endswith('draft_02.png'),'reject broken limbs despite high score')
 check(json.loads((root/'complete_final/job.json').read_text())['width']==2560,'long edge')
 check(json.loads((root/'complete_draft1/job.json').read_text())['graph']['11']['inputs']['seed']==102,'retry graph seed')
 check(s['selected_seed']==103 and json.loads((root/'complete_final/job.json').read_text())['seed']==103,'winner seed to refine')
 check(m['cfg']['graph']['11']['inputs']['seed']==31415,'parent graph unchanged')
 d=setup('separate19',threshold=70,postSeed19='9007199254741123',detail='x, x',neg='y, y');m['flow10']()
 final19=json.loads((root/'separate19_final/job.json').read_text('utf8'))
 check(status(d)['selected_seed']==101 and final19['seed']==9007199254741123 and final19['detail']=='x, x' and final19['neg']=='y, y','separate refinement seed without changing draft seed')
 d=setup('wrap',threshold=70,seed=2**64-1);m['flow10']()
 check(status(d)['selected_seed']==0,'uint64 wrap')
 prev=setup('late_stop',threshold=70)
 check(fails(prev) and 'pending' in status(prev),'stop after completed batch')
 d=setup('retry_previous',threshold=70,resume10=str(prev));m['flow10']()
 check(status(d)['selected_seed']==101 and not (root/'retry_previous_draft0').exists(),'reuse all completed images')
 d=setup('manual',autoFinish=False,threshold=70);m['flow10']()
 check('final' not in status(d) and len(status(d)['runs'])==1,'choose only')
 d=setup('invalid');check(fails(d) and not (root/'invalid_draft1').exists(),'no rating stops')
 d=setup('limit',threshold=99,retry=0);check(fails(d) and len(status(d)['runs'])==1,'retry cap')
 d=setup('failure',threshold=65);check(fails(d) and Path(status(d)['selected']).is_file(),'recover candidate on refine failure')
 prev=d;d=setup('resumed',threshold=65,resume10=str(prev));m['flow10']()
 check(status(d)['stage']=='完成' and not (root/'resumed_draft0').exists(),'resume without regenerating')
 check(json.loads((root/'resumed_final/job.json').read_text())['seed']==101,'resumed final uses winner seed')
 d=setup('cancel');(d/'stop').touch();check(fails(d) and not (root/'cancel_draft0').exists(),'stop before launch')
 d=setup('missing');weights.unlink();check(fails(d) and not (root/'missing_draft0').exists(),'missing judge')
 m['cfg'].update(library=str(root),includeOutput=False)
 m['catalog10']();index=[json.loads(x) for x in (d/'index.jsonl').read_text(encoding='utf8').splitlines()]
 item=next(x for x in index if x['stage']=='成品' and 'complete_final' in x['file'])
 check(item['draft'].endswith('draft_02.png') and float(item['score'])==88,'final lineage')
 check(item['seed']=='103','actual selected seed')
 check(item['job'].endswith('complete_draft1'+str(Path('/'))+'job.json') or Path(item['job']).parent.name=='complete_draft1','replay lineage')
 m['cfg'].update(depth10=True)
 try:m['optional10'](m['cfg']['graph']);raise AssertionError()
 except RuntimeError:check(True,'missing depth blocked')
 m['cfg'].update(depth10=False,adapter10=True)
 try:m['optional10'](m['cfg']['graph']);raise AssertionError()
 except RuntimeError:check(True,'missing adapter blocked')
 m['cfg'].update(release10=True);m['api']=lambda route:{'queue_running':[1]}
 try:m['release10']();raise AssertionError()
 except RuntimeError:check(True,'busy server protected')



