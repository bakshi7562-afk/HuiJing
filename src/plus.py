"""Local reference checks. No model or network access at import."""
import json,math
from pathlib import Path
import numpy as np
import cv2
from PIL import Image, ImageOps

def stencil(path,size):
    if not path:return None
    with Image.open(path) as f:
        if f.width*f.height>32000000:raise ValueError('蒙版过大')
        m=ImageOps.exif_transpose(f)
        if m.size!=size:raise ValueError('蒙版和参考图尺寸不同，请使用原尺寸蒙版')
        band=m.getchannel('A') if 'A' in m.getbands() and m.getchannel('A').getextrema()[0]<255 else m.convert('L')
        a=np.asarray(band)>0
        if a.all() or not a.any():raise ValueError('蒙版需要同时包含修改区和保护区')
        return a

def metrics(ref,new,mask=None,save=None):
    if ref.size!=new.size:raise ValueError('像素核查需要相同尺寸，不能缩放后宣称原样保留')
    w,h=ref.size
    if w*h>16000000:raise ValueError('单次核查上限 1600 万像素，请先裁切同一区域')
    a,b=np.asarray(ref.convert('RGB')),np.asarray(new.convert('RGB'))
    d=cv2.absdiff(a,b).max(2)
    r={'size':[w,h],'changes':int(np.count_nonzero(d)),'avg':round(float(d.mean()),3)}
    if mask is not None:
        if mask.shape!=d.shape or mask.all() or not mask.any():raise ValueError('无效选区')
        locked=d[~mask]
        r.update(protected=int(locked.size),violations=int(np.count_nonzero(locked)),peak=int(locked.max()),inside=round(float(d[mask].mean()),3))
        band=mask & ~cv2.erode(mask.astype('uint8'),np.ones((7,7),np.uint8)).astype(bool)
        if band.any():r['rim95']=int(np.percentile(d[band],95))
    gray=lambda x:cv2.cvtColor(x,cv2.COLOR_RGB2GRAY)
    g,k=gray(a),gray(b)
    r['light']=round(float(k.mean()-g.mean()),2)
    edge=lambda x:cv2.Canny(x,60,135)
    e,f=edge(g),edge(k)
    def hit(e,f):
        if not e.any():return None
        return round(float((cv2.dilate(f,np.ones((5,5),'uint8'))[e!=0]>0).mean())*100,2)
    r['edge']=hit(e,f)
    r['precision']=hit(f,e)
    if save:
        heat=cv2.applyColorMap(cv2.convertScaleAbs(d,alpha=3),cv2.COLORMAP_INFERNO)[:,:,::-1].copy()
        if mask is not None:heat[(d>0)&~mask]=[0,255,255]
        Image.fromarray(heat).save(save/'delta.png')
        Image.fromarray(np.stack([e,f,f],axis=-1)).save(save/'edge.png')
    return r

def geometry(one,two,size):
    if not one or not two:return {}
    a,p=one;b,q=two
    good=(np.ravel(p)>.5)&(np.ravel(q)>.5)
    diag=math.hypot(*size)
    info={}
    for key,indices in [('body',range(5,13)),('wrist',(9,10)),('eyes',(1,2)),('fingers',range(91,133))]:
        ids=[i for i in indices if i<len(good) and good[i]]
        if len(ids)>=(4 if key in ('fingers','body') else 2):
            info[key]=round(float(np.linalg.norm(b[ids]-a[ids],axis=1).mean()*100/diag),3)
    if good[1:3].all():
        d=a[2]-a[1];e=b[2]-b[1]
        if min(np.linalg.norm(d),np.linalg.norm(e))>=12:
            info['tilt']=round(float(abs((math.degrees(math.atan2(*d[::-1])-math.atan2(*e[::-1]))+180)%360-180)),2)
            info['scale']=round(float(100*np.linalg.norm(e)/np.linalg.norm(d)),2)
    return info

