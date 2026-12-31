"""Per-image KREA2 region plans. White pixels in allow.png receive the final render.
Every rerender starts from the same source latent, never from an earlier style."""
from pathlib import Path
import os, json, copy
import numpy as np
from PIL import Image, ImageOps, PngImagePlugin, ImageDraw

# Fixed, model-only style adapters. Job files never provide a LoRA path.
BRUSHES36={2:('krea2_darkbrush.safetensors',.65),6:('krea2_softwatercolor.safetensors',.88)}
def brushes36(plan):
    return plan.get('tune36',{}).get('brushes',[])

def validate(plan):
    if not isinstance(plan,dict) or type(plan.get('style'))!=int or not 0<=plan['style']<=8:
        raise ValueError('细化方向无效')
    if any(type(plan.get(k))!=bool for k in ('face','hands','background','only')):
        raise ValueError('保护开关无效')
    if type(plan.get('prop51',False))!=bool or (plan.get('prop51') and plan['only']):
        raise ValueError('蛋糕保护与仅框内细化不能同时使用')
    boxes=plan.get('boxes')
    if not isinstance(boxes,list) or len(boxes)>32:raise ValueError('最多标记 32 个区域')
    codes=set()
    for box in boxes:
        if not isinstance(box,list) or len(box)!=5 or any(type(n)!=int for n in box):raise ValueError('局部区域格式异常')
        k,x,y,r,b=box
        if not (-2<=k<=6 and 0<=x<r<=10000 and 0<=y<b<=10000):raise ValueError('局部范围已越界')
        if k>=0 and k!=plan['style']:codes.add(str(k))
    if plan['only'] and not any(box[0]!=-2 for box in boxes):raise ValueError('仅框内细化需要标出细化区域')
    layers=plan.get('layers')
    if len(codes)>3 or not isinstance(layers,dict) or set(layers)!=codes:raise ValueError('局部画风配置不完整或超过三种')
    if 'tune36' in plan:
        tune=plan['tune36']
        if not isinstance(tune,dict) or set(tune)-{'ornaments'}!={'recipe','brushes'} or type(tune['recipe'])!=int or tune['recipe']!=1 or type(tune.get('ornaments',False))!=bool:
            raise ValueError('不支持的细化配置版本')
        ids=tune['brushes']
        if not isinstance(ids,list) or len(ids)>2 or any(type(i)!=int or i not in BRUSHES36 or (i!=plan['style'] and str(i) not in codes) for i in ids) or len(ids)!=len(set(ids)):
            raise ValueError('风格 LoRA 与本次选定画风不一致')
    for opt in layers.values():
        if not isinstance(opt,dict) or type(opt.get('noise'))!=int or not 1<=opt['noise']<=100 or not isinstance(opt.get('detail'),str) or not 0<len(opt['detail'].strip())<=4000:
            raise ValueError('局部细化参数无效')
    return plan

