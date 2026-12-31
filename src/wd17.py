"""Standalone local WD tagger. A network request is only allowed by the explicit installer."""
from pathlib import Path
import csv, json, sys, os, hashlib, tempfile, shutil

def read_labels(path):
    if not 0 < path.stat().st_size <= 8*1024*1024:raise ValueError('WD 标签表大小异常')
    names=[]
    with path.open(encoding='utf-8-sig',newline='') as f:
        for row in csv.DictReader(f):
            name=(row.get('name') or '').strip()
            category=(row.get('category') or '').strip()
            if not name or not category.isdigit():raise ValueError('标签表必须有 name 和 category 列')
            names.append((name,int(category)))
    if not names or not any(t==0 for _,t in names):raise ValueError('WD 标签表内没有普通标签')
    return names

def session17(path):
    import onnxruntime as ort
    ort.disable_telemetry_events()
    opt=ort.SessionOptions()
    opt.inter_op_num_threads=1
    opt.intra_op_num_threads=min(4,os.cpu_count() or 1)
    opt.log_severity_level=3
    if not 0<path.stat().st_size<=4*1024**3:raise ValueError('模型文件大小异常')
    # Only a single self-contained ONNX is supported; do not follow external data paths.
    model=ort.InferenceSession(path.read_bytes(),sess_options=opt,providers=['CPUExecutionProvider'])
    if len(model.get_inputs())!=1 or len(model.get_outputs())!=1:raise ValueError('请选择单输入单输出的 WD ONNX 模型')
    arg=model.get_inputs()[0]
    shape=arg.shape
    if (len(shape)!=4 or arg.type!='tensor(float)' or shape[3]!=3 or
        not isinstance(shape[1],int) or shape[1]!=shape[2] or not 32<=shape[1]<=1024):
        raise ValueError('需要 NHWC 三通道方形 WD 模型，请核对文件')
    return model,arg.name,shape[1]