def inspect37(c,o,env):
    read=env['source84']
    a,b=map(read,(c['source'],c['target']))
    m=stencil(c.get('allow'),a.size)
    scaled=a.size!=b.size
    if scaled:
        if m is not None:raise ValueError('有蒙版时要求两张图原尺寸一致，清空蒙版后可近似比较构图。')
        if abs((a.width*b.height)/(a.height*b.width)-1)>.02:raise ValueError('画幅比例差异大，请先用原图对照核对裁切。')
        a=a.resize(b.size,Image.Resampling.LANCZOS)
    r=metrics(a,b,m,o)
    r['rescaled']=scaled
    if c.get('pose37'):
        ones=np.ones((a.height,a.width),bool)
        r.update(geometry(env['arms29'](a,ones),env['arms29'](b,ones),a.size))
        if 'eyes' not in r:
            try:r.update(face50((a,b),env['root'],o,env['stop']))
            except Exception:env['stop']()
    lines=['尺寸 %d × %d    变化 %d 像素'%(*a.size,r['changes']),
           '平均最大通道差 %.3f    亮度偏移 %+.2f'%(r['avg'],r['light'])]
    if scaled:lines.insert(0,'已缩放参考图，仅作构图比较，无像素保真结论')
    if 'faceScale' in r:lines+=['脸框估计 · 水平 %+.2f%%，垂直 %+.2f%%，尺寸 %.2f%%'%(r['faceX'],r['faceY'],r['faceScale'])]
    if m is not None:lines+=['保护区改动 {violations} / {protected} 像素，最大差 {peak}'.format(**r),'选区内沿 3 px 差值 P95  '+str(r.get('rim95','—'))]
    else:lines+=['未指定蒙版，保护区未核验']
    for key,label,unit in [('edge','原边缘保留 ±2 px','%'),('precision','新边缘匹配','%'),('tilt','双眼连线角度差','°'),('scale','眼间距相对原图','%'),('eyes','眼位置偏移','%'),('body','肢体偏移','%'),('wrist','手腕偏移','%'),('fingers','手指偏移','%')]:
        if r.get(key)!=None:lines+=[label+'  '+str(r[key])+unit]
    lines+=['位置按画面对角线计。未识别项省略。','热图中青色表示越界改动。','轮廓图中白色重合、红色原图、青色成图。','视线、表情和角色身份请放大核对。']
    (o/'metrics.json').write_text(json.dumps(r,indent=2),encoding='utf8')
    (o/'report.txt').write_text('\n'.join(lines),encoding='utf8')
def lab(c,o,env):
    if c.get('group45'):return rank45(c,o,env)
    if c.get('restore45'):return repair45(c,o,env)
    return inspect37(c,o,env)


