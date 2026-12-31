"""Model-independent geometry, guard and workflow checks. No network and no real render."""
from pathlib import Path
import json,sys,runpy,tempfile,base64,io
from unittest.mock import patch
import numpy as np
from PIL import Image

here=Path(__file__).resolve().parent
lib=runpy.run_path(str(here/'selective29.py'))
def ok(v,label):
    assert v,label
    print('PASS',label)
def reject(fn,label):
    try:fn()
    except (ValueError,RuntimeError):ok(True,label);return
    raise AssertionError(label)
u8=lib['u8']
box=lib['box']
h,w=220,360
old=np.zeros((h,w),bool);old[45:190,110:215]=True
new=old.copy();new[55:91,91:110]=True;new[109:144,110:126]=False
peer=np.zeros_like(old);peer[50:192,220:248]=True
scenery=np.full((h,w,3),211,np.uint8)
scenery[lib['transform'](old,1,-.1,-.09)]=91
scenery[old]=[126,60,80]
im=Image.fromarray(scenery)
mask=box(old|new,2)
ok(lib['same_person'](old,[peer]) is None,'reject another person')
ok(lib['same_person'](old,[peer,new]) is new,'match by overlap not instance order')
bad=old.copy();bad[46:82,110:118]=False
selection,veto,scales=lib['fuse'](im,bad,[[peer,old],[old]],[peer])
ok(scales==3 and selection[60,112],'recover a missing side from the two other scales')
ok(not (selection&peer).any(),'protect adjacent people')
ok(lib['fuse'](im,old,[],[])[2]==1,'single-scale fallback')
rows=[[117,79,151,111,.87,0],[118,81,151,111,.91,0],[155,70,187,100,.85,0],[8,9,42,50,.95,0]]
hands=lib['distinct_hands'](rows,old)
ok(len(hands)==2 and hands[0][0]==116,'deduplicate hand and ignore distant hand')
raw=lib['hints'](hands,(109,130,177,200),im.size)
ok(lib['read_hints'](raw,im.size)==(hands,(109,130,177,200)),'valid normalized geometry')
reject(lambda:lib['read_hints']('{"hands":[[20,20,10,10]]}',im.size),'invalid hand shape rejected')
reject(lambda:lib['read_hints']('{"hands":[[20,20,10001,50]]}',im.size),'out-of-bounds values rejected')
palm=np.zeros_like(old);palm[110:150,200:240]=True
body=np.zeros_like(old);body[110:150,88:200]=True
body[110:150,181:189]=False
xy=np.zeros((17,2));xy[7]=[105,130];xy[9]=[207,130]
prob=np.zeros(17);prob[[7,9]]=.9
bounds=[(200,110,240,150)]
y=lib['link_arms']
guard=np.zeros_like(old)
fixed,links=y(body,bounds,palm,guard,(xy,prob))
ok(links==1 and fixed[130,185],'bridge supported short forearm gap')
ok(not fixed[palm].any(),'palms cannot be overwritten by arm path')
guard[:,182:184]=True
blocked,links=y(body,bounds,palm,guard,(xy,prob))
ok(links==0 and not blocked[guard].any(),'do not cross a prop')
ok(not y(body,bounds,palm,guard&False,(xy,prob*.1))[0][130,185],'do not guess an uncertain elbow')
ok(not y(body,bounds,palm,guard&False)[0][130,185],'no invented arm without pose')
prop=np.zeros_like(old);prop[113:176,144:174]=True
result,layer,_=lib['finish_selection'](im,old,peer,bounds,palm,(144,113,174,176),prop,False,False,True,(xy,prob))
ok(not result[prop|peer|palm].any() and np.array_equal(prop,layer),'final guard wins after morphology')
white=Image.new('RGB',im.size,'white')
ok(not lib['candles'](white,(100,122,225,213)).any(),'blank wall is not a candle')
p=lib['shadow_delta']
ok(p(im,mask,old,old)[0] is None,'no change where silhouettes coincide')
ok(p(white,mask,old,new)[0] is None,'skip when no shadow')
ok(p(im,mask,old,peer)[0] is None,'skip unrelated target')
fit=lib['shadow_fit'](im,old,lib['safe_wall'](mask,old,[],None))
ok(fit is not None and fit[1][1]<0 and fit[1][2]<0,'fit original upper-left cast direction')
delta,_=p(im,mask,old,new)
ok(delta is not None,'cast change detected')
d=np.asarray(delta,dtype=np.int16)-128
ok(d.max()>0 and d.min()<0 and abs(d).max()<=30,'lighten old and darken new cast with bounded shift')
ok(not d[mask].any() and not d[175:].any(),'subject and lower plane protected')
adj=lib['apply_delta'](im,Image.fromarray(u8(mask)),delta)
diff=np.asarray(adj).astype(int)-scenery
ok(not np.ptp(diff,axis=2).any(),'shadow correction leaves chroma intact')
reject(lambda:lib['apply_delta'](im,Image.fromarray(u8(mask)),Image.new('L',im.size,0)),'corrupt shadow rejected')
with tempfile.TemporaryDirectory() as td:
    work=Path(td)
    photo=work/'base.png';im.save(photo)
    path=work/'job.json';path.write_text('{}')
    with patch.object(sys,'argv',['local10.py',str(path)]):
        m=runpy.run_path(str(here/'local10.py'))['main'].__globals__
    m.update(cfg=dict(mode='segment84',source=str(photo),precision29=True,clean26=True,auto=True,bridge29=True))
    m.update(detector29=lambda:object(),people29=lambda model,img,n: [old] if n!=960 else [])
    m['segment84']()
    ok((work/'auto.png').exists() and (work/'note29.txt').read_text(encoding='utf8').startswith('匹配 2'),'960 miss uses other scales')
    m.update(people29=lambda model,img,n: [])
    reject(m['segment84'],'no detected person stops selection')
    cur=work/'original';cur.mkdir()
    payload=io.BytesIO()
    Image.fromarray(u8(mask)).save(payload,'PNG')
    task=dict(source=str(photo),mask84=base64.b64encode(payload.getvalue()).decode(),mode='draft',lock26=True,canny=True,
              shadow29=False,width=w,height=h,redraw26=.82)
    m.update(cfg=task,out=cur)
    ok(m['check26'](),'valid local swap with legacy prompts')
    ok(m['identity20'](task)!=m['identity20'](dict(task,shadow29=True)),'shadow is part of cache identity')
    ok(m['identity20'](dict(task,bridge29=True))!=m['identity20'](dict(task,bridge29=True,areas29=raw)),'wrist geometry is part of cache identity')
    folder=m['prepare84']()
    def render(tag):
        f=cur/(tag+'.png')
        Image.new('RGB',im.size,'orange').save(f)
        m['composite84'](f,tag)
        return f
    one=render('draft_01')
    ok(np.array_equal(np.asarray(Image.open(one))[~mask],scenery[~mask]),'shadow off: exact exterior')
    task['shadow29']=True
    m.update(projected29=lambda *args:(delta,'test'))
    two=render('draft_02')
    ok(np.array_equal(np.asarray(Image.open(folder/'draft_02_plain.png')),np.asarray(Image.open(one))),'unadjusted alternative preserved')
    ok(np.array_equal(np.asarray(Image.open(two))[~mask],np.asarray(adj)[~mask]),'shadow affects exterior only where enabled')
    m.update(projected29=lambda *args:(_ for _ in ()).throw(RuntimeError('offline')))
    three=render('draft_03')
    ok(np.array_equal(np.asarray(Image.open(three)),np.asarray(Image.open(one))),'missing detector preserves wall')
    for name,candidate,wall in [('stage2',two,adj),('stage3',one,im),('krea',three,im)]:
        target=work/name;target.mkdir()
        m.update(out=target);m['carry84'](candidate)
        ok(np.array_equal(np.asarray(Image.open(target/'swap84/base.png')),np.asarray(wall)),'candidate-specific backdrop '+name)
    stage=work/'stage2'
    m.update(out=stage)
    wai=stage/'wai2.png';Image.new('RGB',im.size,'red').save(wai);m['composite84'](wai,'wai2')
    ok(np.array_equal(np.asarray(Image.open(wai))[~mask],np.asarray(adj)[~mask]),'no double exposure on next pass')
    (folder/'draft_02_wall.png').write_bytes(b'changed')
    reject(lambda:m['wall29'](folder,two.name),'reject altered wall file')
    task.update(lock26=False)
    reject(m['check26'],'no shadow on an ordinary generation')

