"""Test construction only. Placeholder file names, no model execution."""
import tempfile,sys,runpy,json
from pathlib import Path
base=Path(__file__).resolve().parent
sys.argv=['local10.py',str(base/'offline_check.json')]
m=runpy.run_path(str(base/'local10.py'))['main'].__globals__
def check(ok,s):
 if not ok:raise AssertionError(s)
 print('PASS',s)
with tempfile.TemporaryDirectory() as tmp:
 root=Path(tmp);m.update(root=root)
 for f in ('models/controlnet/depth-xl.safetensors','custom_nodes/comfyui_controlnet_aux/ckpts/depth-anything/Depth-Anything-V2-Small/depth_anything_v2_vits.pth','models/ipadapter/ip-adapter_sdxl.safetensors','models/clip_vision/vision.safetensors'):
  file=root/f;file.parent.mkdir(exist_ok=True,parents=True);file.touch()
 m['cfg'].update(canny=True,depth10=True)
 g=m['optional10'](m['draft']())
 check(g['7']['class_type']=='DepthAnythingV2Preprocessor' and g['7']['inputs']['ckpt_name']=='depth_anything_v2_vits.pth','depth preprocessing')
 check(g['8']['inputs']['control_net_name']=='depth-xl.safetensors','depth model')
 m['cfg'].update(canny=False,depth10=False,adapter10=True)
 g=m['optional10'](m['draft']())
 check(g['11']['inputs']['model']==['42',0] and g['42']['inputs']['image']==['40',0],'style image')
 check(g['41']['inputs']['model']==m['cfg']['graph']['11']['inputs']['model'],'retain LoRA')
 check(all(x[0] in g for v in g.values() for x in v['inputs'].values() if isinstance(x,list)),'no dangling nodes')
 m['api']=lambda route:{'IPAdapterAdvanced':{'input':{'required':{'unsupported':['INT']}}}}
 try:m['preflight']([{'1':g['42']}]);raise AssertionError()
 except RuntimeError:check(True,'incompatible node rejected')

