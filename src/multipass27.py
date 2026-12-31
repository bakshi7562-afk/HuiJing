"""WAI v17 image-to-image passes. Each pass has its own sampler, PNG and editable graph."""
import math,copy,json
from pathlib import Path

WAI='waiillustrioussdxl_v170.safetensors'
def options(plan):
    if not isinstance(plan,dict):raise ValueError('缺少 WAI V17 采样设置')
    for key,lo,hi in [('start',2,3),('last',2,3),('steps2',1,60),('steps3',1,60),
                      ('noise2',1,60),('noise3',1,60),('long2',512,2560),('long3',512,2560)]:
        if type(plan.get(key))!=int or not lo<=plan[key]<=hi:raise ValueError('WAI 采样参数无效 '+key)
    if plan['start']>plan['last'] or (plan['start']==2 and plan['last']==3 and plan['long3']<plan['long2']):
        raise ValueError('三采尺寸不能低于二采，请检查采样顺序')
    return range(plan['start'],plan['last']+1)

def dimensions(size,edge):
    # Keep the original aspect ratio throughout the chain, including portrait images.
    w,h=size
    if min(w,h)<16 or max(w,h)>min(w,h)*8:raise ValueError('图片尺寸或宽高比不支持 WAI 多采')
    # Slightly cropped 16:9 references should return to the full display frame at 2560.
    if edge==2560 and abs(max(w,h)/min(w,h)*9/16-1)<.01:
        return (2560,1440) if w>=h else (1440,2560)
    scale=min(edge/max(w,h),math.sqrt(4000000/(w*h)))
    return tuple(16*max(4,round(x*scale/16)) for x in size)

def basis(src,size,digest):
    # Reopening wai2.png must not round an already rounded aspect ratio again.
    path=src.with_suffix('.stage.json')
    if src.name.lower()!='wai2.png' or not path.is_file() or path.stat().st_size>4096:return size
    try:
        row=json.loads(path.read_text(encoding='utf8'))
        if not isinstance(row,dict) or row.get('stage')!=2 or row.get('hash')!=digest(src):return size
        if (row.get('width'),row.get('height'))!=size:return size
        dims=row.get('basis')
        if not isinstance(dims,list) or len(dims)!=2 or not all(type(x)==int and 16<=x<=32000000 for x in dims):return size
        if abs(dims[0]*size[1]/(size[0]*dims[1])-1)>.03:return size
        return tuple(dims)
    except (ValueError,TypeError,OSError):return size

def settings(job):
    g=job['graph']
    if job.get('turbo4') or g['1']['class_type']!='CheckpointLoaderSimple':
        raise ValueError('请先选择 WAI Illustrious SDXL V17 底模')
    name=g['1']['inputs']['ckpt_name']
    if name.replace('\\','/').split('/')[-1].lower()!=WAI:
        raise ValueError('多采需要 waiIllustriousSDXL_v170.safetensors 底模')
    if g['3']['class_type']!='CLIPTextEncode' or g['4']['class_type']!='CLIPTextEncode':
        raise ValueError('请检查 WAI 正负提示词')
    if not g['3']['inputs']['text'].strip():raise ValueError('请先填写正向提示词')
    if '2' in g and g['2']['class_type']!='LoraLoader':raise ValueError('请检查 SDXL LoRA')
    cfg=g['11']['inputs']['cfg']
    if type(cfg) not in (int,float) or not 1<=cfg<=20:raise ValueError('WAI CFG 超出范围')
    if type(job.get('seed'))!=int or not 0<=job['seed']<2**64:raise ValueError('WAI 种子无效')
    return options(job['wai27'])

def build(job,stage,size,source,mask=None):
    if stage not in settings(job):raise ValueError('当前设置未启用此轮采样')
    original=job['graph']
    def node(t,**kw):return dict(class_type=t,inputs=kw)
    g={k:copy.deepcopy(original[k]) for k in ('1','2','3','4') if k in original}
    model='2' if '2' in g else '1'
    if model=='2':g['2']['inputs'].update(model=['1',0],clip=['1',1])
    for j in ('3','4'):g[j]['inputs']['clip']=[model,1]
    p=job['wai27']
    w,h=dimensions(size,p['long'+str(stage)])
    tile=dict(tile_size=768,overlap=64,temporal_size=64,temporal_overlap=8)
    g['5']=node('LoadImage',image=source)
    g['6']=node('ImageScale',image=['5',0],upscale_method='lanczos',width=w,height=h,crop='disabled')
    g['7']=node('VAEEncodeTiled',pixels=['6',0],vae=['1',2],**tile)
    if mask:
        g['8']=node('LoadImage',image=mask)
        g['9']=node('ImageToMask',image=['8',0],channel='red')
        g['10']=node('SetLatentNoiseMask',samples=['7',0],mask=['9',0])
    # A saved second pass carries its own seed. "Only third" advances it once too.
    g['11']=node('KSampler',model=[model,0],positive=['3',0],negative=['4',0],
        latent_image=['10' if mask else '7',0],seed=(job['seed']+stage-2)%2**64,
        steps=p['steps'+str(stage)],cfg=original['11']['inputs']['cfg'],
        sampler_name='dpmpp_2m',scheduler='karras',denoise=p['noise'+str(stage)]/100)
    g['12']=node('VAEDecodeTiled',samples=['11',0],vae=['1',2],**tile)
    g['13']=node('SaveImage',images=['12',0],filename_prefix='Huijing_WAI'+str(stage))
    return g

def queue_job(job,selected,seed,folder):
    return dict(mode='wai27',wai27=job['wai27'],graph=job['graph'],seed=seed,source=str(selected),
                parent10=str(folder),external=job['external'],release10=job.get('release10',False),post27='none')
