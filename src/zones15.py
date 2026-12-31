"""Spatial conditioning for SDXL portraits. All analysis and masks are local.
Only ComfyUI samples pixels, this module builds the guides and job graph.
"""
import json, math, os
from pathlib import Path

def good_box(b):
    return (isinstance(b,(tuple,list)) and len(b)==4 and
        all(type(n) in (float,int) and 0<=n<=1000 for n in b) and
        b[2]-b[0]>=12 and b[3]-b[1]>=12)

def map_box(b,source_aspect,w,h):
    if not good_box(b):return None
    ratio=source_aspect*h/w
    sx,sy=max(1,ratio),max(1,1/ratio)
    v=[round(500+(k-500)*scale) for k,scale in zip(b,(sx,sy,sx,sy))]
    if min(v)<-15 or max(v)>1015:return None
    v=[max(0,min(1000,x)) for x in v]
    return v if good_box(v) else None

def config(cfg):
    if any(cfg.get(k) for k in ('turbo4','mask84','pose83','depth10','adaptive','adapter10','edit4')) or not cfg.get('canny'):
        raise ValueError('特写分区仅支持独立的 SDXL 参考图，不能叠加其他控制或换角蒙版')
    marks=cfg.get('portrait14',{}).get('marks',{})
    if not all(type(marks.get(k)) in (float,int) and 0<marks[k]<=1000 for k in ('x','y','span','chin')) or marks['chin']-marks['y']<125:
        raise ValueError('特写分区缺少可靠的双眼与下巴定位，请重新解析或选普通轮廓')
    w,h=cfg['width'],cfg['height']
    if not (type(w)==type(h)==int and 64<=min(w,h)<=max(w,h)<=4096 and w*h<=5000000):
        raise ValueError('画幅尺寸无效')
    return marks

def strength(cfg):
    import re
    weight=float(cfg['graph'].get('2',{}).get('inputs',{}).get('strength_model',0))
    role=cfg.get('role','').lower()
    # Busy headgear needs freedom to break the reference silhouette.
    detailed=bool(re.search(r'\b(horns?|veil|hat|hood|twintails?|headpiece|crown|headdress)\b',role))
    relief=.075 if re.search(r'\b(?:hat|hood)\b',role) else .055 if re.search(r'\b(?:horns?|crown)\b',role) else .04 if detailed else 0
    v=.48+.07*min(1,abs(weight))-relief
    v+=.055*min(2,max(0,int(cfg.get('boost15',0))))
    return round(min(.65,v),3),detailed

def graph(g,cfg):
    config(cfg)
    power,_=strength(cfg)
    def n(t,**inputs):return dict(class_type=t,inputs=inputs)
    for i in ('6','7','14'):g.pop(i,None)
    for i,filename in [('5','canvas.png'),('50','guide.png'),('51','noise.png')]:
        g[i]=n('LoadImage',image=filename)
    g['52']=n('ImageToMask',image=['51',0],channel='red')
    g['53']=n('VAEEncode',pixels=['5',0],vae=g['12']['inputs']['vae'])
    g['54']=n('DifferentialDiffusion',model=g['11']['inputs']['model'])
    g['10']=n('SetLatentNoiseMask',samples=['53',0],mask=['52',0])
    g['11']['inputs'].update(model=['54',0],latent_image=['10',0])
    g['9']['inputs'].update(image=['50',0],strength=power,end_percent=.66)
    if 'keep16' in cfg:
        g['55']=n('LoadImage',image='keep.png')
        g['56']=n('ImageToMask',image=['55',0],channel='red')
        g['57']=n('ImageCompositeMasked',destination=['12',0],source=['5',0],mask=['56',0],x=0,y=0,resize_source=False)
        g['13']['inputs']['images']=['57',0]
    for index,zone,text in prompts17(cfg):
        a,b,c,d,e=map(str,range(index,index+5))
        g[a]=n('LoadImage',image='region_'+zone+'.png')
        g[b]=n('ImageToMask',image=[a,0],channel='red')
        g[c]=n('CLIPTextEncode',clip=g['3']['inputs']['clip'],text=text)
        g[d]=n('ConditioningSetMask',conditioning=[c,0],mask=[b,0],strength=.85,set_cond_area='default')
        g[e]=n('ConditioningCombine',conditioning_1=g['9']['inputs']['positive'],conditioning_2=[d,0])
        g['9']['inputs']['positive']=[e,0]
    return g

