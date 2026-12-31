import sys,runpy,tempfile,os,json
from pathlib import Path
import numpy as np
from PIL import Image
P=runpy.run_path(str(Path(__file__).with_name('plus.py')))
n=int(sys.argv[1]) if len(sys.argv)>1 else 51
tmp=tempfile.TemporaryDirectory()
o=Path(tmp.name)
a=np.zeros((120,180,3),'uint8')
a[10:115,42:120]=150
img=Image.fromarray(a)
m=a[:,:,0]>100
Image.fromarray(m).save(o/'m.png')
assert np.array_equal(P['stencil'](o/'m.png',img.size),m)
for i in range(12):
    b=a.copy();b[11+i:22+i,50:57]=i
    if i%2:b[1,5]=127
    r=P['metrics'](img,Image.fromarray(b),m,o)
    assert r['violations']==i%2 and r['changes']==77+i%2
assert P['metrics'](img,img)['edge']==100
try:P['metrics'](img,img.resize((100,100)));assert False
except ValueError:pass
print('PASS 37 · 12 mask cases, shape, edges')


face=P['limit38'](m,[(55,45,105,89)],'face')
head=P['limit38'](m,[(55,45,105,89)],'head')
assert face.sum()<head.sum()<m.sum() and not np.any(head&~m)
v=m.copy();v[:]=False;v[20:40,41]=True
q=P['extent38'](img,m,v,np.ones_like(m),o,'body')
assert not (q&v).any() and q.sum()>m.sum()
try:P['limit38'](m,[(55,45,105,89)]*2,'face');assert False
except ValueError:pass
print('PASS 38 · limits, veto, ambiguity')



S=runpy.run_path(str(Path(__file__).with_name('selective29.py')))
z=np.array([0.,.5,1.]);power=S['focus40']
assert power(z,2,0)[1]>power(z,2,2)[1] and power(z,3,2)[1]>power(z,3,0)[1]
assert power(z,1,1)[2]<1 and power(z,4,0).max()==1
print('PASS 40 · eye/lip separation, clipping')



for level in (1,2,3):
    lit=P['relight41'](img,Image.new('RGB',img.size,(55,55,55)),Image.fromarray(m).convert('L'),level)
    xyz=np.array(lit)
    assert np.all(xyz[~m]==55) and 55<xyz[m].mean()<=80 and np.abs(xyz.astype('int16')-55).max()<=24
    if level==3:assert xyz[55,70,0]>xyz[55,70,2]
print('PASS 41 · lighting, protected pixels, bounds')



img.save(o/'base.png')
ed=a.copy();ed[24:50,55:58]=77
Image.fromarray(ed).save(o/'good.png')
ed[0,0]=233;Image.fromarray(ed).save(o/'bad.png')
srcs=[str(o/(k+'.png')) for k in ('bad','base','good')]
args=dict(source=srcs[1],target=srcs[0],allow=str(o/'m.png'),group45=srcs)
env=dict(stop=lambda:None,source84=lambda x:Image.open(x).convert('RGB'))
P['rank45'](args,o,env)
assert [x['index'] for x in json.loads((o/'ranking.json').read_text())]==[2,1,0]
P['repair45'](args,o,env)
assert (o/'swap84/repair.png.ok').exists() and json.loads((o/'metrics.json').read_text())['violations']==0
print('PASS 45 · ranking, duplicate, safe patch')



R=runpy.run_path(str(Path(__file__).with_name('runtime20.py')))
profile=os.environ.get('HUIJING_PROFILE20')
logs=[];steps=[]
probe=iter([(1000,16000),(6100,16000)])
assert R['owned49'](o,lambda:None,logs.append,lambda:next(probe),steps.append)=='compact'
assert len(steps)==1 and R['low20']()
assert R['choose49'](13000,16000)=='standard' and R['choose49'](0,0)=='unknown'
try:R['owned49'](o,lambda:None,logs.append,lambda:(512,16000),steps.append);assert False
except RuntimeError:pass
try:R['owned49'](o,lambda:(_ for _ in ()).throw(InterruptedError()),logs.append,lambda:(512,16000),steps.append);assert False
except InterruptedError:pass
if profile is not None:os.environ['HUIJING_PROFILE20']=profile
else:os.environ.pop('HUIJING_PROFILE20',None)
print('PASS 49 · GPU profiles, wait, cancellation, timeout')



P['inspect37'](dict(source=srcs[1],target=srcs[2]),o,env)
assert not json.loads((o/'metrics.json').read_text())['rescaled']
img.resize((270,180)).save(o/'bigger.png')
P['inspect37'](dict(source=srcs[1],target=str(o/'bigger.png')),o,env)
recs=json.loads((o/'metrics.json').read_text())
assert recs['rescaled'] and 'violations' not in recs
print('PASS 50 · exact vs normalized checks')


# Product worker tests. Use an isolated directory and no GPU in regression.
from PIL import ImageDraw
def rejects51(fn):
    try:fn()
    except (ValueError,FileNotFoundError):return
    raise AssertionError('guard failed open')
