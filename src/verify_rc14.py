"""Offline portrait checks, including a real two-batch queue with a mock renderer."""
import runpy,sys,tempfile,json,copy
from pathlib import Path
from PIL import Image
here=Path(__file__).resolve().parent
policy=runpy.run_path(str(here/'score13.py'))
p=policy['portrait']
def check(ok,msg):
    if not ok:raise AssertionError(msg)
    print("PASS",msg)
face=dict(left_eye=[310,470,458,600],right_eye=[559,367,690,500],mouth=[488,699,583,762],face=[295,210,725,888])
def sample(points=face,**changes):
    answers=[points,dict(hands=1,boxes=[[337,709,517,1000]],cheek=1),
        {'位置':'画面左','动作':'轻触','眼睛':'睁眼','嘴':'微笑','可见手数':1},
        dict(eyes='open',mouth='smile',gaze='viewer',torso='absent')]
    for i,data in changes.items():answers[int(i)]=data
    return p['measure'](lambda q:json.dumps(answers.pop(0)))
a=sample()
check(a['shot']=='extreme' and a['marks']==dict(x=504,y=484,chin=888,span=240),'two eyelids, mouth, chin')
check(a['contact']=='touch' and a['side']=='left' and a['hands']==1,'one visible hand at lower cheek')
check(a['eyes']=='open' and a['mouth']=='smile' and a['gaze']=='viewer','expression and gaze')
for i,invalid in enumerate([dict(face=None),dict(face=[10,30,999,1005]),dict(left_eye=[False,3,10,80]),dict(mouth=[440,90,560,132]),dict(right_eye=face['left_eye']),dict(left_eye=''),dict(face=[500,500,500,800])]):
    check(not sample(dict(face,**invalid)),'invalid or occluded landmarks '+str(i))
check(p['query'](lambda q:'{"x":1,"x":3}','')=={},'duplicate evidence')
check(not p['measure'](lambda q:'not json'),'absent measurements')
check('shot' not in sample(**{'3':dict(eyes='closed',torso='visible')}),'classifier cannot override visible torso')
check('eyes' not in sample(**{'3':dict(eyes='closed')}),'conflicting eyelids')
check('contact' not in sample(**{'1':dict(hands=1,boxes=[[337,450,517,1000]],cheek=1)}),'no pressure inference from a high palm')
check('side' not in sample(**{'1':dict(hands=1,boxes=[[600,750,780,1000]],cheek=1)}),'screen direction disagreement')
check('hands' not in sample(**{'1':dict(hands=0,boxes=[],cheek=0)}),'hand count disagreement')
check('hands' not in sample(**{'1':dict(hands=2,boxes=[[330,700,520,999]]*2,cheek=2)}),'duplicate hand')
check('hands' not in sample(**{'1':dict(hands=True,boxes=[[330,700,520,999]],cheek=1)}),'boolean is not a hand')
target={k:v for k,v in a.items() if k!='shot'}
cfg=dict(reference='ref',role='hair',portrait14=target)
def scored(obs):
    item=dict(rows=[[10,'yes'] for _ in range(6)],observed14=obs,file='demo')
    policy['assess'](item,cfg)
    return item
check(scored(a)['eligible'],'matching portrait')
for k,val in dict(eyes='closed',mouth='pout',gaze='away',hands=2,contact='support',side='right',marks=None).items():
    item=scored(dict(a,**{k:val}))
    check(not item['eligible'] and item['checks14'],'high base score cannot bypass '+k)
check(not scored({})['eligible'],'missing observation blocks fast finish')
for key,change in [('position',dict(x=398)),('position',dict(y=392,chin=796)),('size',dict(chin=640)),('chin',dict(y=460,chin=800))]:
    item=scored(dict(a,marks=dict(a['marks'],**change)))
    check(key in item['checks14'] and item['score']==88,'bounded '+key+str(change))