def extent38(im,mask,veto,person,root,mode):
    # Independent flipped prediction can only contribute a narrow attached fringe.
    rad=max(2,min(mask.shape)//90)
    if person is not None:
        k=np.ones((2*rad+1,2*rad+1),np.uint8)
        near=cv2.dilate(mask.astype('uint8'),k)>0
        candidates=near & person & ~veto
        _,ids=cv2.connectedComponents((mask|candidates).astype('uint8'))
        mask=np.isin(ids,np.unique(ids[mask])) & ~veto
    if mode=='body':return mask
    if mode not in ('head','face'):raise ValueError('未知区域模式')
    from ultralytics import YOLO
    weights=root/'models/ultralytics/bbox/face_yolov8m.pt'
    if not weights.is_file():raise ValueError('缺少本机面部模型，可选整人或手绘')
    rows=YOLO(str(weights),task='detect').predict(source=im,device='cpu',imgsz=960,conf=.35,verbose=False)[0]
    return limit38(mask,rows.boxes.data.cpu().tolist(),mode)

def limit38(mask,boxes,mode):
    valid=[]
    for l,t,r,b,*_ in boxes:
        x,y=round((l+r)/2),round((t+b)/2)
        if 0<=x<mask.shape[1] and 0<=y<mask.shape[0] and mask[y,x]:
            valid.append(((r-l)*(b-t),x,y,r-l,b-t))
    valid.sort(reverse=True)
    if not valid or len(valid)>1 and valid[1][0]>.55*valid[0][0]:raise ValueError('无法唯一定位面部，请手绘范围')
    _,x,y,w,h=valid[0]
    size=(.50,.51) if mode=='face' else (1.05,1.06)
    a=np.zeros(mask.shape,'uint8')
    cv2.ellipse(a,(x,y if mode=='face' else round(y-h*.23)),(round(w*size[0]),round(h*size[1])),0,0,360,1,-1)
    m=mask & (a>0)
    if m.sum()<max(200,mask.size*.002):raise ValueError('面部选区过小，请手工检查')
    return m



def relight41(base,gen,alpha,level):
    if type(level)!=int or not 1<=level<=3:raise ValueError('无效明暗控制')
    # Subsample before blurring to keep fine hair, eye and fabric patterns out.
    w,h=base.size
    small=(max(1,w//6),max(1,h//6))
    def luminance(im):
        a=np.asarray(im.convert('L').resize(small,Image.Resampling.BOX),np.float32)
        return cv2.GaussianBlur(a,(0,0),max(1,min(small)*.038))
    g=luminance(gen);a=luminance(base)
    diff=cv2.resize(np.clip((a-g)*[0,.24,.43,.34][level],-19,19),(w,h))
    rgb=np.asarray(gen)
    warm=0
    if level==3:
        warm=cv2.resize(np.clip((a-85)/110,0,1),(w,h))[:,:,None]*np.array([5.,1.,-4.],np.float32)
    gain=(np.asarray(alpha,dtype=np.float32)/255.)[:,:,None]
    res=np.rint(rgb+gain*(diff[:,:,None]+warm))
    return Image.fromarray(np.uint8(np.clip(res,0,255)))



def repair45(c,o,env):
    a,b=[env['source84'](c[k]) for k in ['source','target']]
    m=stencil(c.get('allow'),a.size)
    if m is None or a.size!=b.size:raise ValueError('局部还原需要同尺寸蒙版和底图')
    # Feather inside the editable range only. No blending over locked pixels.
    alpha=np.minimum(1,cv2.distanceTransform(m.astype('uint8'),cv2.DIST_L2,5)/3.)
    fixed=Image.composite(b,a,Image.fromarray(np.uint8(np.rint(alpha*255))))
    name=o/'repair.png'
    fixed.save(name)
    new=dict(c,target=str(name))
    inspect37(new,o,env)
    result=json.loads((o/'metrics.json').read_text(encoding='utf8'))
    if result['violations']:raise ValueError('保护区核查失败，未应用结果')
    import hashlib
    folder=o/'swap84';folder.mkdir(exist_ok=True)
    a.save(folder/'base.png')
    Image.fromarray(m).convert('L').save(folder/'mask.png')
    (folder/'repair.png.ok').write_text(hashlib.sha256(name.read_bytes()).hexdigest(),encoding='ascii')

def rank45(c,o,env):
    files=c['group45']
    if not isinstance(files,list) or not 1<=len(files)<=24:raise ValueError('一次可比较 1 至 24 张图')
    a=env['source84'](c['source'])
    m=stencil(c.get('allow'),a.size)
    rows=[];skips=[]
    for i,x in enumerate(files):
        env['stop']()
        try:
            b=env['source84'](x)
            r=metrics(a,b,m)
            r['index']=i
            r['file']=Path(x).name
            # Near duplicates and frozen-zone changes require review.
            r['same']=not r['changes']
            r['similarity']=round(.6*(r['edge'] or 0)+.4*(r['precision'] or 0),2)
            rows.append(r)
        except (OSError,ValueError) as ex:skips.append('跳过 '+Path(x).name+'  '+str(ex))
    if not rows:raise ValueError('没有同尺寸的有效候选')
    rows.sort(key=lambda x:(x.get('violations',0)>0,x['same'],-x['similarity'],abs(x['light'])))
    lines=['构图相似度排序 · 仅作初筛','以轮廓匹配为主，不评判角色身份或美感。','保护区未检查' if m is None else '越界候选排后']
    for i,x in enumerate(rows,1):
        lines.append('%d. %s  %.2f  %s%s'%(i,x['file'],x['similarity'],'原图重复 ' if x['same'] else '','越界 '+str(x['violations']) if x.get('violations') else ''))
    (o/'ranking.json').write_text(json.dumps(rows,ensure_ascii=False,indent=2),encoding='utf8')
    (o/'report.txt').write_text(chr(10).join(lines+skips),encoding='utf8')
    inspect37(dict(c,target=files[rows[0]['index']],pose37=False),prepare_best45(o),env)
def prepare_best45(o):
    p=o/'best';p.mkdir(exist_ok=True);return p



def face50(images,root,out,stop):
    import os
    weights=root/'models/ultralytics/bbox/face_yolov8m.pt'
    if not weights.is_file():return {}
    os.environ.update(YOLO_OFFLINE='true',YOLO_CONFIG_DIR=str(out/'yolo'),YOLO_AUTOINSTALL='false',YOLO_VERBOSE='false')
    from ultralytics import YOLO,settings
    settings.update({'sync':False})
    det=YOLO(str(weights),task='detect')
    def one(im):
        stop()
        rows=det.predict(source=im,device='cpu',imgsz=960,conf=.45,verbose=False)[0].boxes.xyxyn.tolist()
        out=[]
        for l,t,r,b in rows:
            if (r-l)*(b-t)>.001:out.append(((r-l)*(b-t),(r+l)/2,(b+t)/2))
        out.sort(reverse=True)
        return out[0] if out and (len(out)==1 or out[0][0]>2*out[1][0]) else None
    a,b=map(one,images)
    if not a or not b:return {}
    return dict(faceX=round(100*(b[1]-a[1]),2),faceY=round(100*(b[2]-a[2]),2),faceScale=round(math.sqrt(b[0]/a[0])*100,2))