def predict(image,base,folder,plan,stop):
    """Local CPU inference. Never fetch weights and never guess if a requested guard is unavailable."""
    needed=[]
    if plan['background'] and not plan['only']:needed.append(('person','segm/person_yolov8m-seg.pt'))
    if plan['face']:needed.append(('face','bbox/face_yolov8m.pt'))
    if plan['hands']:needed.append(('hands','bbox/hand_yolov8s.pt'))
    if not needed:return {}
    # With face lock off, do not mistake detailed eyelashes for an ornament.
    # This detection is optional and never prevents a render when no face is found.
    if not plan['face'] and plan.get('tune36',{}).get('ornaments') and not plan['only'] and (base/'models/ultralytics/bbox/face_yolov8m.pt').is_file():
        needed.append(('face','bbox/face_yolov8m.pt'))
    for k,name in needed:
        if not (base/'models/ultralytics'/name).is_file():
            raise RuntimeError('找不到 '+name+'，请改用手动框选，或取消相应自动保护。')
    os.environ.update(YOLO_OFFLINE='true',YOLO_AUTOINSTALL='false',YOLO_VERBOSE='false',YOLO_CONFIG_DIR=str(folder/'yolo'))
    from ultralytics import YOLO,settings
    settings.update({'sync':False})
    im=image.copy()
    im.thumbnail((1600,1600),Image.Resampling.LANCZOS)
    results={}
    for kind,file in needed:
        stop()
        model=YOLO(str(base/'models/ultralytics'/file),task='segment' if kind=='person' else 'detect')
        if kind=='person':
            candidates=[]
            for scale in (640,960):
                stop()
                row=model.predict(source=im,device='cpu',imgsz=scale,classes=[0],conf=.30,retina_masks=True,verbose=False)[0]
                if row.masks is None:continue
                for m,c in zip(row.masks.data.cpu().numpy(),row.boxes.conf.tolist()):
                    if m.shape==(im.height,im.width) and .008<(m>.5).mean()<.985:candidates.append((float(c),m>.5))
            if not candidates:raise RuntimeError('无法可靠分割人物。请用「仅细化框内」指定范围，或取消背景保护。')
            # Union high-confidence silhouettes from both scales, discarding weak detections.
            best=max(candidates,key=lambda item:item[0])[0]
            mask=np.logical_or.reduce([m for c,m in candidates if c>=max(.30,best-.12)])
            results['person']=Image.fromarray(mask.astype('uint8')*255).resize(image.size,Image.Resampling.NEAREST)
        else:
            threshold=.56 if kind=='face' else .65
            found=model.predict(source=im,device='cpu',imgsz=960,conf=threshold,verbose=False)[0]
            boxes=[]
            for coords,score in zip(found.boxes.xyxyn.tolist(),found.boxes.conf.tolist()):
                x,y,r,b=coords
                if (r-x)*(b-y)<.00065:continue
                boxes.append([round(z,6) for z in [x,y,r,b,score]])
            # A small decoration between two clear hands can be a false third detection.
            # Only remove weak, much smaller boxes when a pair already agrees in scale.
            if kind=='hands' and len(boxes)>2:
                area=lambda z:(z[2]-z[0])*(z[3]-z[1])
                second=sorted((area(z) for z in boxes),reverse=True)[1]
                boxes=[z for z in boxes if z[4]>=.82 or area(z)>=.16*second]
            if not boxes:
                if kind=='face' and not plan['face']:continue
                raise RuntimeError(('未检出可靠人脸' if kind=='face' else '未检出可靠手部')+'，请先框选保护，再取消对应的自动检测。')
            results[kind]=boxes
        del model
    return results

def soften(mask,radius):
    import cv2
    if mask.all() or not mask.any():return mask.astype('uint8')*255
    dist=cv2.distanceTransform(mask.astype('uint8'),cv2.DIST_L2,5)
    s=np.clip(dist/radius,0,1)
    return np.rint(255*(s*s*(3-2*s))).astype('uint8')

def masks(size,plan,detected,previous=None):
    validate(plan)
    w,h=size
    if plan['only']:valid=np.zeros((h,w),bool)
    elif plan['background']:valid=np.array(detected['person'])>=128
    else:valid=np.ones((h,w),bool)
    locked=Image.new('L',size)
    draw=ImageDraw.Draw(locked)
    for kind in ('face','hands'):
        if not plan[kind]:continue
        for x,y,r,b,_ in detected[kind]:
            dx,dy=(r-x)*w,(b-y)*h
            if kind=='face':
                # Include the entire eye line, brows, cheeks and chin. Feather only outside the lock.
                draw.rounded_rectangle((int(x*w-.04*dx),int(y*h-.02*dy),int(r*w+.04*dx),int(b*h+.035*dy)),
                                       radius=round(min(dx,dy)*.24),fill=255)
            else:
                draw.rounded_rectangle((int(x*w-.035*dx),int(y*h-.045*dy),int(r*w+.035*dx),int(b*h+.045*dy)),
                                       radius=round(min(dx,dy)*.12),fill=255)
    stronger='tune36' in plan and any(k in {2,4,5,6,7} for k in [plan['style'],*map(int,plan['layers'])])
    # Only soften outwards. The auto-locked face and hands remain identical to the input.
    guard=np.array(locked) if stronger and (plan['face'] or plan['hands']) else None
    owner=np.full((h,w),-1,dtype='int8')
    for kind,x,y,r,b in plan['boxes']:
        x,y=x*w//10000,y*h//10000
        r,b=(r*w+9999)//10000,(b*h+9999)//10000
        if kind==-2:draw.rectangle((x,y,r-1,b-1),fill=255)
        else:
            valid[y:b,x:r]=True
            owner[y:b,x:r]=-1 if kind==plan['style'] else kind
    valid &= np.array(locked)==0
    if plan.get('prop51'):
        prop=detected.get('prop51')
        if not isinstance(prop,Image.Image) or prop.size!=size or prop.mode!='L' or not prop.getbbox():
            raise ValueError('没有有效的蛋糕保护区，请重新预览')
        valid &= np.asarray(prop)==0
    if previous is not None:valid &= np.array(previous)>127
    if not valid.any():raise ValueError('保护区覆盖了全部细化范围，请检查标记。')
    fade=max(3,round(min(size)*.009))
    alpha=soften(valid,fade)
    if guard is not None:alpha=np.minimum(alpha,soften(guard==0,fade*3.5))
    if previous is not None:alpha=np.minimum(alpha,np.asarray(previous))
    layers={}
    # Given local weight w, combine the requested mix for the main (a) and
    # local (b) styles as (1-w)*a + w*b. The compositor receives w*b/mix.
    # This also handles a fidelity box over a strong style and vice versa.
    fidelity='tune36' in plan and (plan['style']==0 or '0' in plan['layers'])
    main=.30 if plan['style']==0 else 1.
    mix=np.full((h,w),main,dtype=np.float32) if fidelity else None
    for code in sorted(plan['layers']):
        local=(owner==int(code))&valid
        if not local.any():raise ValueError('局部画风区域已被保护或被后画的区域完全覆盖，请调整框选。')
        weight=soften(owner==int(code),fade)
        if fidelity:
            lut=np.arange(256,dtype=np.float32)/255
            local_mix=.30 if code=='0' else 1.
            combined=(1-lut)*main+lut*local_mix
            used=weight>0
            mix[used]=combined[weight[used]]
            weight=np.rint(255*lut*local_mix/combined).astype(np.uint8)[weight]
        layers[code]=Image.fromarray(weight)
    if fidelity:alpha=np.where(alpha>0,np.maximum(1,np.rint(alpha*mix)),0).astype('uint8')
    return Image.fromarray(alpha),layers