def inputs17(path,size):
    import numpy as np
    from PIL import Image,ImageOps
    with Image.open(path) as im:
        if im.width*im.height>40000000 or max(im.size)>10000:raise ValueError('参考图尺寸过大')
        rgba=ImageOps.exif_transpose(im).convert('RGBA')
    rgba.thumbnail((size*3,size*3),Image.Resampling.LANCZOS)
    w,h=rgba.size
    side=max(w,h)
    square=Image.new('RGB',(side,side),'white')
    square.paste(rgba,((side-w)//2,(side-h)//2),rgba.getchannel('A'))
    rgb=square.resize((size,size),Image.Resampling.BICUBIC)
    return np.ascontiguousarray(np.asarray(rgb,dtype=np.float32)[None,:,:,::-1])

def score17(pred,labels,threshold):
    import numpy as np
    if not .05<=threshold<=1:raise ValueError('WD 门槛范围为 5% 至 100%')
    values=np.asarray(pred)
    if values.shape!=(1,len(labels)):raise ValueError('模型输出数量与标签表不一致，请使用同一版本的两个文件')
    if not np.isfinite(values).all() or values.min()<0 or values.max()>1:raise ValueError('模型未返回有效概率')
    found=[{'tag':name,'score':round(float(v),6)} for (name,cat),v in zip(labels,values[0])
           if cat==0 and float(v)>=threshold]
    return sorted(found,key=lambda row:-row['score'])[:256]


# WD v3 has separate sigmoid outputs. Never normalize the four ratings
# together, use them to infer a person's age, or put them in the prompt.
RATINGS24=('general','sensitive','questionable','explicit')
PAIR24=set("""hug hugging embrace kiss kissing holding_hands hand_holding looking_at_another eye_contact facing_another back-to-back cheek-to-cheek head_on_another's_shoulder lap_pillow piggyback princess_carry carrying_another bridal_carry couple intertwined_fingers arm_in_arm high_five group_hug sex oral penetration intercourse fellatio cunnilingus handjob paizuri anal fingering cowgirl_position missionary doggystyle reverse_cowgirl_position spooning straddling_another interlocked_fingers locked_arms french_kiss imminent_kiss kissing_cheek carrying_person shoulder_carry carrying_over_shoulder reverse_suspended_congress reverse_upright_straddle upright_straddle squatting_cowgirl_position mating_press sex_from_behind group_sex clothed_sex happy_sex thigh_sex breast_press""".split())
POSE24=set("""standing sitting lying on_back on_side on_stomach kneeling squatting crouching leaning_forward leaning_back leaning_to_the_side bent_over bending_over walking running dancing jumping floating reclining stretching standing_on_one_leg all_fours on_all_fours seiza wariza indian_style crossed_legs legs_apart spread_legs arm_up arms_up arms_behind_back crossed_arms hand_up hands_up waving v peace_sign pointing reaching turn_head looking_back from_behind hand_on_hip hands_on_hips hands_clasped masturbation straddling outstretched_arms v_arms w_arms hugging_object hugging_own_legs pillow_hug fetal_position leaning carrying holding bound_arms riding flying""".split())
FACE24=set("""smile grin smirk blush full-face_blush laughing open_mouth closed_mouth parted_lips closed_eyes half-closed_eyes one_eye_closed wink surprised embarrassed shy serious frown tongue_out tears crying angry sad pouting expressionless wide_eyes happy sweat nervous_smile licking_lips ahegao :d :o :p""".split())
def group24(name):
    n=name.casefold().replace(' ','_')
    if n in PAIR24 or 'another' in n or n.startswith(('hug_','kiss_','mutual_','assisted_','shared_','holding_each_')):return 'pair'
    if n in FACE24 or n.startswith(('looking_','smiling_','blush_','tearing_','facing_viewer')):return 'face'
    if n in POSE24 or n.startswith(('hand_','hands_','arm_','arms_','leg_','legs_','feet_','foot_','holding_','leaning_','lying_','knees_','kneeling_','head_tilt','sitting_','bent_','standing_','grabbing_','lifting_','spread_','masturbat')):return 'pose'
    return 'other'

def score24(pred,labels,job):
    import numpy as np
    limits={k:job.get(k+'24',v) for k,v in (('pose',25),('pair',20),('face',25))}
    limits['other']=job.get('percent',35)
    if any(type(v) is not int or not 5<=v<=100 for v in limits.values()):raise ValueError('各类门槛须为 5 到 100 的整数')
    values=np.asarray(pred)
    if not labels or values.shape!=(1,len(labels)):raise ValueError('模型输出和词表不匹配')
    if not np.isfinite(values).all() or values.min()<0 or values.max()>1:raise ValueError('无效的 WD 输出')
    limits={k:float(np.asarray(v/100,dtype=values.dtype if values.dtype.kind=='f' else float)) for k,v in limits.items()}
    ratings={};tags=[];ambiguous=set()
    for (name,cat),value in zip(labels,values[0]):
        key=name.strip().casefold()
        if key in RATINGS24:
            if cat==9:
                if key in ratings:ambiguous.add(key)
                ratings[key]=round(float(value),6)
            continue
        if cat!=0:continue
        group=group24(name)
        if float(value)>=limits[group]:
            tags.append(dict(tag=name,score=round(float(value),6),group24=group))
    for k in ambiguous:ratings.pop(k,None)
    tags.sort(key=lambda v:-v['score'])
    return dict(ratings24=ratings,tags=tags[:256],total24=len(tags))


def joints24(points,confidence,width,height):
    """COCO body keypoints only. Distances in the image are not contact evidence."""
    import numpy as np
    p=np.asarray(points);s=np.asarray(confidence)
    if p.ndim!=3 or p.shape[-1]!=2 or p.shape[1]<17 or s.shape!=p.shape[:2]:raise ValueError('关键点维度不匹配')
    bodies=[]
    for xy,sc in zip(p[:,:17],s[:,:17]):
        valid=(sc>=.32)&np.isfinite(sc)&np.isfinite(xy).all(axis=1)&(xy[:,0]>=0)&(xy[:,1]>=0)&(xy[:,0]<width)&(xy[:,1]<height)
        core=[i for i in (5,6,11,12) if valid[i]]
        if len(core)<2 or valid[5:].sum()<4:continue
        center=xy[core].mean(axis=0)
        span=max(float(np.ptp(xy[core],axis=0).max()),.04*min(width,height))
        wrists=[xy[i] for i in (9,10) if valid[i]]
        bodies.append((float(center[0]),span,wrists))
    if not bodies:return {'note':'DWPose 可见关节不足，人数与接触请人工核对。'}
    bodies.sort(key=lambda b:b[0])
    detail=[];close=[]
    for i,(x,span,wrists) in enumerate(bodies):
        pos='左' if x<width*.4 else ('右' if x>width*.6 else '中')
        detail.append(str(i+1)+'号（'+pos+'）'+str(len(wrists))+' 个腕点')
        for j,(_,other,ww) in enumerate(bodies[:i]):
            if any(np.linalg.norm(a-b)<.36*min(span,other) for a in wrists for b in ww):
                close.append(str(j+1)+'和'+str(i+1))
    note='DWPose 前景候选 '+str(len(bodies))+' 人   '+'   '.join(detail)
    if close:note+='   '+'、'.join(close)+' 号腕部靠近，接触待核对。'
    return dict(note=note,count=len(bodies),near=close)

def foreground24(boxes):
    import numpy as np
    if boxes is None or len(boxes)==0:return np.empty((0,4),np.float32)
    areas=(boxes[:,2]-boxes[:,0])*(boxes[:,3]-boxes[:,1])
    keep=[k for k in np.argsort(-areas) if areas[k]>0 and areas[k]>=.35*areas.max()][:4]
    return boxes[keep]

def dwpose24(image,review_pair=False):
    import runpy
    import numpy as np
    import onnxruntime as ort
    from PIL import Image,ImageOps
    roots=[Path(os.environ[k])/'custom_nodes'/'comfyui_controlnet_aux' for k in ('HUIJING_BASE20','HUIJING_CODE20') if os.environ.get(k)]
    src=next((r/'src/custom_controlnet_aux/dwpose/dw_onnx' for r in roots if (r/'src/custom_controlnet_aux/dwpose/dw_onnx/cv_ox_det.py').is_file()),None)
    models=next((r/'ckpts/yzd-v/DWPose' for r in roots if all((r/'ckpts/yzd-v/DWPose'/f).is_file() for f in ('yolox_l.onnx','dw-ll_ucoco_384.onnx'))),None)
    if src is None or models is None:return {'note':'缺少本地 DWPose 插件或权重，已跳过骨架复核。'}
    det=runpy.run_path(str(src/'cv_ox_det.py'))['inference_detector']
    est=runpy.run_path(str(src/'cv_ox_pose.py'))['inference_pose']
    ort.disable_telemetry_events()
    options=ort.SessionOptions()
    options.intra_op_num_threads=min(4,os.cpu_count() or 1);options.inter_op_num_threads=1;options.log_severity_level=3
    def session(name):return ort.InferenceSession((models/name).read_bytes(),sess_options=options,providers=['CPUExecutionProvider'])
    with Image.open(image) as raw:
        if raw.width*raw.height>40000000 or max(raw.size)>10000:raise ValueError('参考图过大')
        im=ImageOps.exif_transpose(raw).convert('RGB')
    im.thumbnail((1280,1280))
    img=np.ascontiguousarray(np.asarray(im)[:,:,::-1])
    ds=session('yolox_l.onnx')
    boxes=foreground24(det(ds,img))
    upper=None
    # A wide dress or a shared silhouette can hide the second full body.
    # Cross-check a separate crop, never sum detections from the two views.
    if len(boxes)<2 and review_pair and im.height>=240:
        upper=foreground24(det(ds,img[:int(.60*im.height)]))
    del ds
    if len(boxes)==0 and (upper is None or not len(upper)):return {'note':'DWPose 未检出可靠人体，请人工核对。'}
    es=session('dw-ll_ucoco_384.onnx')
    def evaluate(regions):
        points,conf=est(es,regions,img)
        return joints24(points,conf,im.width,im.height)
    result=evaluate(boxes) if len(boxes) else {'note':'全图未检出可靠人体。'}
    if upper is not None and len(upper)>1:
        review=evaluate(upper)
        if review.get('count',0)>max(result.get('count',0),1):
            review['note']='上半幅复核 · '+review['note']
            result=review
    return result

def inspect24(job):
    labels=read_labels(Path(job['csv']))
    model,name,size=session17(Path(job['model']))
    img=inputs17(job['image'],size)
    result=score24(model.run(None,{name:img})[0],labels,job)
    del model,img
    if job.get('skeleton24') is not True:
        pose={'note':'DWPose 已关闭'}
    else:
        try:pose=dwpose24(job['image'],job.get('people24',-1)>=2 or any(t['group24']=='pair' for t in result['tags']))
        except Exception as exc:
            pose={'note':'DWPose 未完成（'+type(exc).__name__+'），保留 WD 结果。'}
    result['pose24']=pose
    return result

def run17(job):
    labels=read_labels(Path(job['csv']))
    model,name,size=session17(Path(job['model']))
    img=inputs17(job['image'],size)
    return score17(model.run(None,{name:img})[0],labels,job['percent']/100)


REV='7f6b584d0bd3f55c4531f14ba3d4761b2bccdc0f'
SHA='35f23693620b668f4d53fd3c62bf65e40af739bc52c7eb0fbc49258b58d065b6'
def trusted(url):
    from urllib.parse import urlsplit
    x=urlsplit(url)
    host=x.hostname or ''
    return (x.scheme=='https' and x.port in (None,443) and not x.username and not x.password
            and (host=='huggingface.co' or host.endswith(('.hf.co','.huggingface.co'))))

def fetch17(path,limit):
    import urllib.request as web
    class Restricted(web.HTTPRedirectHandler):
        def redirect_request(self,req,fp,code,msg,headers,newurl):
            if not trusted(newurl):raise ValueError('下载重定向到非官方地址，已停止')
            return super().redirect_request(req,fp,code,msg,headers,newurl)
    url='https://huggingface.co/SmilingWolf/wd-vit-tagger-v3/resolve/'+REV+'/'+path.name
    total=0
    dig=hashlib.sha256()
    with web.build_opener(Restricted()).open(url,timeout=40) as remote, path.open('xb') as f:
        if not trusted(remote.geturl()):raise ValueError('地址无效')
        while True:
            block=remote.read(1024**2)
            if not block:break
            total+=len(block)
            if total>limit:raise ValueError('下载文件大小异常')
            dig.update(block)
            f.write(block)
    return dig.hexdigest()

def install17(parent):
    parent.mkdir(parents=True,exist_ok=True)
    target=parent/('wd-vit-tagger-v3-'+REV[:7])
    if target.exists():raise ValueError('目标已存在，请直接选择该目录下的模型或另选本地模型。')
    stage=Path(tempfile.mkdtemp(dir=parent,prefix='.partial-'))
    try:
        csvfile,onnx=stage/'selected_tags.csv',stage/'model.onnx'
        fetch17(csvfile,1024**2)
        labels=read_labels(csvfile)
        if fetch17(onnx,410000000)!=SHA:raise ValueError('模型校验不通过，已取消安装')
        session,_,_=session17(onnx)
        if session.get_outputs()[0].shape[-1]!=len(labels):raise ValueError('标签总数不匹配，已取消安装')
        stage.rename(target)
        return str(target/'model.onnx')
    finally:
        if stage.exists():shutil.rmtree(stage,ignore_errors=True)

def offline(event,args):
    if event in ('socket.connect','socket.getaddrinfo','subprocess.Popen','os.system'):
        raise PermissionError('离线识图禁止外部连接或进程')

if __name__=='__main__':
    request,result=map(Path,sys.argv[1:3])
    try:
        job=json.loads(request.read_text(encoding='utf-8-sig'))
        if job.get('action')=='install-v3':
            answer={'model':install17(Path(job['folder']))}
        else:
            sys.addaudithook(offline)
            answer=inspect24(job) if job.get('mode24') is True else {'tags':run17(job)}
    except Exception as exc:
        answer={'error':str(exc)[:360] or type(exc).__name__}
    result.write_text(json.dumps(answer,ensure_ascii=False),encoding='utf-8')

