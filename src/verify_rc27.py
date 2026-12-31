"""Offline WAI pass planning, handoff, mask and queue regression tests."""
from pathlib import Path
from PIL import Image
import sys,runpy,tempfile,json,copy
here=Path(__file__).resolve().parent
sys.argv=['local10.py',str(here/'offline_draft.json')]
m=runpy.run_path(str(here/'local10.py'))['main'].__globals__
lib=m['passes27']()
def ok(v,name):
    assert v,name
    print('PASS',name)
def reject(fn,name):
    try:fn()
    except (RuntimeError,ValueError):ok(True,name);return
    raise AssertionError(name)
opts=dict(start=2,last=3,steps2=18,steps3=12,noise2=26,noise3=16,long2=1920,long3=2304)
job=copy.deepcopy(m['cfg'])
job.update(mode='wai27',wai27=opts,seed=2**64-1,external=False)
g=job['graph']
g['1']['inputs']['ckpt_name']='waiIllustriousSDXL_v170.safetensors'
g['3']['inputs']['text']='portrait'
g['11']['inputs']['cfg']=4
g['2']=m['node']('LoraLoader',model=['1',0],clip=['1',1],lora_name='hero.safetensors',strength_model=.93,strength_clip=.85)
initial=copy.deepcopy(g)
def make(task=job,stage=2,mask=None):return lib['build'](task,stage,(1200,671),'selected.png',mask)
a=make();b=make(stage=3,mask='mask.png')
ok(g==initial,'source graph unchanged')
ok(a['11']['inputs']['seed']==2**64-1 and b['11']['inputs']['seed']==0,'seed advancement wraps')
ok(a['2']==g['2'] and a['11']['inputs']['model']==['2',0] and a['4']['inputs']['clip']==['2',1],'model and CLIP strengths retained')
ok(a['3']['inputs']['text']==g['3']['inputs']['text'] and a['4']['inputs']['text']==g['4']['inputs']['text'],'literal prompts retained')
ok(a['11']['inputs']['denoise']==.26 and b['11']['inputs']['denoise']==.16,'pass noise')
ok(a['11']['inputs']['steps']==18 and b['11']['inputs']['steps']==12,'pass steps')
ok(a['11']['inputs']['latent_image']==['7',0] and a['7']['inputs']['pixels']==['6',0] and a['6']['inputs']['crop']=='disabled','image-to-image instead of empty noise')
ok(b['11']['inputs']['latent_image']==['10',0] and b['10']['inputs']['mask']==['9',0] and b['8']['inputs']['image']=='mask.png','noise mask applied')
ok(all(x['class_type'] not in ('ControlNetLoader','Canny','EmptyLatentImage','UNETLoader') for x in a.values()),'no first pass or KREA dependencies')
no=copy.deepcopy(job);no['graph'].pop('2')
ok(make(no)['11']['inputs']['model']==['1',0],'no LoRA supported')
ok(lib['dimensions']((671,1200),2560)==(1440,2560),'portrait fit')
ok(lib['dimensions']((1200,671),2560)==(2560,1440),'landscape fit')
ok(lib['dimensions']((1024,1024),2560)==(2000,2000),'square budget')
reject(lambda:lib['dimensions']((40,1500),1920),'extreme aspect rejected')
reject(lambda:make(dict(job,turbo4=True)),'reject incompatible base')
bad=copy.deepcopy(job);bad['graph']['1']['inputs']['ckpt_name']='other.safetensors'
reject(lambda:make(bad),'reject wrong checkpoint')
for k,v in [('steps2',0),('steps3',True),('noise2',61),('noise3',0),('long3',1248),('long2',3000),('start',1),('last',4)]:
    reject(lambda:lib['options'](dict(opts,**{k:v})),'validate '+k)