check('span' in scored(dict(a,marks=dict(a['marks'],span=140)))['checks14'],'eye separation')
check(scored(dict(a,marks=dict(a['marks'],x=574)))['eligible'],'offset boundary')
check(scored(dict(a,marks=dict(a['marks'],x=575)))['eligible']==False,'offset over limit')
bad=dict(a,marks=dict(x=416,y=352,span=119,chin=520),hands=2)
row=scored(bad)
check(not row['eligible'] and row['score']==79,'reject small face with extra hand despite high total')
row['eligible']=True;row['score']=100;row['checks14']={}
check(not policy['ranked']([row],cfg)[0]['eligible'],'restored data recomputed')
sys.argv=['local10.py',str(here/'offline_check.json')]
g=runpy.run_path(str(here/'local10.py'))['flow10'].__globals__
base=copy.deepcopy(g['cfg'])
base.update(cfg,mode='auto',canny=True,adjust14=True,count=1,retry=1,seed=42,autoFinish=False)
base['graph']['9']['inputs']['strength']=.45
for k,v in dict(canny=False,adjust14=False,turbo4=True,pose83='both',mask84='m',depth10=True,adapter10=True,adaptive=True).items():
    task=copy.deepcopy(base);task[k]=v
    p['retry'](task,[row])
    check('correction14' not in task,'preserve '+k)
for obs in [a,{},dict(a,contact=None)]:
    task=copy.deepcopy(base)
    p['retry'](task,[scored(obs)])
    check('correction14' not in task,'no turn-up on missing or passing observations '+str(len(obs)))
task=copy.deepcopy(base)
task['graph']['9']['inputs']['strength']=.25
for expected in (.45,.65,.65):
    p['retry'](task,[row])
    check(task['graph']['9']['inputs']['strength']==expected,'accumulate only to strong '+str(expected))
with tempfile.TemporaryDirectory() as tmp:
    root=Path(tmp)
    model=root/'models/text_encoders/qwen3vl_4b_fp8_scaled.safetensors'
    model.parent.mkdir(parents=True);model.touch()
    picture=root/'ref.png';Image.new('RGB',(96,54)).save(picture)
    out=root/'workflow';out.mkdir()
    fake=root/'local7.py'
    fake.write_text('''from pathlib import Path
from PIL import Image
import sys
Image.new("RGB",(96,54)).save(Path(sys.argv[1]).parent/"draft_01.png")
''')
    (out/'judge10.py').write_text('''import sys,json
from pathlib import Path
path=Path(sys.argv[1])
task=json.loads(path.read_text(encoding="utf8"))
assert task['portrait14']['eyes']=='open'
obs='''+repr(bad)+''' if path.parent.name.endswith("0") else '''+repr(a)+'''
item=dict(file=task['files'][0],rows=[[10,'ok']]*6,observed14=obs,seen19=task.get('counts19',{}))
(path.parent/'scores.json').write_text(json.dumps([item]))
''')
    base.update(reference=str(picture),source=str(picture))
    g.update(root=root,out=out,cfg=base,__file__=str(fake),log=lambda s:None)
    g['flow10']()
    first=json.loads((root/'workflow_draft0/job.json').read_text(encoding='utf8'))
    second=json.loads((root/'workflow_draft1/job.json').read_text(encoding='utf8'))
    state=json.loads((out/'progress.json').read_text(encoding='utf8'))
    check(first['graph']['9']['inputs']['strength']==.45 and second['graph']['9']['inputs']['strength']==.65,'actual retry graph')
    check(json.loads(second['preset10'])[2]=='3' and json.loads(json.loads(second['plan10'])[-1].split(':',1)[1])[2]=='3','retry preset and replay')
    check(base['graph']['9']['inputs']['strength']==.45 and 'correction14' not in base,'base job untouched')
    check(state['stage']=='完成' and state['selected_seed']==43 and len(state['runs'])==2,'only corrected candidate can win')
    check((root/'workflow_draft0/draft_01.png').exists(),'original draft retained')