def existing(folder,size):
    for name,invert in [('swap84/mask.png',False),('zones15/keep.png',True)]:
        if (folder/name).is_file():
            with Image.open(folder/name) as x:mask=x.convert('L')
            if abs(mask.width*size[1]/(mask.height*size[0])-1)>.02:raise ValueError('原保护区比例不一致')
            if invert:return ImageOps.invert(mask.resize(size,Image.Resampling.BILINEAR))
            return Image.fromarray(soften(np.array(mask.resize(size,Image.Resampling.NEAREST))>127,max(2,round(min(size)*.006))))

def ornament_guard36(photo,plan,faces=()):
    """Suggest compact high-detail areas, without assuming what objects they depict."""
    import cv2
    w,h=photo.size
    if plan['only'] or min(w,h)<120:return None
    scale=min(1280/max(w,h),720/min(w,h),1.5)
    view=photo.convert('L').resize((round(w*scale),round(h*scale)),Image.Resampling.BOX)
    small=np.asarray(view)
    pts=cv2.goodFeaturesToTrack(small,maxCorners=4500,qualityLevel=.024,minDistance=3.8,blockSize=3)
    if pts is None or len(pts)<24:return None
    corners=np.zeros(small.shape,np.float32)
    x,y=pts[:,0,:].astype(int).T
    corners[y,x]=1
    def density(n):return cv2.boxFilter(corners,-1,(n,n),normalize=False,borderType=cv2.BORDER_CONSTANT)
    near,wide=density(41),density(81)
    peaks=((wide>=54)|((near>=19)&(wide>=28))).astype(np.uint8)
    for l,t,r,b,_ in faces:
        peaks[max(0,int(t*view.height)-6):int(b*view.height)+7,max(0,int(l*view.width)-6):int(r*view.width)+7]=0
    # Broad textured surfaces must remain available for material rendering.
    count,labels,stats,_=cv2.connectedComponentsWithStats(peaks,8)
    sizes=stats[:,cv2.CC_STAT_AREA]
    keep=(sizes>=20)&(sizes<.075*peaks.size)
    keep[0]=False
    if not keep.any():return None
    core=keep[labels]
    dist=cv2.distanceTransform((~core).astype('uint8'),cv2.DIST_L2,5)
    # Back off on crowded or highly textured scenes.
    if (dist<34).mean()>.20:return None
    t=np.clip((dist-34)/19,0,1)
    a=np.rint(255*t*t*(3-2*t)).astype('uint8')
    guard=Image.fromarray(a).resize(photo.size,Image.Resampling.BILINEAR)
    # Explicit edit requests can reclaim suggestions, never the existing hard locks.
    draw=ImageDraw.Draw(guard)
    for tag,x,y,r,b in plan['boxes']:
        if tag!=-2:draw.rectangle((x*w//10000,y*h//10000,(r*w+9999)//10000-1,(b*h+9999)//10000-1),fill=255)
    return guard

def cake51(photo,detected):
    # Restrict the search to a single face above two separated hands.
    # Work at capped resolution. Do not guess if the support or colour is ambiguous.
    import cv2
    error='双手之间没有可靠的浅色蛋糕轮廓。请关掉「护蛋糕」改用保护框。'
    faces=detected.get('face',[])
    hands=sorted(detected.get('hands',[]),key=lambda p:p[0])
    if len(faces)!=1 or len(hands)!=2:raise ValueError(error)
    l,r=hands
    fx,fy,fr,fb,_=faces[0]
    gap=r[0]-l[2]
    mid=(r[0]+l[2])*.5
    top=min(l[1],r[1])
    bottom=max(l[3],r[3])
    if gap<.135 or abs(l[1]-r[1])>.19 or top<fb+.06 or abs((fx+fr)*.5-mid)>gap*.53:raise ValueError(error)
    im=photo.convert('RGB')
    im.thumbnail((1280,1280),Image.Resampling.LANCZOS)
    w,h=im.size
    x,y=int(l[2]*w),int(max(0,fb-.07)*h)
    rgb=np.asarray(im)[y:round(bottom*h),x:round(r[0]*w)]
    a,b=rgb.shape[:2]
    if min(a,b)<32:raise ValueError(error)
    low=rgb.min(2);high=rgb.max(2)
    cream=(low>=106)&(high>=165)&(high-low<112)
    red=(rgb[:,:,0]>=162)&(rgb[:,:,1]<122)&(rgb[:,:,2]<124)
    k=max(1,round(min(a,b)*.009))
    el=lambda n:cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(2*n+1,2*n+1))
    smooth=cv2.morphologyEx((cream|red).astype('uint8'),cv2.MORPH_CLOSE,el(k))
    n,labels,stats,centers=cv2.connectedComponentsWithStats(smooth)
    suitable=[]
    for i in range(1,n):
        u,v,width,height,area=stats[i]
        if not (.12<area/(a*b)<.83 and width>.35*b and height>.32*a and abs(centers[i,0]/b-.5)<.20):continue
        if v+height<.65*a or v>.56*a or u>.42*b or u+width<.58*b:continue
        hit=labels==i
        # Require a bright lower body and a contrasting topping. A table or shirt alone is insufficient.
        if (cream&hit)[a//2:].sum()<.057*a*b or (hit&red)[:int(.73*a)].sum()<.0025*a*b:continue
        suitable.append(i)
    if len(suitable)!=1:raise ValueError(error)
    blob=np.uint8(labels==suitable[0])
    # Fill internal patterns, keep concavities at the sides, close gaps between candles.
    contour=cv2.findContours(blob,cv2.RETR_EXTERNAL,cv2.CHAIN_APPROX_SIMPLE)[0]
    cv2.drawContours(blob,contour,-1,1,cv2.FILLED)
    rows=np.flatnonzero(blob.sum(1)>.38*b)
    if not rows.size:raise ValueError(error)
    line=rows[0]
    center=blob[:line+1,b//5:-b//5]
    center[:]=np.maximum.accumulate(center,axis=0)
    out=np.zeros((h,w),'uint8')
    out[y:y+a,x:x+b]=blob
    out=cv2.dilate(out,el(k+1))
    if not .015<out.mean()<.39:raise ValueError(error)
    return Image.fromarray(out*255).resize(photo.size,Image.Resampling.NEAREST)

def prepare(photo,plan,base,out,log,stop,preview=False):
    validate(plan)
    folder=out/'style35'
    folder.mkdir(exist_ok=True)
    if not preview and (photo.width%16 or photo.height%16):raise ValueError('KREA2 输入宽高须为 16 的倍数')
    if photo.width*photo.height>16000000:raise ValueError('细化画面过大，请先缩小或使用放大 + KREA2')
    log('正在核对本轮细化范围和保护区…')
    detection=dict(plan,face=True,hands=True) if plan.get('prop51') else plan
    detected=predict(photo,base,folder,detection,stop)
    if plan.get('prop51'):
        detected['prop51']=cake51(photo,detected)
        detected['prop51'].save(folder/'prop51.png')
        log('蛋糕轮廓已锁定 · 预览时请核对烛火、托盘和袖口边界')
    alpha,layers=masks(photo.size,plan,detected,existing(out,photo.size))
    added=0
    if plan.get('tune36',{}).get('ornaments') and not plan['only']:
        guard=ornament_guard36(photo,plan,detected.get('face',[]))
        if guard is not None:
            a=np.asarray(alpha)
            locked=np.minimum(a,np.asarray(guard))
            if np.any(locked) and (locked>0).sum()>=.4*(a>0).sum():
                added=int(((a>0)&(locked==0)).sum())
                alpha=Image.fromarray(locked)
        log(('细小装饰保护 · 新增保留 %d 像素'%added) if added else '未发现可单独保护的密集细节，请按需添加手动保护框。')
    alpha.save(folder/'allow.png')
    for code,layer in layers.items():layer.save(folder/('layer_'+code+'.png'))
    info={k:v for k,v in detected.items() if k not in ('person','prop51')}
    if plan.get('prop51'):info['cake_pixels']=int(np.count_nonzero(detected['prop51']))
    info.update(style=plan['style'],width=photo.width,height=photo.height,protected=int((np.asarray(alpha)==0).sum()),layers=list(layers))
    if 'tune36' in plan:
        info.update(recipe=1,brushes=[BRUSHES36[k] for k in brushes36(plan)],fidelity_mix=.30 if plan['style']==0 or '0' in layers else None,ornament_pixels=added)
        for file,weight in info['brushes']:log('本地画风 LoRA · %s · %.2f'%(file,weight))
    (folder/'check.json').write_text(json.dumps(info,indent=2),encoding='utf8')
    fraction=100*info['protected']/(photo.width*photo.height)
    message='保留 %.1f%% · 检出脸 %d 处、手 %d 处 · %d 轮'%(fraction,len(info.get('face',[])),len(info.get('hands',[])),1+len(layers))
    if plan.get('tune36',{}).get('ornaments') and not plan['only']:
        message+=' · '+('小饰物保护已启用' if added else '小饰物请手动核对')
    log(message)
    if preview:
        tint=Image.new('RGB',photo.size,(42,217,153))
        for layer in layers.values():tint.paste((255,161,49),(0,0,*photo.size),layer)
        # Always show edited pixels in the preview, including low-opacity fidelity edits.
        hint=Image.composite(Image.blend(photo,tint,.44),photo,alpha.point(lambda v:255 if v else 0))
        hint.thumbnail((1450,1000))
        hint.save(out/'preview.png')
        (out/'note.txt').write_text(message,encoding='utf8')
    return alpha,layers

def extend(graph,plan,paths):
    """Each additional style reuses the original VAE latent, seed, model and sampler."""
    validate(plan)
    result=copy.deepcopy(graph)
    def model_for(style):
        if style not in brushes36(plan):return graph['9']['inputs']['model']
        key=str(60+style)
        file,strength=BRUSHES36[style]
        result[key]=dict(class_type='LoraLoaderModelOnly',inputs=dict(model=graph['9']['inputs']['model'],lora_name=file,strength_model=strength))
        return [key,0]
    if brushes36(plan):result['9']['inputs']['model']=model_for(plan['style'])
    last=['10',0]
    for i,key in enumerate(sorted(plan['layers'])):
        opt=plan['layers'][key]
        prompt,sampler,decode,load,comp=[str(40+i*5+j) for j in range(5)]
        result[prompt]=copy.deepcopy(graph['4'])
        result[prompt]['inputs']['text']=opt['detail']
        result[sampler]=copy.deepcopy(graph['9'])
        result[sampler]['inputs'].update(positive=[prompt,0],denoise=opt['noise']/100.)
        if brushes36(plan):result[sampler]['inputs']['model']=model_for(int(key))
        result[decode]=copy.deepcopy(graph['10'])
        result[decode]['inputs']['samples']=[sampler,0]
        result[load]=dict(class_type='LoadImageMask',inputs=dict(image=paths[key],channel='red'))
        result[comp]=dict(class_type='ImageCompositeMasked',inputs=dict(destination=last,source=[decode,0],
                          x=0,y=0,resize_source=False,mask=[load,0]))
        last=[comp,0]
    result['11']['inputs']['images']=last
    return result

def publish(original,alpha,raw,target):
    """Preserve exact RGB outside the editing mask. Keep Comfy metadata on the final file."""
    with Image.open(raw) as rendered:
        if rendered.size!=original.size or alpha.size!=original.size:raise ValueError('成图与细化原图尺寸不同，已保留原始输出。')
        meta=PngImagePlugin.PngInfo()
        for key in ('workflow','prompt'):
            if isinstance(rendered.info.get(key),str):meta.add_text(key,rendered.info[key])
        merged=Image.composite(rendered.convert('RGB'),original,alpha)
    temp=raw.with_suffix('.tmp')
    merged.save(temp,format='PNG',pnginfo=meta)
    if target.exists() or target.is_symlink():raise FileExistsError('成品已存在，已停止覆盖。')
    temp.rename(target)

