"""CPU-only. Run --test6 first. Optional local reference path(s) exercise DWPose without a ComfyUI server."""
from pathlib import Path
import sys,runpy,tempfile,json
import numpy as np
from PIL import Image
root=Path(__file__).resolve().parent
examples=sys.argv[1:]
sys.argv=['local10.py',str(root/'offline_check.json')]
m=runpy.run_path(str(root/'local10.py'))['main'].__globals__
cfg=m['cfg']
cfg.update(adaptive=True,canny=True,pose83='',width=1536,height=864)
def check(ok,label):
 assert ok,label
 print('PASS',label)
with tempfile.TemporaryDirectory() as tmp:
 dest=Path(tmp)
 m['out']=dest
 original=m['posefiles']
 m['posefiles']=lambda:None
 graph=m['draft']()
 check('7' not in graph and graph['9']['inputs']['image']==['6',0],'avoid double edges')
 check(graph['11']['inputs']['positive']==['9',0] and graph['11']['inputs']['negative']==['9',1],'sampler wiring')
 check(graph['9']['inputs']['strength']==.64 and '20' not in graph,'single control')
 m['posefiles']=original
 frame=np.zeros((256,384,3),np.uint8)
 frame[:,::12]=255
 joints=np.zeros((133,2),np.float32);prob=np.zeros(133,np.float32)
 try:m['adaptive_edges'](frame,joints,prob,dest/'edges.png');raise AssertionError()
 except RuntimeError:check(not (dest/'edges.png').exists(),'low confidence')
 joints[:7]=[(188,85),(170,80),(205,80),(155,86),(220,86),(125,165),(250,165)]
 prob[:7]=1
 m['adaptive_edges'](frame,joints,prob,dest/'edges.png')
 edge=np.asarray(Image.open(dest/'edges.png'))
 check(edge[72:90,165:210].max()<32 and edge[72:90,:50].max()>200,'head attenuation')
 joints[91:95]=[(165,80),(204,80),(204,90),(165,90)]
 prob[91:95]=1
 m['adaptive_edges'](frame,joints,prob,dest/'edges.png')
 check(np.asarray(Image.open(dest/'edges.png'))[81:89,167:203].max()>200,'hand near face')
 for src in examples:
  m['posemap'](src,dest/'pose.png',1536,864)
  with Image.open(dest/'edges.png') as im:check(im.size==(1536,864) and im.getbbox(),'local reference '+Path(src).name)