ok(list(lib['options'](dict(opts,start=3)))==[3],'only third')
ok(list(lib['options'](dict(opts,last=2)))==[2],'second only')
with tempfile.TemporaryDirectory() as td:
    root=Path(td);photo=root/'first.png'
    Image.new('RGB',(160,90),(90,80,70)).save(photo)
    class Watch:
        def start(self):pass
    def start(name,plan=opts,post='none',**kw):
        folder=root/name;folder.mkdir()
        m.update(out=folder,cfg=dict(job,source=str(photo),wai27=plan,post27=post,denoise=.10,detail='light',neg='blur',**kw))
        return folder
    calls=[]
    def run(graph,key,tag):
        calls.append((tag,copy.deepcopy(graph)))
        dim=graph['6']['inputs'] if tag.startswith('wai') else m['cfg']
        f=m['out']/(tag+'.png')
        Image.new('RGB',(dim['width'],dim['height']),(255,0,0)).save(f)
        m['composite84'](f,tag);m['finish16'](f,tag)
        return f
    m.update(connect=lambda:None,watch=Watch(),preflight=lambda t:None,run=run,log=lambda x:None,upload=lambda path:Path(path).name,release10=lambda **k:None)
    start('orig');m['wai27']()
    ok([v[0] for v in calls]==['wai2','wai3'] and calls[1][1]['5']['inputs']['image']=='wai2.png','third reads second')
    calls.clear()
    start('two',dict(opts,last=2),'upkrea');m['wai27']()
    ok([v[0] for v in calls]==['wai2','up','final'] and calls[-1][1]['6']['inputs']['image']=='up.png','second plus upscale and KREA')
    calls.clear()
    start('three',dict(opts,start=3),'krea',postSeed19='81');m['wai27']()
    ok([v[0] for v in calls]==['wai3','final'] and calls[-1][1]['6']['inputs']['image']=='wai3.png' and calls[-1][1]['9']['inputs']['seed']==81,'direct refinement uses correct seed and source')
    calls.clear()
    start('onlyUp',dict(opts,last=2),'up');m['cfg'].pop('detail');m['cfg'].pop('denoise');m['wai27']()
    ok([v[0] for v in calls]==['wai2','up'] and calls[-1][1]['1']['inputs']['image']=='wai2.png','upscale without KREA models or prompts')
    start('nooffline',post='krea',direct18=True);reject(m['wai27'],'offline does not silently launch server')
    start('changed',hash27='0');reject(m['wai27'],'changed input')
    start('missing',protected27=True);reject(m['wai27'],'missing mask evidence')
    old=root/'swap84';old.mkdir()
    (old/'first.png.ok').write_text(m['digest16'](photo))
    Image.open(photo).save(old/'base.png')
    mask=Image.new('L',(160,90));mask.paste(255,(40,20,118,70));mask.save(old/'mask.png')
    folder=start('keep',protected27=True);m['wai27']()
    for i in (2,3):
        f=folder/('wai%d.png'%i)
        with Image.open(f) as im:
            ok(im.getpixel((2,2))==(90,80,70) and im.getpixel((im.width//2,im.height//2))==(255,0,0),'protection on WAI '+str(i))
        ok((folder/'swap84'/(f.name+'.ok')).read_text()==m['digest16'](f),'carry marker '+str(i))
    second=folder/'wai2.png'
    metadata=second.with_suffix('.stage.json')
    info=json.loads(metadata.read_text('utf8'))
    info.update(width=1920,height=1072,basis=[1200,671])
    metadata.write_text(json.dumps(info))
    size=lib['basis'](second,(1920,1072),m['digest16'])
    ok(lib['dimensions'](size,2304)==(2304,1296),'continue without cumulative aspect rounding')
    ok(lib['basis'](second,(1920,1072),lambda x:'other')==(1920,1072),'ignore foreign stage metadata')
    start('stop');(m['out']/'stop').touch()
    reject(m['wai27'],'stop before sampling')
    # Simulate a full batch, select the second candidate, finish or resume.
    model=root/'models/text_encoders/qwen3vl_4b_fp8_scaled.safetensors';model.parent.mkdir(parents=True);model.touch()
    history=[]
    def child(stage,data):
        folder=root/(m['out'].name+'_'+stage);folder.mkdir()
        history.append((stage,data))
        if stage.startswith('draft'):
            for i in (1,2):Image.new('RGB',(160,90)).save(folder/('draft_%02d.png'%i))
        elif stage.startswith('judge'):
            scores=[]
            for i,f in enumerate(data['files']):
                rows=[[v,'ok'] for v in [8+i,None,None,8+i,None,8+i]]
                scores.append(dict(file=f,score=85+6*i,rows=rows))
            (folder/'scores.json').write_text(json.dumps(scores))
        elif stage=='wai':
            Image.new('RGB',lib['dimensions']((160,90),2304)).save(folder/'wai3.png')
        elif stage=='final':
            Image.new('RGB',(data['width'],data['height'])).save(folder/'final.png')
        return folder
    base=dict(job,mode='auto',count=2,role='hair',standards=[],reference='',source='',canny=False,threshold=72,retry=0,
        name10='',seed=24,plan10='test',preset10='test',detail='test',neg='blur',denoise=.10,autoFinish=True)
    def auto(name,**values):
        folder=root/name;folder.mkdir()
        m.update(root=root,out=folder,child10=child,cfg=dict(base,**values))
        history.clear();m['flow10']();return folder
    done=auto('batch')
    ok([x[0] for x in history]==['draft0','judge0','wai','final'],'one WAI job after ranking')
    ok(history[2][1]['seed']==25 and history[2][1]['source'].endswith('draft_02.png'),'winning candidate seed')
    ok(history[3][1]['source'].endswith('wai3.png'),'only last WAI feeds KREA')
    auto('continued',resume10=str(done))
    ok([x[0] for x in history]==['final'],'reuse completed WAI on resume')
    auto('noPost',autoFinish=False)
    ok([x[0] for x in history]==['draft0','judge0','wai'],'queue skips KREA')
