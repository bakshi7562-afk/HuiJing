"""CPU only. Optional argument is a local failing draft job. No network or GPU."""
from pathlib import Path
import numpy as np
import tempfile,json,runpy,sys,copy
root=Path(__file__).resolve().parent
example=Path(sys.argv[1]) if len(sys.argv)>1 else None
sys.argv=['local10.py',str(root/'offline_check.json')]
m=runpy.run_path(str(root/'local10.py'))['main'].__globals__
def check(ok,msg):
 assert ok,msg
 print('PASS',msg)
with tempfile.TemporaryDirectory() as tmp:
 out=Path(tmp);m.update(out=out,connect=lambda:None,log=lambda msg:None)
 frame=np.zeros((100,160,3),np.uint8)
 xy=np.zeros((133,2));xy[:,:]=[80,50];prob=np.ones(133)
 def detect(view):return None if view.shape==frame.shape else [[1]]
 def estimate(boxes,view):
  x=xy.copy();x[:]=[view.shape[1]/2,view.shape[0]/2];return [x],[prob]
 coords,scores=m['select5'](frame,detect,estimate,True)
 check(abs(coords[0][0,0]-80)<1 and abs(coords[0][0,1]-50)<1,'inverse mapping')
 def fake(route):
  t=route.split('/')[-1]
  req={k:[[v]] for node in m['cfg']['graph'].values() for k,v in node['inputs'].items() if k.endswith('_name')}
  return {t:{'input':{'required':req}}}
 graphs=[]
 m.update(api=fake,upload=lambda f:Path(f).name,run=lambda g,*a:graphs.append(copy.deepcopy(g)))
 if example:
  cfg=json.loads(example.read_text(encoding='utf-8-sig'))
  assert cfg['mode']=='draft' and cfg['adaptive']
  m.update(cfg=cfg);m['main']()
  check(len(graphs)==cfg['count'] and (out/'edges.png').exists() and '7' not in graphs[0],'real input adaptive graph')
  check([g['11']['inputs']['seed'] for g in graphs]==list(range(cfg['seed'],cfg['seed']+cfg['count'])),'seed sequence')
 cfg=json.loads((root/'offline_check.json').read_text(encoding='utf-8-sig'))
 cfg.update(mode='draft',count=1,adaptive=True,canny=True,pose83='',source='ref.png')
 def weak(*args):raise m['WeakPose']('weak')
 graphs.clear();m.update(cfg=cfg,posemap=weak,posefiles=lambda:None)
 m['main']();g=graphs[0]
 check(g['9']['inputs']['image']==['7',0] and g['9']['inputs']['strength']==.45 and g['5']['inputs']['image']=='ref.png' and (out/'fallback.txt').exists(),'medium fallback')
 graphs.clear()
 def fail(*args):raise RuntimeError('missing component')
 m['posemap']=fail
 try:m['main']();raise AssertionError()
 except RuntimeError as e:check(not graphs and str(e)=='missing component','errors propagate')
 cfg.update(adaptive=False,pose83='pose');m.update(posemap=weak,preflight=lambda g:None)
 try:m['main']();raise AssertionError()
 except m['WeakPose']:check(not graphs,'explicit pose stops')

