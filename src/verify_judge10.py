"""Simulate only the model response, keep actual PIL layout, prompts, parsing and report I/O."""
from pathlib import Path
import runpy,sys,tempfile,types,contextlib,json
from PIL import Image
root=Path(__file__).resolve().parent
j=runpy.run_path(str(root/'judge10.py'))
def check(ok,s):
 if not ok:raise AssertionError(s)
 print('PASS',s)
class Fake:
 missing=False
 def tokenize(self,prompt,image):return prompt
 def decode(self,raw):return raw
 def generate(self,prompt,**kw):
  if prompt.startswith('Locate'):return '{"face":[100,100,500,500]}'
  if '只核对' in prompt:return '1|NA|unknown' if self.missing else '1|9|标准图接近'
  return '\n'.join('%s|8|ok'%i for i in range(1,7))
model=Fake()
sd=types.SimpleNamespace(load_clip=lambda **kw:model,CLIPType=types.SimpleNamespace(KREA2=2))
sys.modules['comfy']=types.SimpleNamespace(sd=sd)
sys.modules['comfy.sd']=sd
sys.modules['torch']=types.SimpleNamespace(inference_mode=contextlib.nullcontext,from_numpy=lambda x:x,cuda=types.SimpleNamespace(is_available=lambda:False))
with tempfile.TemporaryDirectory() as td:
 p=Path(td)
 for name in ('s1','s2','ref','output'):Image.new('RGB',(64,64),'grey').save(p/(name+'.png'))
 f=p/'job.json'
 task=dict(role='',reference=str(p/'ref.png'),files=[str(p/'output.png')],standards=[str(p/'s1.png'),str(p/'s2.png')])
 def evaluate():
  f.write_text(json.dumps(task),encoding='utf8')
  sys.argv=['judge10.py',str(f)]
  j['main']()
  return json.loads((p/'scores.json').read_text(encoding='utf8'))[0]
 result=evaluate()
 check(len(result['identity'])==2,'two role comparisons')
 check(result['score']==83,'30 percent identity')
 model.missing=True
 check(evaluate()['score'] is None,'missing identity prevents selection')
 task.update(standards=[],role='green hair')
 check(evaluate()['score']==80,'fallback role text')
 task.update(reference='',role='')
 check(evaluate()['score']==80,'no reference skips irrelevant criteria')