W=runpy.run_path(str(Path(__file__).with_name('style35.py')))
im=Image.new('RGB',(360,240),(44,47,55))
draw=ImageDraw.Draw(im)
draw.rectangle((111,139,249,219),fill='white')
draw.ellipse((143,127,165,150),fill=(222,36,31))
det=dict(face=[[.4,.08,.61,.39,.95]],hands=[[.04,.67,.21,.95,.96],[.80,.67,.95,.96,.93]])
prop=W['cake51'](im,det)
assert prop.getpixel((155,180))==255 and prop.getpixel((101,107))==0
rejects51(lambda:W['cake51'](im,dict(det,hands=det['hands'][:1])))
rejects51(lambda:W['cake51'](Image.new('RGB',im.size,'white'),det))
plan=dict(style=3,prop51=True,face=False,background=False,hands=False,only=False,boxes=[[-1,0,0,10000,10000]],layers={})
rejects51(lambda:W['masks'](im.size,plan,det))
rejects51(lambda:W['validate'](dict(plan,prop51=1)))
rejects51(lambda:W['validate'](dict(plan,only=True)))
alpha,ly=W['masks'](im.size,plan,dict(det,prop51=prop))
assert np.asarray(alpha)[np.asarray(prop)>0].max()==0 and alpha.getpixel((30,120))==255
print('PASS 51 · foreground confidence and region precedence')
im=Image.new('RGB',(320,240),'white')
draw=ImageDraw.Draw(im)
for x in (96,224):draw.ellipse((x-13,88,x+14,104),fill='black')
draw.line((145,157,175,157),fill=(19,42,56),width=3)
shifted=Image.fromarray(np.roll(np.asarray(im),4,0))
blank=Image.new('L',im.size,0);mask=blank.copy();ImageDraw.Draw(mask).rectangle((32,30,280,188),fill=255)
args=dict(eyes=True,mouth=False,points=[300,400,700,400,500,650])
align=S['register51']
fixed,items=align(im,shifted,mask,args)
assert set(items)=={'left','right'} and all(row['correlation_after']>row['correlation_before'] for row in items.values())
assert np.array_equal(np.asarray(fixed)[145:],np.asarray(shifted)[145:])
assert not align(im,shifted,blank,args)[1] and not align(im,shifted,mask,dict(args,points=[1]*6))[1]
assert set(align(im,shifted,mask,dict(args,mouth=True,eyes=False))[1])=={'mouth'}
print('PASS 51 · eyes and mouth independent, invalid marks, no leaks')
p=o/'qa51';p.mkdir()
job=p/'job.json';job.write_text('{}')
prior=sys.argv;sys.argv=['local10',str(job)]
try:L=runpy.run_path(str(Path(__file__).with_name('local10.py')))['series51'].__globals__
finally:sys.argv=prior
for rows in [[],[{}]*17,[{'mode':'final'}]]:
    L['cfg']={'tasks51':rows};rejects51(L['series51'])
L['cfg']=dict(side51=True,shadow29=False)
rejects51(L['check26'])
base=dict(lock26=True,shadow29=True)
assert L['identity20'](base)!=L['identity20'](dict(base,side51=True))
print('PASS 51 · batch limits, unsupported modes and independent projection cache')
L['cfg']=dict(base,side51=True)
L['projected29']=lambda *args:(np.ones((240,320),np.float32)*8,'test')
L['masklib29']=lambda:dict(apply_delta=lambda a,b,c:Image.new('RGB',a.size,'blue'))
folder=p/'swap84';folder.mkdir()
name=p/'draft_01.png'
main=L['match29'](im,mask,shifted,folder,name)
assert main is shifted and (folder/'draft_01_projection_preview.png').exists() and not (folder/'draft_01_wall.png').exists()
im.save(folder/'base.png');mask.save(folder/'mask.png');main.save(name)
(folder/(name.name+'.ok')).write_text(L['digest16'](name))
carry=p/'next';carry.mkdir();L['out']=carry;L['carry84'](name)
assert (carry/'swap84/base.png').read_bytes()==(folder/'base.png').read_bytes()
print('PASS 51 · shadow preview not inherited by later passes')

base52=np.zeros((240,300),bool);base52[58:195,82:236]=True
ext52=base52.copy();ext52[18:58,96:218]=True
other52=ext52.copy();other52[17:20,100:218]=True
veto52=np.zeros_like(base52);veto52[:,108:119]=True
recover=S['recover52']
extra52=recover(base52,[[ext52],[other52],[]],veto52)
assert extra52[24,138] and not (extra52&veto52).any() and not (extra52&base52).any()
assert not recover(base52,[[ext52],[],[]],veto52).any()
assert not recover(base52,[[ext52,ext52],[other52],[]],veto52).any()
thin52=base52.copy();thin52[56:58,112:118]=True
assert not recover(base52,[[thin52],[thin52],[]],veto52).any()
print('PASS 52 · restore clipped regions, single vote, ambiguity, veto and small gaps')
hands=S['hands52']
frame52=np.ones((400,500),bool)
wrong=[240,2,299,50,.93,0];a52=[74,104,123,170,.82,0];b52=[310,182,362,221,.63,0]
r52=hands([wrong,a52,b52],[a52,b52],[a52,b52],frame52)
assert len(r52)==2 and min(t for l,t,r,b in r52)>90
assert len(hands([a52],[a52,b52],[a52],frame52))==1
assert not hands([a52],[b52],[b52],~frame52)
print('PASS 52 · matched palms beat accessory, reject lone vote and hand outside subject')