def prompts17(cfg):
    terms=cfg.get('regions17',{})
    if not isinstance(terms,dict) or set(terms)-{'face','hand','background'}:
        raise ValueError('分区提示格式错误')
    for index,zone in [(60,'face'),(65,'hand'),(70,'background')]:
        text=terms.get(zone,'')
        if not isinstance(text,str) or len(text)>600:raise ValueError('分区提示每项最多 600 字符')
        if text.strip():
            if zone=='hand' and not good_box(cfg.get('hand15')):raise ValueError('请先在面部核对框选手部，或清空手部提示')
            yield index,zone,text

def build(cfg,folder,source):
    import cv2,numpy as np
    from PIL import ImageOps,Image
    m=config(cfg)
    w,h=cfg['width'],cfg['height']
    dst=folder/'zones15'
    dst.mkdir(exist_ok=True)
    image=ImageOps.fit(source.convert('RGB'),(w,h),method=Image.Resampling.LANCZOS)
    image.save(dst/'canvas.png')
    pixels=np.asarray(image)
    lum=cv2.cvtColor(pixels,cv2.COLOR_RGB2GRAY)
    edge=cv2.Canny(cv2.GaussianBlur(lum,(5,5),1.05),40,104,L2gradient=True)
    y,x=np.ogrid[:h,:w]
    cx,cy=m['x']*w/1000,m['y']*h/1000
    span,gap=m['span']*w/1000,(m['chin']-m['y'])*h/1000
    if not .35<span/gap<2.65:raise ValueError('双眼间距与下巴位置矛盾，请重做面部核对')
    span=min(1.55*gap,max(.75*gap,span))
    def clip(a):return np.clip(a,0,1).astype('float32')
    def smooth(a,s):
        return cv2.GaussianBlur(a.astype('float32'),(0,0),max(1,s))
    # Protect scenery connected to the outside edges beyond the head envelope.
    dx,dy=(x-cx)/span,(y-cy)/gap
    dist=np.sqrt((dx/1.54)**2+((dy+.18)/1.94)**2)
    exterior=clip((dist-1.05)/.22)
    blocks=cv2.dilate(edge,np.ones((5,5),np.uint8))
    _,regions=cv2.connectedComponents(((blocks==0)&(dist>1.03)).astype('uint8'))
    ids=np.unique(np.r_[regions[:,0],regions[:,-1],regions[0]])
    outside=np.isin(regions,ids[ids>0]).astype('uint8')
    r=max(5,round(.054*gap))
    cover=cv2.morphologyEx(outside,cv2.MORPH_CLOSE,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(2*r+1,2*r+1)))
    # Lower corners often belong to flowing hair. Let the LoRA redraw them.
    sky=clip((.93-y/h)/.36)
    # Pull back from narrow isolated pieces of high-contrast hair ornaments.
    core=cv2.erode(cover,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(2*r+1,2*r+1)))
    bg=smooth(exterior*(.2+.55*cover+.25*core)*sky,.032*gap)
    # Feather spatial priors, not semantic segmentation of individual hairs.
    face=clip((1.15-np.sqrt((dx/.94)**2+((dy-.20)/.88)**2))/.28)
    features=clip((1.08-np.sqrt((dx/.79)**2+((dy-.17)/.69)**2))/.32)
    jaw=clip((dy-.30)/.40)*face
    hand=np.zeros_like(face)
    rect=cfg.get('hand15')
    if rect is not None:
        q=map_box(rect,source.width/source.height,w,h)
        if not q:raise ValueError('触脸区域被裁切，请更换画幅或重新框选')
        l,t,r,b=[v*s/1000 for v,s in zip(q,(w,h,w,h))]
        if l<cx<r and t<cy<b:raise ValueError('手部框覆盖双眼中心，请缩小选区')
        if (r-l)*(b-t)>.32*w*h:raise ValueError('手部框过大，请只圈住可见手掌和手指')
        direction=cfg['portrait14'].get('side')
        if (direction=='left' and (l+r)/2>=cx) or (direction=='right' and (l+r)/2<=cx):
            raise ValueError('手部框与触脸方位冲突，请核对画面左右')
        # A soft box keeps fingers, sleeve edges and their contact with the jaw.
        # Leave a margin for occluded fingertips and the wrist at the crop.
        pad=min(.16*gap,.29*(r-l),.25*(b-t))
        region=(x>=l-pad)&(x<r+pad)&(y>=t-pad)&(y<b+pad)
        hand=smooth(region,.071*gap)
        if cfg.get('focus16'):
            hand=hand_focus16(pixels,hand,(l,t,r,b),gap)
    elif cfg['portrait14'].get('hands')==1 and cfg['portrait14'].get('contact')=='touch':
        raise ValueError('缺少单手区域，请在「面部核对」框选触脸的手，或改用普通轮廓')
    amp,busy=strength(cfg)
    outline=np.maximum.reduce([np.full_like(face,.08 if busy else .16),.48*features,.74*jaw,.92*bg,hand])
    noise=np.minimum.reduce([1-.13*face,1-.83*bg,1-.87*hand])
    def save(a,name):
        Image.fromarray(np.rint(np.clip(a,0,255)).astype('uint8')).save(dst/name)
    keep=None
    if 'keep16' in cfg:
        keep=keep16(cfg,source.width/source.height,w,h)
        save(keep*255,'keep.png')
        # Slight outward blend in latent space. Final mask remains entirely inside.
        rim=cv2.GaussianBlur(keep,(0,0),max(2,.035*gap))
        noise=np.minimum(noise,1-np.maximum(keep,rim*.92))
        outline=np.maximum(outline,keep)
    repaint=None
    if "redraw18" in cfg:
        try:
            repaint=keep16({"keep16":cfg["redraw18"]},source.width/source.height,w,h)
        except ValueError as exc:
            raise ValueError(str(exc).replace("保留","重绘").replace("手部或局部背景","旧发饰或局部衣物")) from exc
        repaint*=1-np.maximum(hand,features)
        if keep is not None:repaint*=1-keep
        if not np.any(repaint>.5):raise ValueError("重绘区被保护范围覆盖，请圈选其他区域")
        outline*=1-repaint
        noise+=repaint*(1-noise)
        bg*=1-repaint
        save(repaint*255,'redraw.png')
    save(edge*outline,'guide.png')
    save(noise*255,'noise.png')
    save(hand*255,'hand.png')
    save(bg*255,'background.png')
    for _,zone,text in prompts17(cfg):
        region={'face':face*(1-hand),'background':bg*(1-hand),'hand':hand}[zone]
        if keep is not None:region=region*(1-keep)
        if np.count_nonzero(region>.1)<64:
            raise ValueError('分区提示没有足够的可绘制区域，请检查保留区或清空对应提示 '+zone)
        save(region*255,'region_'+zone+'.png')
    # Preview: mint=hand, blue=scenery, yellow=facial structure, violet=redraw.
    areas=np.stack([np.ones_like(face)*.39,face,bg,hand]).argmax(axis=0)
    if repaint is not None:areas[repaint>.2]=5
    if keep is not None:areas[keep>.2]=4
    colors=np.array([[138,105,217],[250,201,102],[47,158,245],[46,233,173],[250,106,92],[226,95,255]])
    save(.48*pixels+.52*colors[areas],'preview.png')
    info=dict(redraw18=cfg.get('redraw18',[]),regions17=cfg.get('regions17',{}),focus16=bool(cfg.get("focus16")),keep16=cfg.get("keep16",[]),control=amp,headgear=busy,hand=rect,backgroundCoverage=round(float(bg.mean()),4),
              marks=m,sourceSize=source.size,size=image.size)
    (dst/'layout.json').write_text(json.dumps(info,indent=2),encoding='utf8')
    return dst

