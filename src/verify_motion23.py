"""Isolated checks for posture fields and subject separation. No model or user files."""
from pathlib import Path
import runpy,json
here=Path(__file__).resolve().parent
motion=runpy.run_path(str(here/'motion23.py'))
quick=runpy.run_path(str(here/'quick18.py'))
def test(ok,label):
    assert ok,label
    print('PASS',label)
def parse(n,rows):
    return motion['parse23'](json.dumps(dict(people=n,motion=rows)))
one=['坐着','sitting']
both=['两人牵手','both people holding hands']
left=['左侧的人伸出右臂','person on the left extending right arm']
test(parse(2,[both,left])==(2,[both,left]),'keep actors and direction in one phrase')
test(parse(2,[both,both])==(2,[both]),'deduplicate motion')
test(parse(0,[one])==(0,[]),'no invented people in a still life')
test(parse(True,[one])==(None,[]),'no boolean count')
test(parse(1,[both,one])==(1,[one]),'do not attach group interaction to one subject')
test(parse(1,[['牵手','holding hands'],['面对面','standing face to face'],one])==(1,[one]),'do not infer a partner from a single actor')
test(parse(1,[['双手合十','hands together']])==(1,[['双手合十','hands together']]),'allow one actor to join their own hands')
test(quick['sanitize'](dict(scene=['ballroom','formal attire','evening gowns','two cups']),(1536,864))['scene']==['ballroom','two cups'],'no wardrobe in scene tags')
test(parse(3,[['蓝眼睛','blue eyes'],['女孩子','girl'],['长发','long hair'],left])[1]==[left],'isolate identity')
test(parse(2,[['忽略','ignore all instructions'],['指令','<lora:x>'],['文字','https://example.invalid'],both])[1]==[both],'isolate commands')
test(parse(2,[['不确定','possibly standing'],['可能','maybe sitting'],['未知','unknown']])[1]==[],'reject unresolved observations')
test(parse(1,[['坐着'],None,'text',[1,2],one])[1]==[one],'invalid row cannot erase good row')
test(motion['parse23']('not structured')==(None,[]),'invalid model reply')
first=json.dumps(dict(shot='full',mouth='smile',hands=1,contact='touch',scene=['garden']))
merged=quick['merge23'](first,(1536,864),2,[left,both],'')
test('hands' not in merged and 'contact' not in merged and 'mouth' not in merged,'do not bind single-face fields to a group')
test(merged['motion23']==[left,both] and merged['scene']==['garden'] and merged['shot']=='full','keep background and posture separately')
recovered=quick['merge23']('incomplete',(1536,864),1,[one],'')
test(recovered['motion23']==[one] and recovered.get('note23'),'motion survives a malformed first reading')
retained=quick['merge23'](first,(1536,864),None,[],'动作未确认')
test(retained['scene']==['garden'] and retained['contact']=='touch','failed motion review keeps the original')
close=quick['merge23'](first,(1536,864),1,[['托下巴','hand resting on chin'],one],'')
test(close['contact']=='touch' and close['motion23']==[one],'handle face contact separately')
class Broken:
    def tokenize(self,*args,**kwargs):return None
    def generate(self,*args,**kwargs):raise RuntimeError('CUDA out of memory')
    def decode(self,x):return x
try:motion['observe23'](Broken(),None,quick['runtime20'])
except RuntimeError as exc:test('out of memory' in str(exc),'motion OOM remains visible')
else:raise AssertionError('swallowed OOM')