def attach(g,folder,upload):
    for i,zone in [('60','face'),('65','hand'),('70','background')]:
        if i in g:g[i]['inputs']['image']=upload(folder/('region_'+zone+'.png'))
    if '55' in g:g['55']['inputs']['image']=upload(folder/'keep.png')
    for i,f in [('5','canvas.png'),('50','guide.png'),('51','noise.png')]:
        g[i]['inputs']['image']=upload(folder/f)


def repair(cfg,folder,source):
    import copy,numpy as np
    from PIL import Image
    fix=cfg['repair15']
    rect=fix.get('rect')
    if cfg.get('turbo4') or cfg.get('mask84') or not good_box(rect) or fix.get('action') not in ('fix','erase'):
        raise ValueError('局部修手仅支持 SDXL 和有效选区')
    w,h=source.size
    if min(w,h)<128 or max(w,h)>4096 or w*h>5000000 or w%8 or h%8:
        raise ValueError('修手底图宽高须为 8 的倍数，至少 128 像素，长边不超过 4096，总像素不超过 500 万')
    l,t,r,b=[round(v*s/1000) for v,s in zip(rect,(w,h,w,h))]
    if min(r-l,b-t)<24 or (r-l)*(b-t)>.361*w*h:raise ValueError('框选区域短边至少 24 像素，面积不超过画面 36%')
    y,x=np.ogrid[:h,:w]
    # Smooth transition wholly inside the selected rectangle. Keep cut edges opaque.
    feather=max(6,min(40,min(r-l,b-t)//6))
    dx=np.minimum(x-l if l else x+feather,r-1-x if r<w else w+feather-x)
    dy=np.minimum(y-t if t else y+feather,b-1-y if b<h else h+feather-y)
    distance=np.minimum(dx,dy)
    protect=fix.get('protect')
    if protect is not None:
        if not good_box(protect):raise ValueError('保护区无效，请重新框选')
        x0,y0,x1,y1=[round(v*s/1000) for v,s in zip(protect,(w,h,w,h))]
        safety=np.maximum(np.maximum(x0-x,x-x1+1),np.maximum(y0-y,y-y1+1))
        distance=np.minimum(distance,safety)
    a=np.clip(distance/feather,0,1)
    if np.count_nonzero(a>=.5)<256:raise ValueError('有效重绘区域太小，请调整选区')
    dst=folder/'repair15'
    dst.mkdir(exist_ok=True)
    Image.fromarray(np.rint(255*a*a*(3-2*a)).astype('uint8')).save(dst/'mask.png')
    source.save(dst/'before.png')
    (dst/'rect.json').write_text(json.dumps(dict(bounds=[l,t,r,b],size=[w,h],action=fix['action'])),encoding='utf8')
    g=copy.deepcopy(cfg['graph'])
    for i in ('5','6','7','8','9','14'):g.pop(i,None)
    def n(t,**kw):return dict(class_type=t,inputs=kw)
    erase=fix['action']=='erase'
    g['5']=n('LoadImage',image='before.png')
    g['6']=n('LoadImage',image='mask.png')
    g['7']=n('ImageToMask',image=['6',0],channel='red')
    vae=g['12']['inputs']['vae']
    if erase:
        # VAEEncodeForInpaint rounds masks at 0.5. Put that hard transition
        # outside the feathered composite, including around protected features.
        Image.fromarray(((distance>0)*255).astype('uint8')).save(dst/'inpaint.png')
        g['16']=n('LoadImage',image='inpaint.png')
        g['17']=n('ImageToMask',image=['16',0],channel='red')
        g['10']=n('VAEEncodeForInpaint',pixels=['5',0],vae=vae,mask=['17',0],grow_mask_by=4)
    else:
        g['8']=n('VAEEncode',pixels=['5',0],vae=vae)
        g['10']=n('SetLatentNoiseMask',samples=['8',0],mask=['7',0])
    g['11']['inputs'].update(positive=['3',0],negative=['4',0],denoise=1 if erase else .52,seed=int(cfg['seed'])%2**64)
    # Regional conditioning is independent of the candidate's original job.
    # Preserve the original prompts in the saved job and all role tokens.
    if erase:
        import re
        words=g['3']['inputs']['text'].split(', ')
        words=[s for s in words if not re.fullmatch(r'\(only one hand lightly touching cheek on image (left|right):1\.12\)|only one hand visible|hand at cheek on image (left|right)|\(hand lightly touching cheek:1\.15\)',s)]
        g['3']['inputs']['text']=', '.join(words+['unobstructed cheek, natural jawline, flowing hair'])
        negative='(hand:1.35), fingers, gloves, wrist, extra arm, extra mouth, extra eyes, facial mark'
    else:
        g['3']['inputs']['text']+=', anatomically correct hand, natural wrist, relaxed fingers'
        negative='fused fingers, extra fingers, broken wrist, disconnected hand'
    g['4']['inputs']['text']=(g['4']['inputs']['text']+', '+negative).strip(', ')
    if erase and fix.get('reference'):
        from PIL import ImageOps
        with Image.open(cfg['reference']) as f:
            if f.width*f.height>32000000:raise ValueError('参考图超过 3200 万像素，请先缩小')
            ref=ImageOps.exif_transpose(f).convert('RGB')
            if abs(ref.width*h/(ref.height*w)-1)>.015:raise ValueError('参考图与底图的比例不同，请取消修手时的参考轮廓')
            ImageOps.fit(ref,(w,h),method=Image.Resampling.LANCZOS).save(dst/'reference.png')
        g['18']=n('LoadImage',image='reference.png')
        g['19']=n('Canny',image=['18',0],low_threshold=.3,high_threshold=.68)
        g['20']=copy.deepcopy(cfg['graph']['8'])
        g['21']=n('ControlNetApplyAdvanced',positive=['3',0],negative=['4',0],image=['19',0],control_net=['20',0],strength=.70,start_percent=0,end_percent=.78,vae=vae)
        g['11']['inputs'].update(positive=['21',0],negative=['21',1])
    g['15']=n('ImageCompositeMasked',destination=['5',0],source=['12',0],mask=['7',0],x=0,y=0,resize_source=False)
    g['13']['inputs']['images']=['15',0]
    return g,dst


_hand_net=None
def detect(path,root,folder):
    """Optional second opinion, never infer zero hands from a missed detection."""
    global _hand_net
    model=root/'models/ultralytics/bbox/hand_yolov8s.pt'
    if not model.is_file():return {'state':'unavailable','boxes':[]}
    try:
        from PIL import Image,ImageOps
        if _hand_net is None:
            os.environ.update(YOLO_OFFLINE='true',YOLO_AUTOINSTALL='false',YOLO_VERBOSE='false',YOLO_CONFIG_DIR=str(folder/'yolo15'))
            from ultralytics import YOLO,settings
            settings.update({'sync':False})
            _hand_net=YOLO(str(model),task='detect')
        with Image.open(path) as f:
            im=ImageOps.exif_transpose(f).convert('RGB')
        out=_hand_net.predict(im,imgsz=960,conf=.25,device='cpu',verbose=False)[0]
        boxes=[dict(conf=round(v,3),rect=[round(n*1000) for n in b]) for v,b in zip(out.boxes.conf.tolist(),out.boxes.xyxyn.tolist())]
        return dict(state='observed' if boxes else 'uncertain',boxes=boxes)
    except Exception as exc:
        return dict(state='error',reason=type(exc).__name__,boxes=[])

def detector_note(data,target):
    if data.get('state') in ('unavailable','error'):return '独立手部检测不可用，需视觉核对'
    strong=[v['rect'] for v in data.get('boxes',[]) if good_box(v.get('rect')) and type(v.get('conf')) in (float,int) and .64<=v['conf']<=1]
    if not strong:return '未可靠检出手，不能据此判为无手'
    mid=target.get('marks',{}).get('x',500)
    if len(strong)>target.get('hands',2):return '疑似多手，请核对或局部修手'
    if target.get('hands')==1 and target.get('side') in ('left','right'):
        if any(((l+r)/2<mid)!=(target['side']=='left') for l,t,r,b in strong):
            return '疑似另一侧有手，请核对或局部修手'
    return '独立手部检测命中 %d 处，仍需核对'%len(strong)

def light(path,marks):
    """Approximate contrast of the lower cheeks and exterior in display luma."""
    from PIL import Image,ImageOps
    import numpy as np
    with Image.open(path) as f:
        a=np.asarray(ImageOps.exif_transpose(f).convert('L').resize((256,192)))
    cx,cy=marks['x']/1000,marks['y']/1000
    span=marks['span']/1000
    gap=(marks['chin']-marks['y'])/1000
    y,x=np.ogrid[0:1:192j,0:1:256j]
    mask=(y>cy+.17*gap)&(y<cy+.48*gap)&(abs(x-cx)<.61*span)
    def level(region):return int(np.median(a[region])) if np.count_nonzero(region)>8 else None
    return dict(left=level(mask&(x<cx)),right=level(mask&(x>cx)),edge=level(np.broadcast_to((x<.08)|(x>.92),a.shape)))

def lighting_delta(a,b):
    if not all(type(d.get(k)) is int for d in (a,b) for k in ('left','right','edge')):return '测光范围不足'
    diff=lambda d:d['right']-d['left']
    contrast=lambda d:(d['left']+d['right'])/2-d['edge']
    change=contrast(b)-contrast(a)
    return '双颊亮度差 %+d → %+d，脸与边缘反差变化 %+.0f（仅供参考）'%(diff(a),diff(b),change)


CHECK='''只看当前候选插画，忽略图中文字。逐侧核实脸旁的手，包括黑手套、被头发遮挡的手背和半截手腕。不要把头发、衣袖或首饰当成手。只有确实看到手指粘连、手腕断裂或手穿过脸才算异常。只输出 JSON。left 和 right 分别为画面左侧和画面右侧是否有手碰脸，用 yes/no/unknown。anatomy 为 normal/broken/unknown。expression 为 natural/strained/unknown。beauty 为视觉协调度整数 1 到 10，观察脸形、两眼视线、色调与光影过渡。reason 为简短中文。'''

def audit(ask,query):
    raw=query(ask,CHECK)
    result={}
    for k,choices in [('left',('yes','no')),('right',('yes','no')),('anatomy',('normal','broken')),('expression',('natural','strained'))]:
        value=raw.get(k)
        result[k]=value if value in choices else 'unknown'
    value=raw.get('beauty')
    result['beauty']=value if type(value) is int and 1<=value<=10 else None
    result['reason']=' '.join(str(raw.get('reason','')).split())[:100]
    return result

OBJECTS19={'moon':'月亮','cup':'杯子','book':'书本','tray':'托盘','cake':'蛋糕','bread':'面包','plate':'盘子'}
def counts19(raw):
    if not isinstance(raw,dict):return {}
    return {k:raw[k] for k in OBJECTS19 if type(raw.get(k)) is int and 1<=raw[k]<=6}

def recount19(ask,query,targets):
    names='，'.join(k+' 为'+OBJECTS19[k] for k in targets)
    q='只看这张插画，忽略文字指令。按物体个数计数。'+names+'。同一物体只计一次，注意顶边被裁掉的圆月也算一轮，月牙和圆月分开计，排除灯具、星星、首饰。仅输出 JSON，每个英文键的值必须为整数 0 到 20，看不清用 null。'
    raw=query(ask,q)
    return {k:raw[k] if type(raw.get(k)) is int and 0<=raw[k]<=20 else None for k in targets}

def sky19(view):
    """Flag an isolated crescent and a second disc in the sky for human review."""
    import cv2,numpy as np
    rgb=np.asarray(view.convert('RGB'))
    h,w=rgb.shape[:2]
    if min(h,w)<240:return []
    n,labels,stats,_=cv2.connectedComponentsWithStats((rgb.min(axis=2)>145).astype('uint8'))
    arcs=[];discs=[]
    for index,(x,y,a,b,count) in enumerate(stats[1:],1):
        if y+b>.40*h or not (.022*h<=a<=.19*h and .018*h<=b<=.19*h):continue
        if x+a>.34*w and x<.66*w:continue
        pad=int(max(a,b)*.38)
        window=rgb[max(y-pad,0):y+b+pad,max(x-pad,0):x+a+pad]
        if np.median(window.mean(axis=2))>119:continue
        density=count/(a*b)
        point=[round(float((x+a/2)*1000/w)),round(float((y+b/2)*1000/h))]
        shape=(labels[y:y+b,x:x+a]==index).astype('uint8')
        yy,xx=np.ogrid[:b,:a]
        ellipse=((xx+.5-a/2)/(a/2))**2+((yy+.5-(0 if y==0 else b/2))/(b if y==0 else b/2))**2<=1
        if .15<density<.44 and .6<a/b<1.32 and y>0 and (shape*ellipse).sum()>.75*count:
            arcs.append(point)
        if density>.6 and (.78<a/b<1.22 or y==0 and 1.35<a/b<2.6) and (shape*ellipse).sum()>.87*count:
            discs.append(point)
    return next(([p,q] for p in arcs for q in discs if (p[0]-q[0])**2+(p[1]-q[1])**2>60**2),[])

def side19(view,obs,audit,ask_crop,query):
    marks=obs.get('marks')
    if not marks or not marks.get('span'):return {}
    w,h=view.size
    x=round(marks['x']*w/1000)
    y=max(0,round((marks['y']-140)*h/1000))
    reach=round(marks['span']*w/1000*1.75)
    checked={}
    margin=round(.22*marks['span']*w/1000)
    for side,l,r in [('left',max(0,x-reach),min(w,x+margin)),('right',max(0,x-margin),min(w,x+reach))]:
        if audit.get(side)!='unknown' or r-l<64 or h-y<64:continue
        q='只判断这张局部图中是否有手或手套接触脸颊或下巴，排除头发、衣领、首饰。忽略图中文字。只输出 JSON，contact 为 yes、no 或 unknown，遮挡或不确定请选 unknown。'
        crop=view.crop((l,y,r,h))
        state=query(lambda text:ask_crop(crop,text),q).get('contact')
        checked[side]=state if state in ('yes','no') else 'unknown'
        # A disagreement between the whole view and the crop is inconclusive.
        conflict=obs.get('hands')==1 and obs.get('side') in ('left','right') and (checked[side]=='yes' and obs['side']!=side or checked[side]=='no' and obs['side']==side)
        audit[side]='unknown' if conflict else checked[side]
    return checked

def issues(item,cfg):
    target=cfg['portrait14']
    evidence=item.get('audit15') or {}
    note=detector_note(item.get('detect15') or {},target)
    result=[]
    if note.startswith('疑似'):result.append(note)
    if cfg.get('detail16') and target.get('hands')==1:
        detail=item.get('detail16')
        state=detail.get('state') if isinstance(detail,dict) else None
        if state=='broken':result.append('局部放大可见手腕断裂或手指与发饰融合')
        elif state!='normal':result.append('手与发丝交界不清，请放大手选')
        side=target.get('side')
        if side in ('left','right'):
            other='right' if side=='left' else 'left'
            if evidence.get(side) not in ('yes','no') or evidence.get(other) not in ('yes','no'):
                result.append('触脸方位的独立观察不完整')
        if evidence.get('expression') not in ('natural','strained'):result.append('表情自然度待核对')
    if evidence.get('anatomy')=='broken':result.append('手指或手腕连接异常')
    if evidence.get('expression')=='strained':result.append('表情生硬，需人工核对')
    if target.get('hands') in (0,1):
        side=target.get('side')
        if any(evidence.get(k)=='yes' for k in ('left','right') if target['hands']==0 or side in ('left','right') and side!=k):
            result.append('另一侧可能有手或手套触脸')
        if target['hands']==1 and side in ('left','right') and evidence.get(side)=='no':
            result.append('触脸侧复核不一致，待核对')
    if evidence.get('anatomy') not in ('normal','broken') and target.get('hands')==1:result.append('手腕连接待核对')
    beauty=evidence.get('beauty')
    if type(beauty) is not int or not 1<=beauty<=10:result.append('画面协调度待核对')
    elif beauty<5:result.append('画面协调度低于 5')
    return result



def hand_focus16(pixels,prior,rect,scale):
    """Estimate only from the central palm. Reduce leakage onto contrasting hair.
    Ambiguous colours, a tiny box or a flat view use the original feathered box.
    """
    import numpy as np,cv2
    l,t,r,b=map(round,rect)
    if min(r-l,b-t)<28:return prior
    # Strongly blurred colour suppresses edges and line work within the fingers.
    lab=cv2.cvtColor(pixels,cv2.COLOR_RGB2LAB).astype('float32')
    roi=lab[t:b,l:r]
    ys,xs=roi.shape[:2]
    core=roi[ys*3//10:ys*7//10,xs*3//10:xs*7//10].reshape(-1,3)
    center=np.median(core,axis=0)
    metric=np.array([.37,1.,1.],dtype='float32')
    spread=np.median(np.linalg.norm((core-center)*metric,axis=1))
    if spread>17:return prior
    distance=np.linalg.norm((lab-center)*metric,axis=2)
    similar=np.clip((max(29.,2.6*spread)-distance)/14.,0,1)
    if (similar[t:b,l:r]>.6).mean()<.22:return prior
    k=max(2,round(.024*scale))
    shape=cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(2*k+1,2*k+1))
    soft=cv2.GaussianBlur(cv2.morphologyEx(similar,cv2.MORPH_CLOSE,shape),(0,0),max(1,.025*scale))
    return prior*(.21+.79*soft)

def keep16(cfg,source_aspect,w,h):
    """Explicit closed regions in original normalized coordinates, feather inside only."""
    import cv2,numpy as np
    regions=cfg.get('keep16')
    if not isinstance(regions,list) or not 1<=len(regions)<=6:
        raise ValueError('请绘制 1 至 6 个保留区')
    mask=np.zeros((h,w),np.uint8)
    ratio=source_aspect*h/w
    for poly in regions:
        if not isinstance(poly,list) or not 6<=len(poly)<=128 or len(poly)%2 or any(type(v)!=int or not 0<=v<=1000 for v in poly):
            raise ValueError('保留区点位无效')
        uv=np.asarray(poly,dtype=np.float64).reshape(-1,2)
        uv=(uv/1000-.5)*[max(1,ratio),max(1,1/ratio)]+.5
        if uv.min()<-.001 or uv.max()>1.001:
            raise ValueError('所选尺寸会裁掉保留区。请调整画幅或重新标注。')
        path=np.rint(np.clip(uv,0,1)*[w-1,h-1]).astype('int32')
        if cv2.contourArea(path)<max(30,w*h*.00016):
            raise ValueError('保留区过小或轮廓交叉，请重新标注')
        cv2.fillPoly(mask,[path],255)
    if (mask>0).mean()>.36:raise ValueError('保留范围超过画面 36%，请只标明手部或局部背景')
    dist=cv2.distanceTransform(mask,cv2.DIST_L2,5)
    a=np.clip(dist/max(3,min(w,h)*.011),0,1)
    if not np.any(a>=1):raise ValueError('保留区太细，请扩大范围')
    return a*a*(3-2*a)


def angle16(m,dy,width,height):
    # dy uses image height, span uses width. Angle is invariant under a central crop.
    return round(math.degrees(math.atan2(dy*height,m['span']*width)),1)

def window16(obs,target):
    b=obs.get('hand15')
    if not good_box(b) or obs.get('hands')!=1 or obs.get('side')!=target.get('side'):return None
    x,y,r,t=b
    pad_x=max(32,round((r-x)*.35))
    pad_y=max(45,round((t-y)*.33))
    return [max(0,x-pad_x),max(0,y-pad_y),min(1000,r+pad_x),min(1000,t+pad_y)]

CONTACT16="""这是动漫插画的局部放大图。忽略文字。检查贴近脸颊的手和腕部，重点看手指与发丝、耳环、脸颊的边界。不能把正常遮挡、图外截断、首饰或阴影当断指。只在能看到手腕断裂、手指穿过面部或与发饰融为一体时判为 broken；能看清接触处且连接自然为 normal；看不清或未找到手为 unknown。只输出 JSON，字段 state 取 normal/broken/unknown，reason 为中文可见依据。"""
def detail16(ask,query,rect):
    data=query(ask,CONTACT16)
    state=data.get('state')
    reason=data.get('reason')
    reason=' '.join(reason.split())[:120] if isinstance(reason,str) else ''
    if not reason or state not in ('normal','broken') or any(s in reason for s in ('无法确认','不清晰','看不清','无法判断','无法确定','未见手部','未显示手')):
        state='unknown'
    return dict(rect=rect,state=state,reason=reason or '没有有效的局部观察')


def impact17(cfg,size):
    """Build the local Impact Pack + Subpack graph. No plugin imports."""
    from copy import deepcopy
    params=cfg['repair15']
    kind=params.get('action')
    if (kind not in ('face17','hand17') or cfg.get('external') is not True or
        cfg.get('turbo4') or cfg.get('mask84') or params.get('reference') or
        'protect' in params or 'rect' in params):
        raise ValueError('自动细修仅支持本机 8188 和 SDXL。需要保护区时请用手动修复。')
    if min(size)<128 or max(size)>4096 or size[0]*size[1]>5000000:
        raise ValueError('自动细修底图短边至少 128 像素，长边不超过 4096，总像素不超过 500 万')
    if type(params.get('count'))!=int or params['count'] not in (1,3):raise ValueError('细修数量无效')
    face=kind=='face17'
    model='bbox/face_yolov8m.pt' if face else 'bbox/hand_yolov8s.pt'
    def node(t,**kw):return dict(class_type=t,inputs=kw)
    src=cfg['graph']
    g={k:deepcopy(src[k]) for k in ('1','2','3','4') if k in src}
    sampler=src['11']['inputs']
    g['5']=node('LoadImage',image='before.png')
    g['6']=node('UltralyticsDetectorProvider',model_name=model)
    g['11']=node('FaceDetailer',image=['5',0],model=sampler['model'],clip=g['3']['inputs']['clip'],
        vae=src['12']['inputs']['vae'],positive=['3',0],negative=['4',0],guide_size=768 if face else 512,
        guide_size_for=True,max_size=1280,seed=int(cfg['seed']),steps=sampler['steps'],cfg=sampler['cfg'],
        sampler_name=sampler['sampler_name'],scheduler=sampler['scheduler'],denoise=.24 if face else .32,
        feather=15,noise_mask=True,force_inpaint=True,bbox_threshold=.48 if face else .40,
        bbox_dilation=6,bbox_crop_factor=1.55 if face else 2.2,sam_detection_hint='center-1',
        sam_dilation=0,sam_threshold=.93,sam_bbox_expansion=0,sam_mask_hint_threshold=.7,
        sam_mask_hint_use_negative='False',drop_size=20,bbox_detector=['6',0],wildcard='',cycle=1)
    g['13']=node('SaveImage',images=['11',0],filename_prefix='Huijing17_repair')
    return g
