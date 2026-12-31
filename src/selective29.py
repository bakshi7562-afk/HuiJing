"""Mask refinement and conservative cast-shadow transfer. No network or model loading here."""
import json
import numpy as np
from PIL import Image, ImageFilter, ImageDraw
try:
    import cv2
except ImportError:  # headless regression environment
    cv2 = None

def bits(a):
    return np.asarray(a, dtype=bool)

def u8(a):
    return bits(a).astype(np.uint8) * 255

def box(a, n, grow=True):
    n = int(n)
    if n <= 0:
        return bits(a)
    if cv2 is not None:
        k = np.ones((2*n+1, 2*n+1), np.uint8)
        return (cv2.dilate if grow else cv2.erode)(u8(a), k) != 0
    from scipy import ndimage as ndi
    return (ndi.maximum_filter if grow else ndi.minimum_filter)(bits(a), 2*n+1, mode='nearest')

def components(a):
    if cv2 is not None:
        _, ids = cv2.connectedComponents(u8(a), connectivity=8)
    else:
        from scipy import ndimage as ndi
        ids, _ = ndi.label(a, np.ones((3,3)))
    sizes = np.bincount(ids.ravel())
    sizes[0] = 0
    return ids, sizes

def attached(a, roots, minimum=1):
    ids, sizes = components(a)
    chosen = (sizes >= minimum) & (np.bincount(ids[roots], minlength=len(sizes)) > 0)
    chosen[0] = False
    return chosen[ids]

def principal(a):
    labels, sizes = components(a)
    if len(sizes) < 2:
        raise ValueError('未检测到可用的人物轮廓')
    return labels == sizes.argmax()

def iou(a, b):
    k = np.count_nonzero(a & b)
    return k / max(1, np.count_nonzero(a) + np.count_nonzero(b) - k)

def same_person(anchor, candidates, threshold=.56):
    best = None
    for m in candidates:
        m = bits(m)
        if m.shape != anchor.shape:
            continue
        score = iou(anchor, m)
        if score > threshold:
            best, threshold = m, score
    return best

def fuse(frame, primary, extra, peers):
    # One vote per resolution. Only add uncertain pixels near an agreed outline,
    # with support from other scales or a plausible foreground color.
    raw = bits(primary)
    core = principal(raw)
    unit = min(core.shape)
    radius = max(2, round(unit*.008))
    veto = np.zeros_like(core)
    for m in peers:
        m = bits(m)
        if m.shape == raw.shape and iou(raw,m) < .35:
            veto |= m & ~raw
    vote = raw.astype(np.uint8)
    accepted = 1
    for stack in extra:
        stack = list(stack)
        other = same_person(core, stack)
        # A nearby person may be detected only at the finer resolution.
        # Ignore duplicate detections and masks mostly inside the subject.
        for candidate in stack:
            m = bits(candidate)
            if m.shape != core.shape or m is other:
                continue
            if (m & core).sum() < .20*m.sum():
                veto |= m & ~raw
        if other is not None:
            vote += other
            accepted += 1
    near = box(core, radius*5)
    agree = (vote >= 2) if accepted > 1 else core
    sure = (core & agree) if accepted > 1 else core
    outside = box(core, radius*8) & ~box(vote > 0, radius)
    # Coarse RGB histogram with a brightness bin; no assumed character palette.
    rgb = np.asarray(frame).astype(np.int32) // 24
    code = (rgb[:,:,0]*11+rgb[:,:,1])*11+rgb[:,:,2]
    def hist(k):
        return np.bincount(code[k], minlength=1331) / max(1,k.sum())
    inside_hist, outside_hist = hist(sure), hist(outside)
    plausible = (inside_hist > 2.2*outside_hist + .00045)[code]
    expanded = core | (agree & near) | ((vote>0)&near&plausible)
    expanded |= box(expanded, radius*2) & plausible
    # Reattach nearby sleeve fragments but never draw over a disjoint person.
    expanded = box(box(expanded & ~veto, radius), radius, False)
    expanded = attached(expanded & ~veto, core)
    return box(expanded, radius) & ~veto, veto, accepted

def distinct_hands(rows, subject):
    h,w = subject.shape
    chosen=[]
    ranked=[]
    for x,y,r,b,confidence,_ in rows:
        if not np.isfinite([x,y,r,b,confidence]).all() or confidence<.48:
            continue
        x,y,r,b=max(0,int(x)-2),max(0,int(y)-2),min(w,int(r)+3),min(h,int(b)+3)
        area=(r-x)*(b-y)
        if min(r-x,b-y)<12 or area>.2*h*w:
            continue
        coverage=subject[y:b,x:r].mean()
        if coverage<.12:
            continue
        # Down-rank a bystander's hand grazing the subject outline.
        ranked.append((confidence+.55*min(.65,coverage),x,y,r,b,area))
    for _,x,y,r,b,area in sorted(ranked,key=lambda item:-item[0]):
        def duplicate(a,t,c,d):
            overlap=max(0,min(r,c)-max(x,a))*max(0,min(b,d)-max(y,t))
            return overlap > .48*min(area,(c-a)*(d-t))
        if any(duplicate(*old) for old in chosen):
            continue
        chosen.append((x,y,r,b))
        if len(chosen)==2:break
    return chosen

def hand_detail(im, rect, initial):
    """Recover fingertips adjacent to the palm; discard an obviously contrasting braid.
    Skip chroma-based changes for gloves or weak evidence."""
    x,y,r,b=rect
    h,w=b-y,r-x
    k=max(1,round(.022*min(h,w)))
    y0,x0=max(y-3*k,0),max(x-3*k,0)
    area=np.s_[y0:b+3*k,x0:r+3*k]
    region=bits(initial)[area]
    rgb=np.asarray(im)[area].astype(np.int16)
    a,g,c=rgb.transpose(2,0,1)
    yy,xx=np.ogrid[:region.shape[0],:region.shape[1]]
    dist=((xx+x0-(x+r)/2)/(.5*w))**2+((yy+y0-(y+b)/2)/(.5*h))**2
    palm=(dist < .38)&region
    warm=(a>g+6)&(g>=c-4)&(a>c+10)
    if palm.sum()<12 or warm[palm].mean()<.52:
        return bits(initial)
    strand=(c>g+10)&(a>g+7)&(dist>.42)
    bright=(a>=232)&(g>=192)&(a>=c)&(c>130)
    cover=region & ~strand
    reach=box(cover,2*k)&(dist<1.32)&(warm|bright)&~strand
    patch=attached(cover|reach,palm)
    patch=box(box(patch,k),k,False)&~strand
    if not .62*region.sum()<patch.sum()<1.42*region.sum():
        return bits(initial)
    result=np.zeros_like(initial,dtype=bool)
    result[area]=patch
    return result

def capsule(shape, p, q, rad):
    tile=Image.new('L',(shape[1],shape[0]))
    d=ImageDraw.Draw(tile)
    p,q=tuple(np.rint(p).astype(int)),tuple(np.rint(q).astype(int))
    d.line([p,q],255,rad*2+1)
    for x,y in (p,q):d.ellipse((x-rad,y-rad,x+rad,y+rad),255)
    return bits(tile)

def link_arms(mask, boxes, keep, blocked, pose=None):
    """Patch a cuff gap locally. Require an associated wrist for a longer bridge."""
    keep,blocked=bits(keep),bits(blocked)
    fixed=keep|blocked
    mask=bits(mask) & ~fixed
    h,w=mask.shape
    links=0
    used=set()
    for l,t,r,b in boxes:
        size=min(r-l,b-t)
        hand=keep & ~blocked
        hand[:t]=False;hand[b:]=False;hand[:,:l]=False;hand[:,r:]=False
        if not hand.any():continue
        # Limit closing to the hand vicinity. Prop guards are hard constraints.
        reach=max(2,round(.075*size))
        seam=box(hand,reach*2)
        near=box(box(mask|hand,reach),reach,False)
        # A closing can otherwise fill spaces between fingers or leak
        # across a narrow foreground object. Require contact on both sides.
        gap=near & seam & ~fixed & ~mask
        if gap.any():
            gap=attached(gap,box(hand,1))
            mask |= attached(gap,box(mask,1))
        if pose is None:continue
        xy,conf=pose
        choices=[]
        hy,hx=np.nonzero(hand)
        for elbow,wrist in ((7,9),(8,10)):
            if wrist in used or max(elbow,wrist)>=min(len(conf),len(xy)):continue
            scores=np.asarray([conf[elbow],conf[wrist]])
            if not np.isfinite(scores).all() or scores.min()<.47:continue
            p,q=np.asarray(xy[elbow],float),np.asarray(xy[wrist],float)
            if not np.isfinite([p,q]).all():continue
            if not (0<=p[0]<w and 0<=p[1]<h and 0<=q[0]<w and 0<=q[1]<h):continue
            dist=np.hypot(max(l-q[0],q[0]-r,0),max(t-q[1],q[1]-b,0))
            length=np.linalg.norm(p-q)
            if dist>.28*size or not .45*size<length<min(.7*max(w,h),6*size):continue
            # Match against actual locked pixels, not the empty corners of
            # a bounding box. Extend a slightly short wrist to the cuff.
            distances=(hx-q[0])**2+(hy-q[1])**2
            j=distances.argmin()
            offset=np.sqrt(distances[j])
            if offset>.28*size:continue
            target=np.array([hx[j],hy[j]])
            choices.append((offset+.10*np.linalg.norm(q-[(l+r)/2,(t+b)/2]),wrist,p,q,target))
        for _,key,p,q,target in sorted(choices,key=lambda e:e[0]):
            thin=max(1,round(.035*size))
            axis=capsule(mask.shape,p,q,thin)
            if (axis & (blocked | (keep & ~hand))).any() or (axis & mask).sum()<.62*axis.sum():continue
            width=max(2,round(.16*size))
            strip=capsule(mask.shape,p,q,width)
            if (strip & (mask|hand)).sum()<.58*strip.sum():continue
            if not np.array_equal(q,target):
                if (capsule(mask.shape,q,target,thin) & (blocked | (keep & ~hand))).any():continue
                strip |= capsule(mask.shape,q,target,width)
            # Don't thicken the entire forearm or count an unchanged sleeve.
            strip &= box(hand,round(.90*size)) & ~fixed
            candidate=strip & box(mask,round(.32*size))
            patch=attached(candidate,mask) & ~mask
            if not patch.any():continue
            if not (attached(strip & (mask|patch),box(hand,1)) & mask).any():continue
            mask |= patch
            used.add(key)
            links+=1
            break
    return mask & ~fixed,links

def candles(im, rect):
    """Narrow bright peaks above a foreground prop, validated by a vertical stem.
    The measured area is relative to the prop, not a preset birthday layout."""
    l,t,r,b=rect
    w,h=r-l,b-t
    result=np.zeros((im.height,im.width),bool)
    if min(w,h)<32:return result
    y0=max(0,t-round(.4*h))
    y1=min(im.height,t+round(.08*h))
    if t-y0<5:return result
    crop=np.asarray(im)[y0:y1,l:r].astype(np.int16)
    # Look for a post with two persistent vertical edges and a small light
    # directly above. Also keep unlit posts in a cluster of lit candles.
    k=max(2,round(min(h*.024,w*.017)))
    shaft=crop[max(0,t-y0-round(.135*h)):t-y0+round(.048*h)].astype(np.float32)
    tip=crop[max(0,t-y0-round(.29*h)):max(0,t-y0-round(.14*h))]
    if min(len(shaft),len(tip))<4:return result
    score=np.zeros(w)
    for j in (k,k+1,k+2):
        mid=shaft[:,j:-j]
        a=mid-shaft[:,:-2*j]
        b2=mid-shaft[:,2*j:]
        contrast=np.minimum(np.linalg.norm(a,axis=2),np.linalg.norm(b2,axis=2))
        stable=(contrast>16).mean(0)*np.minimum(1,np.median(contrast,axis=0)/40)
        score[j:-j]=np.maximum(score[j:-j],stable)
    # Prefer the center of a thin shaft over the dark edge next to it.
    j=k+2
    ridge=(shaft[:,j:-j]-.5*(shaft[:,:-2*j]+shaft[:,2*j:])).mean((0,2))
    priority=score.copy()
    priority[j:-j] += .32*np.clip(ridge/45,-1,1)
    score[:2*k]=0;score[-2*k:]=0
    glow=(tip[:,:,0]>239)&(tip[:,:,1]>212)
    peaks=[]
    for i in np.argsort(-priority):
        if score[i]<.59:continue
        bright=glow[:,i-k:i+k+1].mean()
        if bright<.54 and score[i]<.94:continue
        around=np.arange(max(k,i-k),min(w-k,i+k+1))
        pos=int(round(np.average(around,weights=score[around]*np.maximum(.01,priority[around])**2)))
        peaks.append((pos,bright>=.54))
        score[max(0,pos-round(3.6*k)):pos+round(3.6*k)+1]=0
    lit=[x for x,is_lit in peaks if is_lit]
    for i,is_lit in peaks:
        if not is_lit and (len(lit)<2 or min(abs(i-a) for a in lit)>.26*w):continue
        cap=t-round(h*(.30 if is_lit else .21))
        # Follow the stem, then taper to the flame tip. Avoid retaining
        # square patches of the old hair around a bright flame.
        neck=t-round(h*.14)
        if is_lit:
            # A warm halo can be wider than its shaft. On cool backdrops
            # protect the luminous center and leave chromatic hair editable.
            halo=crop[max(0,cap-y0):neck-y0,i-k:i+k+1]
            warm=halo.size>0 and np.median(halo[:,:,1]-halo[:,:,2])>10
        for y in range(max(0,cap),y1):
            radius=k+1
            if y<neck and not is_lit:
                # An unlit stem has no flame-shaped cap. Keep a high-value
                # wick if one exists, never a solid block of cool hair.
                if crop[y-y0,i-2:i+3,1].mean()<229:continue
                radius=max(1,k//2)
                result[y,l+i-radius:l+i+radius+1]=True
                continue
            if y<neck:
                f=(y-cap)/max(1,neck-cap)
                radius=max(1,round((k+2)*min(1.,1.65*f+.09))) if is_lit else k
                if is_lit and warm:
                    radius+=max(1,round(.45*k))
                elif is_lit:
                    center=crop[y-y0,i-2:i+3]
                    if f<.55 and center[:,1].mean()<232:continue
                    radius=max(1,round(radius*(.56+.44*f)))
            result[y,l+i-radius:l+i+radius+1]=True
    return result

def sleeve31(im,mask,hands,blocked):
    """Repair a vertical detector cutoff at the outer edge of a wrist.
    Require continuous dark or chromatic evidence across that cutoff."""
    if not hands:return mask
    rgb=np.asarray(im.convert('RGB'),dtype=np.int16)
    evidence=(rgb.max(2)<72)|(np.ptp(rgb,axis=2)>=44)
    out=mask.copy()
    H,W=mask.shape
    for x,y,r,b in hands:
        w,h=r-x,b-y
        if min(w,h)<20:continue
        side=1 if (x+r)>W else -1
        edge=r if side>0 else x
        rows=np.arange(max(0,y-round(.14*h)),min(H,b))
        cols=edge+side*np.arange(-round(.09*w),round(.88*w))
        cols=cols[(cols>=0)&(cols<W)]
        if len(cols)<.45*w:continue
        ix=np.ix_(rows,cols)
        m=mask[ix]
        # A long repeated endpoint is characteristic of a clipped bbox.
        last=np.where(m,np.arange(len(cols)),-1).max(1)
        counts=np.bincount(last[last>=0],minlength=len(cols))
        cut=int(counts.argmax())
        if counts[cut]<.27*h or abs(cols[cut]-edge)>.19*w:continue
        ok=evidence[ix]&~blocked[ix]
        near=box(ok,max(1,round(.018*w)))&~blocked[ix]
        ids,sizes=components(near)
        seeds=near & m & (abs(np.arange(len(cols))-cut)<=3)
        hits=np.bincount(ids[seeds],minlength=len(sizes))
        region=(hits>=max(6,.09*h))[ids]&near
        region[:,:cut+1]=False
        if region.sum()<.04*h*w or region[:,-1].sum()>.12*h:continue
        # Fill small gaps inside the fabric, never cross protected pixels.
        reach=np.where(region,np.arange(len(cols)),-1).max(1)
        col=np.arange(len(cols))
        add=(col>cut)&(col<=reach[:,None])&(last[:,None]>=cut-2)
        add &= np.logical_and.accumulate((col<=cut)|~blocked[ix],axis=1)
        out[ix]=m|add
    return out

def sleeve_voids32(mask,hands,blocked):
    # Only small enclosed islands just above a visible wrist. Reject entire
    # components touching the frame, foreground, hands or a different person.
    if not hands:return mask
    ids,sizes=components(~mask)
    frame=np.concatenate([ids[0],ids[-1],ids[:,0],ids[:,-1]])
    valid=sizes>0
    valid[frame]=False
    valid[ids[blocked]]=False
    fill=np.zeros_like(valid)
    for x,y,r,b in hands:
        w,h=r-x,b-y
        if min(w,h)<20:continue
        region=ids[max(0,y-round(.77*h)):y,max(0,x-w//4):r+w//4]
        local=np.bincount(region.ravel(),minlength=len(sizes))
        fill|=valid&(local==sizes)&(sizes<=.045*w*h)
    return mask|fill[ids]

def foreground33(im,rect,prop,flames,person,blocked):
    """Refine automatic prop contours only when several candle stems agree."""
    l,t,r,b=rect
    w,h=r-l,b-t
    protected=prop|flames
    if min(w,h)<64 or t<4:return protected
    columns=flames[:t,l:r].any(0)
    if np.count_nonzero(columns & ~np.r_[False,columns[:-1]])<2:return protected
    rgb=np.asarray(im.convert('RGB'))
    depth=min(round(h*.38),im.height-t)
    for edge,direction in ((l,-1),(r-1,1)):
        # Positive offsets point outside the object, towards the character.
        off=np.arange(-round(w*.15),round(w*.068)+1)
        xs=edge+direction*off
        if xs.min()<0 or xs.max()>=im.width:continue
        ix=np.ix_(np.arange(t,t+depth),xs)
        patch=rgb[ix].astype(np.float32)
        uv=patch-patch.mean(axis=2,keepdims=True)
        chroma=np.linalg.norm(uv,axis=2)
        uv/=np.maximum(chroma[:,:,None],1.)
        free=person[ix]&~protected[ix]&~blocked[ix]
        roots=free&(off>=4)&(chroma>=31)
        if roots.sum()<.14*roots.size:continue
        key=uv[roots].mean(0)
        if np.linalg.norm(key)<.86:continue
        key/=np.linalg.norm(key)
        # Keep objects with a matching dominant pigment intact.
        core=rgb[t+depth:b,l+round(w*.18):r-round(w*.18)].astype(np.float32)
        core-=core.mean(2,keepdims=True)
        norm=np.linalg.norm(core,axis=2)
        if ((norm>25)&((core@key)>.93*norm)).mean()>.055:continue
        same=(uv@key>.94)&(chroma>25)&~blocked[ix]&~flames[ix]
        strand=attached(same,roots,minimum=max(8,round(.01*same.size)))
        # Farther in, release only a narrow fringe that continues straight
        # into the foreground from a visible strand of the same hue.
        connected=box(free&same,max(2,round(.035*min(w,h))))
        rim=(off>=-round(.075*w))|(connected&(uv@key>.96)&(chroma>32))
        release=strand&protected[ix]&person[ix]&rim
        if release.sum()>.012*w*h:continue
        protected[ix]&=~release
    # Recover bright toppers partly omitted by GrabCut at the upper rim.
    top=max(0,t-round(.06*h))
    region=np.s_[top:t+round(.23*h),l:r]
    crop=rgb[region]
    bright=(crop.min(2)>190)&(crop.mean(2)>211)
    labels,sizes=components(bright)
    keep=protected[region]
    yy,xx=np.indices(bright.shape)
    for i in np.flatnonzero((sizes>.006*w*h)&(sizes<.054*w*h)):
        island=labels==i
        ys,xs=yy[island],xx[island]
        if ys.min()==0 or ys.min()>t-top+.05*h or ys.max()<t-top+.065*h:continue
        if xs.min()<w*.09 or xs.max()>.91*w or np.ptp(xs)>.24*w:continue
        if (island&keep).sum()<.05*sizes[i] or (island&flames[region]).any():continue
        roof=crop[:ys.min(),xs.min():xs.max()+1]
        if roof.mean()>183:continue
        rounded=box(box(island,max(1,round(.018*h))),max(1,round(.014*h)),False)
        keep|=rounded&~blocked[region]
    return protected

def strokes33(gray,radius):
    """Protect thin strokes above and below the wall luminance."""
    h,w=gray.shape
    ink=np.zeros((h,w),bool)
    for gap in (radius,2*radius,3*radius):
        if 2*gap>=min(h,w):continue
        for array,mark in ((gray,ink),(gray.T,ink.T)):
            center=array[gap:-gap]
            left=array[:-gap*2]
            right=array[gap*2:]
            mark[gap:-gap]|=(center>np.maximum(left,right)+9)|(center<np.minimum(left,right)-9)
    pad=max(2,round(.052*min(h,w)))
    ink[:pad]=ink[-pad:]=True
    ink[:,:pad]=ink[:,-pad:]=True
    return box(ink,max(1,round(.85*radius)))

def finish_selection(im, mask, veto, hands, keep, rect, prop, table, light, bridge, pose=None):
    prop=bits(prop).copy()
    stop=bits(veto).copy()
    if rect is not None and light:
        prop=foreground33(im,rect,prop,candles(im,rect),mask,stop|keep)
    if table and rect and len(hands)==2:
        (x,y,r,b),(a,t,c,d)=sorted(hands)
        l,top,u,bottom=rect
        if (x+r)/2<l and (a+c)/2>u and min(y,t)>top and max(b,d)<bottom:
            edge=round((y+(b-y)*.81+t+(d-t)*.81)/2)
            stop[edge:,:l]=True
            stop[edge:,u:]=True
    stop |= prop
    links=0
    if bridge and hands:
        mask,links=link_arms(mask,hands,keep,stop,pose)
        mask=sleeve31(im,mask,hands,stop|keep)
        mask=sleeve_voids32(mask&~(stop|keep),hands,stop|keep)
    # Never re-select protected pixels after closing gaps or joining a sleeve.
    mask=mask & ~(stop|keep)
    ids,sizes=components(mask)
    threshold=max(12,round(mask.size*.0006))
    main=sizes.argmax()
    close=box(ids==main,max(3,round(min(im.size)*.032)))|box(keep,max(3,round(min(im.size)*.02)))
    accept=((sizes>=threshold)&(np.bincount(ids[close],minlength=len(sizes))>0))|(sizes>=mask.size*.009)
    accept[0]=False
    mask=accept[ids] & ~(stop|keep)
    if not .008<mask.mean()<.98:
        raise ValueError("人物选区异常，请检查前景和双手，或改为手绘")
    return mask,prop,links


def hints(boxes, prop, size):
    w,h=size
    def relative(rect):
        return [round(10000*v/n) for v,n in zip(rect,(w,h,w,h))]
    return json.dumps(dict(hands=[relative(b) for b in boxes],
                           prop=relative(prop) if prop else None),separators=(',',':'))

def read_hints(raw,size):
    if not raw:return [],None
    if type(raw)!=str or len(raw)>512:raise ValueError('选区位置记录异常')
    v=json.loads(raw)
    if type(v)!=dict or type(v.get('hands'))!=list or len(v['hands'])>2:raise ValueError('手部位置记录无效')
    def rect(b):
        if type(b)!=list or len(b)!=4 or any(type(x)!=int or not 0<=x<=10000 for x in b) or b[0]>=b[2] or b[1]>=b[3]:
            raise ValueError('选区范围无效')
        return tuple(round(x*n/10000) for x,n in zip(b,size*2))
    return [rect(b) for b in v['hands']], rect(v['prop']) if v.get('prop') is not None else None

def cuff_guide(work,cut,folder,raw,skip55=False):
    """Restore original fine-edge guidance near the wrist, not original hue in the latent."""
    hands,_=read_hints(raw,work.size)
    if not hands:return
    guards=np.zeros((work.height,work.width),bool)
    m=bits(cut)
    for x,y,r,b in hands:
        k=max(2,round(.20*min(r-x,b-y)))
        bounds=np.s_[max(0,y-k):b+k,max(0,x-k):r+k]
        guards[bounds] |= m[bounds]&box(~m[bounds],k)
    if guards.any():
        with Image.open(folder/'pose28.png') as f:guide=f.convert('RGB')
        alpha=Image.fromarray(u8(guards)).filter(ImageFilter.GaussianBlur(1.2))
        if skip55:
            with Image.open(folder/'clear55.png') as clear:
                alpha=Image.fromarray(np.where(np.asarray(clear)>0,0,np.asarray(alpha)).astype('uint8'))
        Image.composite(work,guide,alpha).save(folder/'pose28.png')

def transform(a,s,dx,dy):
    """Projection in fractions of the canvas, no cyclic wrap."""
    h,w=a.shape
    inv=(1/s,0,w*(.5-(dx+.5)/s),0,1/s,h*(.5-(dy+.5)/s))
    return bits(Image.fromarray(u8(a)).transform((w,h),Image.Transform.AFFINE,inv,Image.Resampling.NEAREST))

def resize_mask(a,size):
    return bits(Image.fromarray(u8(a)).resize(size,Image.Resampling.NEAREST))

def shadow_fit(base,old,avoid,trace=None):
    """Search a small family of projected outlines. A dark patch alone is insufficient:
    require a lighter outside rim and enough unoccluded samples."""
    ratio=min(1.,192/max(base.size))
    size=w,h=tuple(max(1,round(i*ratio)) for i in base.size)
    if min(size)<38:return None
    m=resize_mask(old,size)
    allowed=~(box(m,1)|resize_mask(avoid,size))
    allowed[:2]=False;allowed[-2:]=False;allowed[:,:2]=False;allowed[:,-2:]=False
    lum=np.asarray(base.convert('L').resize(size,Image.Resampling.BILINEAR),dtype=float)
    if allowed.sum()<120 or lum[allowed].std()<8:return None
    best=None
    ranked={}
    step=max(2,round(min(size)*.028))
    def sample(scale,x,y):
        if not x and not y and scale==1:return None
        params=(scale,x/w,y/h)
        projected=transform(m,*params)
        inner=allowed&projected&~box(projected,2,False)
        outer=allowed&~projected&box(projected,2)
        n=min(inner.sum(),outer.sum())
        if n<max(24,.42*min(size)):return None
        li,lo=lum[inner],lum[outer]
        gap=float(lo.mean()-li.mean())
        if gap<13:return None
        stable=min(1.,n/(2.0*min(size)))
        score=gap*stable**.5/(1+(li.std()+lo.std())/105+.34*(scale-1))
        return score,params,gap
    for scale in (1.,1.12,1.24,1.36):
        side=round(.14*w/step)*step
        candidates=[]
        for x in range(-side,side+1,step):
            for y in range(-5*step,4*step+1,step):
                value=sample(scale,x,y)
                if value:candidates.append((value[0],x,y))
        for _,cx,cy in sorted(candidates,reverse=True)[:2]:
            for x in range(cx-step//2,cx+step//2+1):
                for y in range(cy-step//2,cy+step//2+1):
                    value=sample(scale,x,y)
                    if value:ranked[value[1]]=value
                    if value and (best is None or value[0]>best[0]):best=value
    if trace is not None:trace.update(best=best,minimum=9)
    if not best or best[0]<9:return None
    # A seam or a stripe can inflate the mean rim difference. Check paired
    # samples straddling the predicted contour on both image axes. Require
    # several distinct rows and columns, so a single corner cannot qualify.
    def validate(best,record):
        projected=transform(m,*best[1])
        threshold=max(10.,.32*best[2])
        for axis in (0,1):
            a,b,c=(np.moveaxis(t,axis,0) for t in (allowed,projected,lum))
            pairs=a[:-3]&a[1:-2]&a[2:-1]&a[3:]&(b[:-3]^b[3:])
            contrast=np.where(b[:-3],c[3:]-c[:-3],c[:-3]-c[3:])
            support=pairs&(contrast>=threshold)
            if record is not None:
                record[str(axis)]=dict(pairs=int(pairs.sum()),support=int(support.sum()),lines=int(support.any(axis=0).sum()),required=max(6,round(.07*min(size))))
            if support.any(axis=0).sum()<max(6,round(.07*min(size))):return None
            if support.sum()<.35*pairs.sum():return None
        return best

    # Consider near ties only in the same projection neighborhood.
    # Each candidate must independently pass both contrast tests.
    scale,dx,dy=best[1]
    trials=[]
    if trace is not None:trace['trials']=trials
    for item in sorted(ranked.values(),key=lambda v:-v[0]):
        if item[0]<max(9,.94*best[0]) or len(trials)>=12:break
        z,x,y=item[1]
        if abs(z-scale)>.001 or abs(dx-x)*w>step or abs(dy-y)*h>step:continue
        record=dict(params=item[1],score=item[0])
        trials.append(record)
        if validate(item,record):
            record['accepted']=True
            return item
    # If the top scale failed, require independent neighboring fits
    # at another scale. Keep the same two-axis thresholds.
    viable=[]
    for item in sorted(ranked.values(),key=lambda v:-v[0]):
        if item[0]<max(9,.75*best[0]):break
        z,x,y=item[1]
        if abs(z-scale)<.001:continue
        record=dict(params=item[1],score=item[0],alternate=True)
        if validate(item,record):
            trials.append(record)
            viable.append((item,record))
    for item,record in viable:
        z,x,y=item[1]
        votes=[v for v,_ in viable if z==v[1][0] and
               abs(x-v[1][1])*w<=2.1 and abs(y-v[1][2])*h<=2.1]
        if len(votes)>=3:
            record.update(accepted=True,neighbors=len(votes))
            return item
    return None

def safe_wall(mask,old,boxes,prop):
    h,w=mask.shape
    avoid=box(mask|old,max(2,round(.006*min(w,h))))
    # Lower contact planes and hand/foreground bounds are never a wall.
    ys=np.flatnonzero(old.any(axis=1))
    if not len(ys):return np.ones_like(mask)
    avoid[round(ys[0]+.81*(ys[-1]-ys[0])):]=True
    for x,y,r,b in boxes:
        margin=round(.22*max(r-x,b-y))
        avoid[max(0,y-margin):b+margin,max(0,x-margin):r+margin]=True
    if prop:
        x,y,r,b=prop
        avoid[max(0,y-round((b-y)*.45)):b+4,max(0,x-6):r+6]=True
    return avoid

def shadow_delta(base,mask,old,new,raw='',trace=None):
    """Signed luminance residual, encoded around 128. Do not repaint the original wall."""
    if not .04<old.mean()<.88 or iou(old,new)<.57 or not .69<new.sum()/old.sum()<1.33:
        return None,'主体不匹配'
    if (mask&old).sum()<.42*old.sum():return None,'局部选区不覆盖主体'
    if (old^new).sum()<max(18,.003*old.sum()):return None,'轮廓变化很小'
    hands,prop=read_hints(raw,base.size)
    avoid=safe_wall(mask,old,hands,prop)
    fit=shadow_fit(base,old,avoid,trace)
    if not fit:return None,'没有可靠的投影方向'
    score,params,gap=fit
    # Ignore detector variation where the user did not select the character.
    before=transform(old,*params)
    after=transform(np.where(mask,new,old),*params)
    h,w=mask.shape
    radius=max(2,round(min(w,h)*.008))
    def smooth(a):
        return np.asarray(Image.fromarray(u8(a)).filter(ImageFilter.GaussianBlur(radius)),np.float32)/255
    delta=smooth(before)-smooth(after)
    ring=box(before,radius*4)&~box(before,radius*4,False)
    if not (ring & ~avoid).any():return None,'可用墙面不足'
    # Protect thin lettering, highlights, saturated confetti and strong contours.
    lum=base.convert('L')
    gray=np.asarray(lum,np.float32)
    a=np.asarray(base)
    texture=np.abs(gray-np.asarray(lum.filter(ImageFilter.GaussianBlur(max(.9,radius*.38))),np.float32))
    ink=(texture>5.5)|(np.ptp(a,axis=2)>53)|(gray>238)|(gray<22)
    # Wide strokes can have a flat interior. Use robust local wall and cast
    # levels to veto both darker ink and lighter lettering beyond their range.
    samples=ring&~avoid&~ink
    lit=gray[samples&~before]
    shaded=gray[samples&before]
    if min(lit.size,shaded.size)<16:return None,'可用墙面不足'
    low,high=float(np.median(shaded)),float(np.median(lit))
    if high-low<max(8.,gap*.25):return None,'投影边缘对比不足'
    tolerance=max(10.,min(24.,.18*(high-low)))
    ink|=(gray<low-tolerance)|(gray>high+tolerance)
    reject=box(ink,max(1,round(radius*.44)))|avoid|~ring
    reject|=strokes33(gray,radius)
    allowed=~reject
    available=allowed & (np.abs(delta)>.06)
    if available.sum()<16:return None,'可用墙面不足'
    # Feather inward only. Never touch a protected pixel, never alter chroma.
    gain=np.minimum(1.,np.abs(delta)*4)*smooth(allowed)
    shift=np.rint(np.clip(delta*gain*min(34.,gap*.46),-30,30)).astype(np.int16)
    shift[reject]=0
    shift=np.clip(shift,-a.min(axis=2).astype(np.int16),255-a.max(axis=2).astype(np.int16))
    n=np.count_nonzero(shift)
    if n<16 or n>.095*mask.size:return None,'投影范围不可靠'
    return Image.fromarray((128+shift).astype('uint8')),('已匹配 %d 像素，比例 %.2f，偏移 %.1f%% / %.1f%%'%(n,params[0],100*params[1],100*params[2]))

def apply_delta(base,mask,patch):
    if patch.mode!='L':raise ValueError('投影记录格式不匹配')
    full=np.asarray(base).copy()
    # Bound peak memory for references up to 32 megapixels.
    residual=patch.resize(base.size,Image.Resampling.BILINEAR)
    for y in range(0,base.height,256):
        tile=(0,y,base.width,min(y+256,base.height))
        d=np.asarray(residual.crop(tile),dtype=np.int16)-128
        if d.min() < -30 or d.max() > 30:raise ValueError('投影亮度记录异常')
        d[bits(mask.crop(tile))]=0
        area=full[y:y+256]
        area[:]=np.clip(area.astype(np.int16)+d[:,:,None],0,255)
    return Image.fromarray(full)


def focus40(f,level,idx):
    if type(level)!=int or not 0<=level<=5:raise ValueError('无效的五官控制强度')
    power=[1.,.62,1.0 if idx==2 else 1.29,1.35 if idx==2 else 1.,1.20,1.0][level]
    return np.minimum(1,f*power)

def expression34(work,cut,folder,crop,params):
    """Strengthen only greyscale contours of the eyelids, pupils and lips.
    Landmarks are measured in thousandths of the uncropped reference."""
    if not isinstance(params,dict):return '没有有效定位'
    pts=params.get('points')
    if not isinstance(pts,list) or len(pts)!=6 or any(type(n)!=int or not 0<=n<=1000 for n in pts):
        return '五官定位无效'
    x,y,r,b=crop
    if not 0<=x<r<=work.width or not 0<=y<b<=work.height:return '画幅无效'
    a,c,m=np.array(pts,dtype=np.float64).reshape(3,2)*[(r-x)/1000.,(b-y)/1000.]+[x,y]
    span=np.linalg.norm(c-a)
    if not 36<=span<=.72*(r-x) or c[0]-a[0]<.45*span:return '双眼太小或角度不可靠'
    dx,dy=(c-a)/span
    side,down=np.array([[dx,dy],[-dy,dx]])@(m-(a+c)/2)/span
    if abs(side)>.55 or not .23<down<1.34:return '嘴部定位不可靠'
    if cv2 is None:return '没有 OpenCV'
    allowed=np.asarray(cut)>127
    selected=np.zeros(allowed.shape,np.float32)
    axes=[]
    for idx,p in enumerate((a,c,m)):
        if params.get('mouth' if idx==2 else 'eyes') is not True:continue
        px,py=p
        l,t=max(0,int(px-span*.53)),max(0,int(py-span*.53))
        u,v=min(work.width,int(px+span*.53)+2),min(work.height,int(py+span*.53)+2)
        yy,xx=np.mgrid[t:v,l:u]
        along=((xx-px)*dx+(yy-py)*dy)/span
        across=((yy-py)*dx-(xx-px)*dy)/span
        dist=(along/(.26 if idx==2 else .32))**2+(across/(.123 if idx==2 else .175))**2
        core=dist<.55
        if not core.any() or allowed[t:v,l:u][core].mean()<.88:return '定位点超出换角区'
        f=np.clip((1.36-dist)/.86,0,1).astype('float32')
        selected[t:v,l:u]=np.maximum(selected[t:v,l:u],focus40(f*f*(3-2*f),params.get("level40",0),idx))
        axes.append('嘴角' if idx==2 else '眼部')
    if not axes:return '沿用提示词'
    alpha=(selected*allowed)[:,:,None]
    frame=cv2.cvtColor(np.asarray(work),cv2.COLOR_RGB2GRAY).astype('float32')
    # Local contrast and slight smoothing retain direction without copying iris colour.
    crisp=cv2.GaussianBlur(frame,(0,0),max(.45,span*.0032))
    soft=cv2.GaussianBlur(frame,(0,0),max(1.2,span*.034))
    for name,gain in [('pose28',1.05),('tone28',.26)]:
        with Image.open(folder/(name+'.png')) as src:arr=np.asarray(src.convert('RGB'))
        detail=np.clip(crisp+gain*(crisp-soft),0,255)[:,:,None]
        Image.fromarray(np.rint(arr*(1-alpha)+detail*alpha).astype('uint8')).save(folder/(name+'.png'))
    return '、'.join(dict.fromkeys(axes))+'已按参考图增强轮廓'



def register51(base,merged,mask,params):
    # Estimate local displacement by matching grayscale contours in oriented
    # ellipses. Samples come from the new character. Do not copy source colours.
    if cv2 is None or not isinstance(params,dict):return merged,{}
    pts=params.get('points')
    if not isinstance(pts,list) or len(pts)!=6 or not all(type(n)==int and 0<=n<=1000 for n in pts):return merged,{}
    a,b,c=np.array(pts,float).reshape(3,2)*np.array(base.size)/1000
    span=np.linalg.norm(b-a)
    if not 35<=span<=.72*base.width or b[0]-a[0]<.45*span:return merged,{}
    dx,dy=(b-a)/span
    side,down=np.array([[dx,dy],[-dy,dx]])@(c-(a+b)/2)/span
    if abs(side)>.55 or not .23<down<1.34:return merged,{}
    ref=np.asarray(base.convert('L'))
    data=np.array(merged);allowed=np.asarray(mask)>127
    info={}
    for idx,(x,y) in enumerate((a,b,c)):
        name=('left','right','mouth')[idx]
        if params.get('mouth' if idx==2 else 'eyes') is not True:continue
        w,h=base.size
        l,t=max(0,int(x-span*.50)),max(0,int(y-span*.50))
        r,d=min(w,round(x+span*.50)),min(h,round(y+span*.50))
        if min(d-t,r-l)<24:continue
        roi=np.s_[t:d,l:r]
        yy,xx=np.mgrid[t:d,l:r].astype(np.float32)
        u=((xx-x)*dx+(yy-y)*dy)/span
        v=((yy-y)*dx-(xx-x)*dy)/span
        dist=(u/(.265 if idx==2 else .334))**2+(v/(.118 if idx==2 else .181))**2
        core=dist<.68
        if not core.any() or allowed[roi][core].mean()<.97:continue
        source=ref[roi]
        rgb=data[roi].copy()
        gray=cv2.cvtColor(rgb,cv2.COLOR_RGB2GRAY)
        # Tiny smiles are often faint against the candlelight. Require a real
        # line even when their global standard deviation is low.
        if source[core].std()<(2.4 if idx==2 else 6) or gray[core].std()<3:continue
        if idx==2 and np.percentile(source[core],60)-np.percentile(source[core],1)<12:continue
        # A single smooth shift and limited vertical scaling per patch keeps
        # lashes and crossing hair intact. Never blend reference RGB or texture.
        scale=min(160.,span)
        du=int(scale*(.213 if idx==2 else .252))
        dv=int(scale*(.088 if idx==2 else .135))
        radius=max(2,round(scale*(.086 if idx==2 else .059)))
        uu,vv=np.meshgrid(np.arange(-du-radius,du+radius+1)/scale,np.arange(-dv-radius,dv+radius+1)/scale)
        mx=np.float32(x-l+span*(uu*dx-vv*dy))
        my=np.float32(y-t+span*(uu*dy+vv*dx))
        def feature(z):
            a=cv2.remap(z,mx,my,cv2.INTER_LINEAR,borderMode=cv2.BORDER_REFLECT).astype('float32')
            a=cv2.GaussianBlur(a,(0,0),max(.6,scale*.009))
            return cv2.GaussianBlur(a,(0,0),max(2,scale*.054))-a
        corebox=np.s_[radius:-radius,radius:-radius]
        refline=feature(source)[corebox]
        if refline.std()<1.2:continue
        def similarity(z):return float(cv2.matchTemplate(z[corebox],refline,cv2.TM_CCOEFF_NORMED)[0,0])
        g=feature(gray)
        before=similarity(g)
        best=before
        proposal=None
        for sy in ((1.,) if idx==2 else (1.,.94,1.06,.88,1.12)):
            test=cv2.remap(g,np.float32(uu*scale+du+radius),np.float32(vv*scale*sy+dv+radius),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REFLECT)
            corr=cv2.matchTemplate(test,refline,cv2.TM_CCOEFF_NORMED)
            _,score,_,(i,j)=cv2.minMaxLoc(corr)
            shift=np.array([i-radius,(j-radius)*sy])/scale
            score-=.035*(np.linalg.norm(shift)*scale/radius)**2+.22*abs(sy-1)
            if score>best+.002:best,proposal=score,(*shift,sy)
        if proposal is None or best<max(.195,before+.026):continue
        offx,offy,sy=proposal
        # A wider transition region than the measured core avoids creases.
        blend=np.clip((1.9-dist)/1.55,0,1)
        blend*=blend*(3-2*blend)
        delta=offy+(sy-1)*v
        xx1=np.float32(xx-l+span*blend*(offx*dx-delta*dy))
        yy1=np.float32(yy-t+span*blend*(offx*dy+delta*dx))
        usable=allowed[roi] & (cv2.remap(allowed[roi].astype('float32'),xx1,yy1,cv2.INTER_LINEAR)>.999)
        patch=cv2.remap(rgb,xx1,yy1,cv2.INTER_LINEAR,borderMode=cv2.BORDER_REFLECT)
        patch[~usable]=rgb[~usable]
        after=similarity(feature(cv2.cvtColor(patch,cv2.COLOR_RGB2GRAY)))
        if not np.isfinite(after) or after<before+.02:continue
        data[roi]=patch
        info[name]=dict(correlation_before=round(before,4),correlation_after=round(after,4),
                        pixels=round(float(np.hypot(offx,offy)*span),2),vertical_scale=sy,
                        changes=int(np.any(patch!=rgb,axis=2).sum()))
    return Image.fromarray(data),info


def recover52(anchor,stacks,veto):
    # Primary detection sometimes stops at a bounding-box edge. Only add
    # pixels agreed upon by independent scales tied to the very same subject.
    empty=np.zeros_like(anchor,bool)
    total=int(anchor.sum())
    if not total:return empty
    candidates=[]
    forbidden=veto.copy()
    for stack in stacks:
        match=[]
        for m in stack:
            if m.shape!=anchor.shape or not m.any():continue
            area=int(m.sum())
            hit=int((anchor & m).sum())
            if hit<area*.16:
                forbidden|=m
                continue
            if area>total*2.35 or hit<.56*total or hit<.34*area:continue
            match.append((hit/(area+total-hit),m))
        match.sort(key=lambda p:-p[0])
        if not match or len(match)>1 and match[1][0]>.82*match[0][0]:continue
        candidates.append(match[0][1])
    if len(candidates)<2:return empty
    agreeing=[m for m in candidates if sum(iou(m,p)>.67 for p in candidates)>=2]
    if len(agreeing)<2:return empty
    core=(np.sum(agreeing,axis=0)>=2)&~forbidden
    core=attached(core,anchor,minimum=max(32,total//100))
    if not core.any():return empty
    radius=max(1,round(min(anchor.shape)*.004))
    exact=box(core,radius)&~forbidden&~anchor
    if exact.sum()>=1.18*total:return empty
    # Omit isolated tableware and tiny accessories. This mode is exclusively
    # for repairing large truncations at a bounding-box edge.
    labels,sizes=components(exact)
    return sizes[labels] >= max(48,round(.012*anchor.size),round(.10*sizes.max()))

def hands52(primary,small,medium,subject):
    # Two independent boxes have to agree to add a hand. Keep the original
    # high-resolution contour when available. A lone head accessory cannot
    # displace a pair supported by the other detectors.
    def good(row):
        return len(row)==6 and np.isfinite(row).all() and row[4]>=.52 and row[2]>row[0] and row[3]>row[1]
    def same(a,b):
        inter=max(0,min(a[2],b[2])-max(a[0],b[0]))*max(0,min(a[3],b[3])-max(a[1],b[1]))
        return inter>.48*((a[2]-a[0])*(a[3]-a[1])+(b[2]-b[0])*(b[3]-b[1])-inter)
    rows=list(primary)
    for a in small:
        if not good(a):continue
        matches=[b for b in medium if good(b) and same(a,b)]
        if len(matches)!=1:continue
        best=next((p for p in primary if good(p) and same(p,a)),matches[0])
        rows.append([*best[:4],1.1+min(a[4],matches[0][4]),best[5]])
    return distinct_hands(rows,subject)


# Tint the INPUT latent only, never a finished image. Keep red-zone composition
# independent from this hint, and never derive a target colour from the source.
_HAIR53={'green':(76,164,95),'blue':(82,127,206),'light blue':(128,184,235),
        'brown':(137,84,60),'pink':(233,131,172),'purple':(153,103,196),
        'silver':(191,199,213),'white':(221,223,228),'gray':(137,139,147),
        'black':(47,46,55),'red':(194,58,44),'orange':(223,121,45),
        'blonde':(229,182,96),'pale blonde':(248,218,158),'aqua':(82,198,201)}

def target53(text):
    import re
    if not isinstance(text,str):return ''
    text=text.lower().replace('_',' ')
    if re.search(r'\b(?:(?:two[- ]tone|split[- ]colored|multi[- ]?colored|rainbow|gradient|ombre|streaked|dual[- ]tone|different colored) hair|colored tips)\b',text):return ''
    colors=set()
    for token in text.split(','):
        token=re.sub(r'^\((.+):[0-9.]+\)$',r'\1',token.strip()).strip()
        m=re.fullmatch(r'(?:(?:very|long|short|curly|straight|wavy|messy|medium|dark|bright|light|pale|soft|pastel|silky|shiny|flowing|shoulder-length) )*(\w+) hair',token)
        if not m:continue
        c=m[1]
        c={'blond':'blonde','golden':'blonde','grey':'gray','lavender':'purple'}.get(c,c)
        if c=='blonde' and 'pale ' in token:c='pale blonde'
        if c=='blue' and 'light ' in token:c='light blue'
        if c in _HAIR53:colors.add(c)
    return next(iter(colors)) if len(colors)==1 else ''

def layout53(work,cut,folder,crop,job):
    if cv2 is None:return '未加载 OpenCV'
    a=np.asarray(work)
    mask=np.asarray(cut)>127
    bb=cut.getbbox()
    if not bb or min(bb[2]-bb[0],bb[3]-bb[1])<55:return '范围太小'
    # Head prior. Precise eye positions override the broad upper-body estimate.
    l,t,r,b=bb
    w,h=r-l,b-t
    yy,xx=np.ogrid[:work.height,:work.width]
    pts=(job.get('face34') or {}).get('points')
    if isinstance(pts,list) and len(pts)==6 and all(type(x)==int and 0<=x<=1000 for x in pts):
        x0,y0,x1,y1=crop
        p,q,z=np.array(pts,float).reshape(3,2)*[(x1-x0)*.001,(y1-y0)*.001]+[x0,y0]
        span=float(np.linalg.norm(q-p))
        if span>18:
            center=(p+q)*.5
            dx,dy=(q-p)/span
            u=((xx-center[0])*dx+(yy-center[1])*dy)/span
            v=((yy-center[1])*dx-(xx-center[0])*dy)/span
            prior=np.clip(2.0-((u/1.67)**2+((v+.62)/1.45)**2),0,1)
        else:prior=None
    else:prior=None
    if prior is None:
        inhead=mask[t:t+max(4,int(.32*h))]
        cx=np.median(np.nonzero(inhead)[1]) if inhead.any() else (l+r)/2
        upper=np.clip((.60-(yy-t)/h)*4,0,1)
        prior=upper*np.clip(1.5-abs(xx-cx)/max(.34*w,26),0,1)
    hsv=cv2.cvtColor(a,cv2.COLOR_RGB2HSV)
    hue,sat,val=cv2.split(hsv)
    # Avoid skin, highlights, deep shadow and sparse colour accents.
    colored=(sat>31)&(val>58)&~(((hue<18)|(hue>172))&(val>118)&(sat<143))
    pool=mask&(prior>.55)&colored
    if pool.sum()<max(110,(mask&(prior>.55)).sum()*.073):return '无明确发色样本，沿用角色词'
    hist=np.bincount(hue[pool],minlength=180).astype(float)
    peak=np.argmax(sum(np.roll(hist,i) for i in range(-10,11)))
    delta=np.abs((hue.astype('int16')-peak+90)%180-90)
    if (pool&(delta<20)).sum()<pool.sum()*.41:return '多种主色，沿用角色词'
    m=mask*prior*colored*np.clip((36-delta)/18,0,1)
    rad=max(.85,min(work.size)/530)
    m=cv2.GaussianBlur(m.astype('float32'),(0,0),2.1*rad)
    # Small pale flowers and hairpins often sit in low-saturation gaps between strands.
    k=int(max(3,min(19,round(min(w,h)*.032))))
    kernel=cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(2*k+1,2*k+1))
    surround=cv2.morphologyEx(m,cv2.MORPH_CLOSE,kernel)
    detail=(cv2.GaussianBlur(surround,(0,0),2*rad)*mask)[:,:,None]
    weight=(m*mask)[:,:,None]
    with Image.open(folder/'pose28.png') as im:pose=np.array(im.convert('RGB'),np.float32)
    # Suppress knots of small high-frequency edges in the original hairstyle.
    # Keep strong features on the clothing, the arm contours and wrists.
    blur=cv2.GaussianBlur(pose,(0,0),2.55*rad)
    Image.fromarray(np.clip(np.rint(pose+(blur-pose)*detail*.95),0,255).astype('uint8')).save(folder/'pose28.png')
    text=job['graph']['3']['inputs']['text']
    target=target53(text)
    if not target:return '已弱化旧发饰，发色交给 LoRA'
    with Image.open(folder/'tone28.png') as im:tone=np.array(im.convert('RGB'),np.float32)
    target_rgb=np.float32(_HAIR53[target])
    mid=np.mean(target_rgb)
    tint=target_rgb-mid+np.clip(mid*.39+tone*.61,0,255)
    enhanced=tone+weight*(tint-tone)*.68
    Image.fromarray(np.clip(np.rint(enhanced),0,255).astype('uint8')).save(folder/'tone28.png')
    soften_ornaments53(a,mask,m,job,crop,folder)
    return '生成前引导头发颜色 · '+target



def connect_stems53(im,rect,prop):
    """Protect small vertical gaps only where verified stems meet the foreground."""
    x,t,r,b=rect
    h=b-t
    if h<64 or t<4:return prop
    shafts=candles(im,rect)
    cols=shafts[t-2:t,x:r].all(0)
    if np.count_nonzero(cols&~np.r_[False,cols[:-1]])<2:return prop
    # Stop once the detected object is reached. Do not grow into free space
    # beside the stems, or retain a rectangular patch of the source character.
    y0=t+round(.08*h)
    y1=min(b,y0+round(.13*h))
    block=prop[y0:y1,x:r]
    cols=cols & shafts[y0-1,x:r] & block.any(0)
    if cols.any():
        block[:,cols] |= np.arange(y1-y0)[:,None] < block[:,cols].argmax(0)
    return prop

def infer_prop53(im,hands):
    """Infer a lit foreground prop only with corroborating geometry, lighting
    and a cluster of candle-like stems. Inputs are detected hands, not a preset box."""
    if cv2 is None or len(hands)!=2:return None
    (a,b,c,d),(l,t,r,f)=sorted(hands)
    gap=l-c
    if gap<max(86,.15*im.width) or gap>.66*im.width:return None
    if min(d,f)<.63*im.height or min(b,t)<.36*im.height:return None
    if abs(d-f)>.12*gap or abs(b-t)>.19*gap:return None
    if min(c-a,r-l)<.14*gap or max(c-a,r-l)>.88*gap:return None
    y=round((d+f)/2)
    bot=min(round(y+.094*gap),im.height)
    rgb=np.asarray(im.convert('RGB'))
    slab=rgb[max(0,round(y-.21*gap)):min(round(y+.04*gap),im.height),c:l].astype('float32')
    if len(slab)<15:return None
    # Look for two upright edges straddling a horizontally continuous object.
    k=max(2,round(gap*.005))
    change=np.linalg.norm(slab[:,2*k:]-slab[:,:-2*k],axis=2)
    score=np.mean(np.minimum(change,92.),axis=0)
    pts=[]
    for lo,hi in ((.025,.21),(.79,.975)):
        x0,x1=round(gap*lo),round(gap*hi)
        best=int(np.argmax(score[x0:x1]))+x0
        if score[best]<22 or np.mean(change[:,best]>13)<.46:return None
        pts.append(best+c+k)
    x0,x1=pts
    span=x1-x0
    if not .61*gap<=span<=.94*gap:return None
    pad=round(.022*span)
    lo,hi=max(c,x0-pad),min(l,x1+pad)
    mid=(t+b)*.5
    candidates=[]
    for frac in (.125,.10,.15,.075,.175,.05):
        top=round(mid-gap*frac)
        if top<.22*im.height or not .4<=(bot-top)/span<=1.25:continue
        rect=(lo,top,hi,bot)
        mask=candles(im,rect)
        zone=mask[max(0,top-round(.32*(bot-top))):top,lo:hi]
        col=zone.any(0)
        peaks=np.where(col&~np.r_[False,col[:-1]])[0]
        if not 2<=len(peaks)<=6 or np.ptp(peaks)<.102*span:continue
        if np.mean((peaks>.21*span)&(peaks<.86*span))<.66:continue
        bright=rgb[:top,lo:hi][mask[:top,lo:hi]]
        if len(bright)<20 or ((bright[:,0]>=238)&(bright[:,1]>=202)).mean()<.14:continue
        if (hi-lo)*(bot-top)>.30*im.width*im.height:continue
        candidates.append((len(peaks),rect))
    if not candidates:return None
    # Prefer the first central proposal with at least three corroborating shafts.
    for n,rect in candidates:
        if n>=3:return rect
    return candidates[0][1] if len(candidates)>=2 else None


def soften_ornaments53(image,area,pigment,job,crop,folder):
    """Blur small pale high-contrast features surrounded by hair in conditioning only.
    Requires an explicit negative for flowers. Facial anchors, skin and objects win."""
    import re
    pos=job['graph']['3']['inputs']['text'].lower().replace('_',' ')
    neg=job['graph']['4']['inputs']['text'].lower().replace('_',' ')
    if not re.search(r'\b(?:hair flower|lilies in hair|flower hair ornament)\b',neg) or re.search(r'\b(?:flower|flowers|lily|lilies|floral|rose|roses)\b',pos):return
    h,w=area.shape;unit=min(w,h)
    hsv=cv2.cvtColor(image,cv2.COLOR_RGB2HSV)
    hue,sat,val=cv2.split(hsv)
    # Smooth tiny light components. Avoid flooding the diffuse cheek highlights.
    high=(val>164)&(sat<50)&area
    n,labels,stats,_=cv2.connectedComponentsWithStats(u8(high),8)
    hit=np.zeros_like(area)
    reach=max(6,round(unit*.084))
    near=cv2.GaussianBlur(pigment.astype('float32'),(0,0),reach*.39)
    skin=((hue<16)|(hue>173))&(sat>17)&(sat<175)&(val>149)
    avoid=cv2.GaussianBlur(skin.astype('float32'),(0,0),unit*.033)>.32
    pts=(job.get('face34') or {}).get('points')
    if isinstance(pts,list) and len(pts)==6:
        x,y,r,b=crop
        p,q,v=np.float32(pts).reshape(3,2)*[(r-x)/1000,(b-y)/1000]+[x,y]
        radius=int(.44*np.linalg.norm(q-p))
        for point in (p,q,v):
            yy,xx=np.ogrid[:h,:w]
            avoid|=(yy-point[1])**2+(xx-point[0])**2<=radius**2
    for i in range(1,n):
        x,y,a,b,num=stats[i]
        if num<max(6,unit*unit*.000014) or max(a,b)>.152*unit:continue
        cut=np.s_[y:y+b,x:x+a]
        part=labels[cut]==i
        if near[cut][part].mean()<.089 or avoid[cut][part].mean()>.25:continue
        hit[cut]|=part
    if not hit.any():return
    radius=max(3,round(unit*.038))
    patch=cv2.dilate(u8(hit),cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(2*radius+1,)*2))
    feather=cv2.GaussianBlur(patch.astype('float32')/255,(0,0),radius*.47)
    alpha=(feather*area*~avoid)[:,:,None]
    for fname in ('pose28','tone28'):
        with Image.open(folder/(fname+'.png')) as f:buf=np.array(f.convert('RGB'),dtype='float32')
        reduced=cv2.GaussianBlur(buf,(0,0),unit*.026)
        delta=np.clip(alpha*1.23,0.,1.)*(reduced-buf)
        Image.fromarray(np.clip(np.rint(buf+delta),0,255).astype('uint8')).save(folder/(fname+'.png'))





def crown54(cut,folder,crop,job):
    """Use only the chosen headpiece and verified facial landmarks at sampling time.
    Never extend the user's selection or composite synthetic parts into the result."""
    mode=job.get('crest54')
    if mode not in ('horns','hat'):return '没有匹配的双角或白帽，沿用角色词'
    if cv2 is None:return '未加载 OpenCV，沿用角色词'
    pts=job.get('points34') or (job.get('face34') or {}).get('points')
    if not isinstance(pts,list) or len(pts)!=6 or any(type(k)!=int or not 0<=k<=1000 for k in pts):
        return '缺少五官定位，沿用角色词'
    x,y,r,b=crop
    p,q,m=np.array(pts,float).reshape(3,2)*[(r-x)*.001,(b-y)*.001]+[x,y]
    span=float(np.linalg.norm(q-p))
    if span<22 or span>(r-x)*.6:return '脸部尺度不合适，沿用角色词'
    center=(p+q)*.5
    dx,dy=(q-p)/span
    mouth=(m-center)/span
    if dx<.5 or abs(mouth@[dx,dy])>.56 or not .22<mouth@[-dy,dx]<1.34:
        return '五官位置不稳定，沿用角色词'
    yy,xx=np.ogrid[:cut.height,:cut.width]
    u=((xx-center[0])*dx+(yy-center[1])*dy)/span
    v=((yy-center[1])*dx-(xx-center[0])*dy)/span
    inside=np.asarray(cut)>127
    horn=mode=='horns'
    if horn:
        t=np.clip((-v-.51)/1.03,0,1)
        shift=.79+.49*t+.09*np.sin(4.8*t)
        offset=(abs(u)-shift)/(.185*(1-t)**.76+.01)
        plane=(v<-.51)&(v>-1.54)&(abs(offset)<1)
        # Detect two high side lobes of the editable silhouette (e.g. original
        # animal ears). Reuse that space instead of creating another pair below.
        lobes=[]
        for sign in (-1,1):
            roi=(u*sign>1.26)&(u*sign<1.60)&(v<-1.89)&(v>-2.1)
            lobes.append(int((roi&inside).sum())>.048*span*span)
        if all(lobes):
            start=.94;end=2.18
            t=np.clip((-v-start)/(end-start),0,1)
            shift=.96+.58*t+.13*np.sin(np.pi*t)
            offset=(abs(u)-shift)/(.255*(1-t)**.69+.025)
            plane=(v<-start)&(v>-end)&(abs(offset)<1)


        pigment=np.float32([25,37,43])
    else:
        low=-.88-.084*u*u
        edge=(v<=low)&(abs(u)<1.95)
        plane=((v<=low)&(v>low-.23)&(abs(u)<1.94)) | (((u/1.09)**2+((v+1.03)/.91)**2<1)&edge)
        plane|=(v>low-.50)&edge&(abs(u)<1.46)
        pigment=np.float32([218,217,231])
    for half in (u<0,u>=0):
        side=half&plane
        if side.sum()<.095*span*span or (inside&side).sum()<side.sum()*(.72 if horn else .49):
            return '发顶红区或画布不足，未强加轮廓。请核对五官与蒙版'
    prior=np.clip((2.1-abs(u))*2.5,0,1)*np.clip((-v-.12)*3.,0,1)*np.clip((v+2.6)*3,0,1)
    w=prior*inside
    shape=cv2.GaussianBlur(plane.astype('float32'),(0,0),max(.6,.005*span) if horn else max(.7,.009*span))
    for name,k in [('pose28',.15),('tone28',.11)]:
        file=folder/(name+'.png')
        with Image.open(file) as im:frame=np.array(im,np.float32)
        soft=cv2.GaussianBlur(frame,(0,0),min(26.,max(2.,span*k)))
        frame=np.rint(frame+(soft-frame)*w[:,:,None]).astype(np.float32)
        if name=='pose28':
            guide=pigment;blend=.94
            if horn:
                guide=np.full_like(frame,244)
                guide[abs(offset)<.78]=16
                blend=.98
        else:
            guide=pigment+(frame-128)*.19;blend=.83
            if horn:
                glint=np.exp(-((offset+.51)/.26)**2)[:,:,None]
                guide=pigment+(frame-128)*.13+glint*np.float32([79,79,58])
                blend=.94
        weight=(shape*inside*blend)[:,:,None]
        Image.fromarray(np.clip(np.rint(frame+(guide-frame)*weight),0,255).astype('uint8')).save(file)
    if horn:
        g=cv2.GaussianBlur(shape,(0,0),max(1,span*.035))
        # A soft noise mask only. The separate full-size binary compositing mask
        # is kept intact, even for a downgraded or resumed task.
        Image.fromarray(np.rint(np.asarray(cut)*(1-g*.20)).astype('uint8')).save(folder/'cut.png')
    return '双角 · 跟随双眼角度' if horn else '白帽 · 跟随双眼角度'



def portrait55(cut,folder,crop,job,root):
    """Locally marked details influence ControlNet + latent input only.
    The final matte is never read back from this sampling mask."""
    from pathlib import Path
    import hashlib, base64, io
    if cv2 is None:raise ValueError('立绘引导需要 OpenCV')
    profile=job.get('identity55')
    if not isinstance(profile,dict) or profile.get('version')!=1 or profile.get('kind') not in ('horns','hat','detail'):
        raise ValueError('请在身份选项重新绑定本地立绘')
    kind=profile['kind']
    def verify(path,key,limit):
        fp=Path(path)
        if not fp.is_absolute() or str(fp).startswith(('\\\\','//')) or not fp.is_file() or fp.stat().st_size>limit:
            raise ValueError('角色 LoRA 或本地立绘不可用，请重新绑定')
        h=hashlib.sha256()
        with fp.open('rb') as f:
            for part in iter(lambda:f.read(1<<20),b''):h.update(part)
        if h.hexdigest()!=profile.get(key):raise ValueError('角色 LoRA 或立绘已变化，请重新绑定')
        return fp
    graph=job['graph']
    names=[n['inputs'].get('lora_name','') for n in graph.values() if n.get('class_type')=='LoraLoader' and n['inputs'].get('strength_model',0)>0]
    match=[n for n in names if Path(n).name==profile.get('role')]
    if len(match)!=1 or '..' in Path(match[0]).parts or Path(match[0]).is_absolute():
        raise ValueError('身份档案不属于当前角色，请重新选择')
    verify(Path(root)/'models'/'loras'/match[0],'modelHash',4<<30)
    fp=verify(profile['file'],'sha256',64<<20)
    def axes(points,crop):
        if not isinstance(points,list) or len(points)!=6 or any(type(i)!=int or not 0<=i<=1000 for i in points):
            raise ValueError('请先标记画面左眼、右眼和嘴')
        x,y,r,b=crop
        p,q,m=np.float32(points).reshape(3,2)*[(r-x)/1000,(b-y)/1000]+[x,y]
        c=(p+q)*.5;span=float(np.linalg.norm(q-p))
        if span<22 or span>(r-x)*.65:raise ValueError('眼距过小或过大，请使用清晰的正面近景')
        dx,dy=(q-p)/span
        rot=np.float32([[dx,dy],[-dy,dx]])
        u,v=rot@(m-c)/span
        if dx<.5 or abs(u)>.56 or not .22<v<1.34:raise ValueError('请按画面从左到右重新标记双眼和嘴部')
        return c,span,rot
    with Image.open(fp) as im:
        if im.width*im.height>32000000 or im.getexif().get(274,1)!=1:raise ValueError('请用方向正常且不超过 3200 万像素的立绘')
        im.thumbnail((2000,2000),Image.Resampling.LANCZOS)
        ref=np.array(im.convert('RGB'))
    h,w=ref.shape[:2]
    pc,ps,pr=axes(profile['points'],(0,0,w,h))
    tc,ts,tr=axes(job.get('points34'),crop)
    with Image.open(io.BytesIO(base64.b64decode(profile['mask'],validate=True))) as f:
        if f.width*f.height>4000000 or abs(f.width*h-f.height*w)>max(h,w)*2:raise ValueError('立绘选区已失效')
        m=np.array(f.convert('L').resize((w,h),Image.Resampling.NEAREST))>127
    # Suppress the source's eyes/mouth even if a brush crossed the brows.
    y,x=np.where(m)
    uv=np.column_stack((x-pc[0],y-pc[1]))@pr.T/ps
    u,v=uv.T
    valid=(abs(u)<4.1)&(v>-4.5)&(v<.88)&((v<-.19)|(abs(u)>.86))
    m[y[~valid],x[~valid]]=False
    if m.sum()<.045*ps*ps or m.mean()>.65 or m.sum()<len(x)*.4:
        raise ValueError('请只涂立绘中需要引导的头饰及邻近发丝，避开五官、衣服和背景')
    uv=uv[valid][::max(1,int(m.sum()/14000))]
    wide=kind=='hat'
    # Match the actual available space. Deform the outer brim more than the
    # inner hairline. Height fitting is separate so tilted horns keep their roots.
    inside=np.asarray(cut)>127
    safe=cv2.distanceTransform(u8(inside),cv2.DIST_L2,3)>max(2,.035*ts)
    lift=.19 if kind=='horns' else 0.
    def attempt(sx,sy):
        xx,yy=uv.T
        uu=xx*sx if not wide else np.sign(xx)*(np.minimum(abs(xx),1)*.89+np.maximum(abs(xx)-1,0)*sx)
        vv=yy*sy-lift
        if wide:vv=vv-np.clip(abs(xx)-1,0,2)*.085
        coords=np.rint(tc+np.column_stack((uu,vv))@tr*ts).astype(int)
        x,y=coords.T
        ok=(x>=0)&(x<cut.width)&(y>=0)&(y<cut.height)
        ok[ok]=safe[y[ok],x[ok]]
        return ok.mean(),min([ok[g].mean() for g in (xx<0,xx>=0,yy<np.percentile(yy,10)) if g.any()])
    choices=[]
    for sx in ([.43,.40,.37,.34,.31,.28,.25,.22] if wide else [1.06,1.,.95,.9,.85,.8,.75]):
        for sy in np.arange(1.,.265,-.03):
            score,minor=attempt(sx,sy)
            fit=score*3+minor*2+sx*.24+sy*.38
            if kind=='horns':
                fit=score*3+minor*2+min(sx,.94)*.14+sy*.86-max(0,.91-sx)*.97
            choices.append((fit,score,minor,sx,float(sy)))
    _,score,minor,sx,sy=max(choices)
    if score<.93 or minor<.82:raise ValueError('当前发顶红区太窄，无法完整容纳立绘选区。请检查五官和红区或改用训练词')
    focus=job.get('focus56') is True
    leftHeight=rightHeight=sy
    curve=focus and kind=='horns'
    if curve:
        # Cap the difference between the two sides. Fit the tips as well as
        # the much larger forehead, otherwise the sparse ends disappear.
        sx=min(1.03,max(.91,sx))
        def taper56(y):return sx-.20*np.clip((-y-1.72)/1.64,0,1)
        def height56(side):
            block=uv[(uv[:,0]*side>.36)&(uv[:,1]<-.85)]
            if len(block)<10:return sy
            upper=block[:,1]<np.percentile(block[:,1],12)
            for height in np.linspace(1,.28,73):
                a,b=block.T
                cols,rows=np.rint(tc+np.column_stack((a*taper56(b),b*height-lift))@tr*ts).astype(int).T
                ok=(cols>=0)&(cols<cut.width)&(rows>=0)&(rows<cut.height)
                ok[ok]=safe[rows[ok],cols[ok]]
                if ok.mean()>.987 and ok[upper].mean()>.96:return float(height)
            return sy
        l,r=height56(-1),height56(1)
        leftHeight=min(l,r+.11);rightHeight=min(r,l+.11)
    wings=[sx,sx]
    if wide and focus:
        for i,sign in enumerate((-1,1)):
            section=uv[uv[:,0]*sign>1.]
            if len(section)<12:continue
            for width in [.52,.49,.46,.43,.40,.37,.34,.31,.28,.25,.22]:
                xs,ys=section.T
                uvx=sign*(.89+(abs(xs)-1)*width)
                uvy=ys*sy-np.clip(abs(xs)-1,0,2)*.085
                ix,iy=np.rint(tc+np.column_stack((uvx,uvy))@tr*ts).astype(int).T
                good=(ix>=0)&(ix<cut.width)&(iy>=0)&(iy<cut.height)
                good[good]=safe[iy[good],ix[good]]
                if good.mean()>.989:
                    wings[i]=width
                    break
        wings=[min(t,min(wings)+.13) for t in wings]
    yy,xx=np.ogrid[:cut.height,:cut.width]
    dx,dy=tr[0];u=((xx-tc[0])*dx+(yy-tc[1])*dy)/ts
    v=((yy-tc[1])*dx-(xx-tc[0])*dy)/ts
    a=u/sx if not wide else np.sign(u)*(np.minimum(abs(u)/.89,1)+np.maximum(abs(u)-.89,0)/np.where(u<0,*wings))
    b=(v+np.clip(abs(a)-1,0,2)*.085)/sy if wide else (v+lift)/sy
    if curve:
        b=(v+lift)/(leftHeight+(rightHeight-leftHeight)*np.clip((u+.45)/.9,0,1))
        a=u/taper56(b)
    rx,ry=pr[0]
    mx=np.float32(pc[0]+ps*(a*rx-b*ry));my=np.float32(pc[1]+ps*(a*ry+b*rx))
    def warp(arr):return cv2.remap(arr,mx,my,cv2.INTER_LINEAR)
    alpha=warp(np.float32(m))
    region=(v<-.15)|(abs(u)>.81)
    shape=alpha*inside*region
    if shape.sum()<ts*ts*.018:raise ValueError('可用的立绘选区太小，请扩大选区')
    detail=warp(ref).astype(np.float32)
    def blur(a,r):return cv2.GaussianBlur(np.float32(a),(0,0),max(.65,min(28,ts*r)))
    weight=blur(shape,.009)*inside*region
    prior=np.clip((2.35-abs(u))*3,0,1)*np.clip((-v-.11)*4.,0,1)*np.clip((v+3.)*3,0,1)*inside
    if kind=='detail':prior*=np.clip(blur(shape,.125)*3,0,1)
    flags={}
    if focus:
        ink=np.zeros_like(detail)
        opacity=np.zeros_like(weight)
        if job.get('accent56') and wide:
            ink,opacity,flags=accent56(job['accent56'],profile['role'],u,v,ts,inside,axes)
        stable=np.zeros_like(weight)
    # Remove legacy ear silhouettes where the bound reference has an intact crown.
    # Extrapolate only from outside the matte into the old protrusions, as an
    # input to sampling. Complex textures outside may still influence this estimate.
    drop=np.zeros_like(weight)
    if kind!='detail' and np.any(uv[:,1]<-1.38) and np.any((shape>.6)&(u<-.3)) and np.any((shape>.6)&(u>.3)):
        high=(-v-.78 if wide else -v-(1.19-.19*np.minimum(abs(u),1.7)**2))
        if wide and focus:
            high+=np.clip((abs(u)-.9)*.94,0,.94)
        if curve:
            # Do not reconstruct away a whole strip of hair above the band.
            # Only remove the silhouette well above the mapped roots.
            high=-v-(1.53-.115*np.minimum(abs(u),1.7)**2)
            if sy<.42:
                high=-v-(1.22-.19*np.minimum(abs(u),1.7)**2)
        top=inside&(high>-.20)&(abs(u)<2.27)
        if wide and focus:top&=(v<-.58)
        # Avoid an all-or-nothing decision when a click moves by one pixel.
        space=np.clip((.40-(top&(shape<=.01)).sum()/max(1,inside.sum()))/.12,0.,1.)
        if space>0 and top.any():
            context=np.array(Image.open(folder/'canvas.png').convert('RGB'))
            exterior=(cv2.distanceTransform(u8(~inside),cv2.DIST_L2,3)>.14*ts)&(v<-.35)&(abs(u)<3.)
            x0,y0,x1,y1=crop
            exterior[:y0]=False;exterior[y1:]=False;exterior[:,:x0]=False;exterior[:,x1:]=False
            if exterior.any():
                dist,idx=cv2.distanceTransformWithLabels(u8(~exterior),cv2.DIST_L2,5,labelType=cv2.DIST_LABEL_PIXEL)
                lookup=np.zeros((int(idx.max())+1,3),np.float32)
                lookup[idx[exterior]]=context[exterior]
                bg=blur(lookup[idx],.10)
                # Blend the Voronoi boundaries between distant samples. Keep
                # edge colours near the original background at the contour.
                tiny=cv2.resize(bg,(max(2,cut.width//10),max(2,cut.height//10)),interpolation=cv2.INTER_AREA)
                smooth=cv2.resize(cv2.GaussianBlur(tiny,(0,0),max(1.,.033*ts)),cut.size)
                bg+=(smooth-bg)*np.clip(dist/ts-.11,0,.92)[:,:,None]
                drop=np.float32(space*inside*np.clip((high+.05)*7,0,1)*np.clip((2.29-abs(u))*4,0,1))
                if focus:
                    bg,stable=extension56(context,exterior,ts,bg)
                    if curve and sy>=.42:drop*=.12+.88*stable
                    if wide:drop*=np.where(v>-.68,stable,1.)
    clear=None
    if job.get('clear55'):
        with Image.open(io.BytesIO(base64.b64decode(job['clear55'],validate=True))) as f:
            if f.width*f.height>4000000:raise ValueError('旧饰标记过大')
            x0,y0,x1,y1=crop
            clear=np.zeros_like(inside)
            clear[y0:y1,x0:x1]=np.array(f.convert('L').resize((x1-x0,y1-y0),Image.Resampling.NEAREST))>127
        clear&=inside&((abs(u)>1.)|(v<-.34)|(v>1.05))
        if not clear.any() or clear.sum()>inside.sum()*.22:
            raise ValueError('旧饰标记需落在人物选区内，避开脸部，且不超过红区的 22%')
        Image.fromarray(u8(clear)).save(folder/'clear55.png')
    for name in ('pose28','tone28'):
        path=folder/(name+'.png')
        with Image.open(path) as im:frame=np.array(im,np.float32)
        if clear is not None:
            # Sample past the edge of the old decoration, only write to the brush mark.
            kernel=cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(13,13))
            patch=cv2.inpaint(np.uint8(frame),cv2.dilate(u8(clear),kernel),max(3.,.05*ts),cv2.INPAINT_NS)
            # Defocus regenerated specular edges. A median fill suppresses
            # bright petals without borrowing the colour of nearby skin.
            num,labels,rects,_=cv2.connectedComponentsWithStats(u8(clear))
            if num>512:raise ValueError('旧饰标记太零碎，请用连续笔画重新涂选')
            for k,(left,top,width,height,count) in enumerate(rects[1:],1):
                sl=np.s_[top:top+height,left:left+width]
                region55=labels[sl]==k
                data=patch[sl][region55]
                patch[sl][region55]=np.uint8(.24*data+.76*np.percentile(data,28,axis=0))
            if not focus:frame[clear]=patch[clear]
            else:
                # Avoid embossing a circular brush rim on the sleeve.
                # Retain the continuation of broad cloth folds as conditioning.
                outer=cv2.dilate(u8(clear),kernel)
                field=cv2.inpaint(np.uint8(frame),outer,max(3.,.045*ts),cv2.INPAINT_TELEA)
                feather=blur(clear,.036)
                smooth=blur(.58*field+.42*patch,.034)
                frame+=(smooth-frame)*(np.maximum(feather,np.float32(clear)*.98)*inside)[:,:,None]
        soft=blur(frame,.155 if name=='pose28' else .11)
        frame+=(soft-frame)*prior[:,:,None]
        if drop.any():frame+=(bg-frame)*drop[:,:,None]
        blend=weight[:,:,None]*(.92 if name=='pose28' else .86)
        frame+=(detail-frame)*blend
        if focus and opacity.any():
            frame+=(ink.astype(np.float32)-frame)*opacity[:,:,None]
        Image.fromarray(np.uint8(np.rint(frame).clip(0,255))).save(path)
    if focus:
        # Optional after-sampling layer. Always write the corresponding raw
        # sample separately. Never fill the lower contour of the face.
        fg=np.zeros_like(detail);amount=np.zeros_like(weight)
        if drop.any():
            amount=drop*stable*(1-np.clip(blur(shape,.042)*3,0,1))*.94
            fg[:]=bg
            # The old ear shape can survive the latent as a triangular dark
            # patch. Use this correction only where both exterior sides agree
            # and there really are two high side lobes.
            light=context[(exterior)&(abs(u)<2.8)&(v>-2.6)].mean(axis=1)
            lobes=all(np.count_nonzero(inside&(u*z>1.19)&(u*z<1.65)&(v<-1.93))>.036*ts*ts for z in (-1,1))
            if lobes and light.size>ts and np.percentile(light,90)-np.percentile(light,10)<35:
                topEdge=np.sqrt(np.clip(1-(u/1.66)**2,.02,1))*1.39
                above=np.clip((-v-topEdge-.015)*9.,0,1)
                above*=np.clip((-v-.33)*2,0,1)*np.clip((2.-abs(u))*6,0,1)
                above*=np.clip(stable*1.45,0,1)*(1-np.clip(blur(shape,.032)*2,0,1))
                amount=np.maximum(amount,above*.99)
            if wide:
                # Remove the old ribbon/false brim *above* a fitted wing.
                # Never infer across dissimilar walls or below the temple.
                fringe=np.clip((abs(u)-1.72)*5,0,1)*np.clip((2.65-abs(u))*5,0,1)
                fringe*=np.clip((-v+.24)*6,0,1)*np.clip((v+2.5)*4,0,1)
                fringe*=np.clip((stable-.68)*4,0,1)*(1-np.clip(blur(shape,.035)*2.2,0,1))
                amount=np.maximum(amount,fringe*.98)
        if opacity.any():
            fg[opacity>0]=ink[opacity>0]
            amount=np.maximum(amount,opacity*.96)
        rgba=np.dstack((fg,255*amount*inside))
        Image.fromarray(np.uint8(np.rint(rgba).clip(0,255))).save(folder/'edits56.png')
    # Soft noise restraint. Never paint reference pixels on the decoded result.
    noise=blur(weight,.026)*inside*region
    Image.fromarray(np.uint8(np.rint(np.asarray(cut)*(1-noise*.132-drop*(1-noise)*.225)))).save(folder/'cut.png')
    Image.fromarray(np.uint8(np.rint(weight*255))).save(folder/'guide55.png')
    note=dict(kind=kind,scaleX=round(sx,3),scaleY=round(sy,3),coverage=round(float(score),4),minimum=round(float(minor),4))
    if focus:note.update(wings=wings,leftHeight=round(leftHeight,3),rightHeight=round(rightHeight,3),accessories=flags)
    (folder/'guide55.json').write_text(json.dumps(note),encoding='utf8')
    if focus:
        status='分侧适配 · 角高左 %.0f%% / 右 %.0f%%'%(leftHeight*100,rightHeight*100) if curve else ('帽檐左右外侧比例 %.0f%% / %.0f%%'%(wings[0]*100,wings[1]*100) if wide else '局部发饰')
        for k,v in flags.items():
            status+=' · '+('侧带' if k=='bow' else '发夹')+('可用' if v=='ok' else '空间不足，跳过')
        return status
    return '本地立绘 · 选区有效覆盖 %.1f%% · 高度适配 %.0f%%'%(score*100,sy*100)


def extension56(context,exterior,ts,previous):
    """Find support on both sides of the silhouette along the same scanline.
    Opposite sides that do not agree are left to the old interpolation."""
    h,w=exterior.shape
    columns=np.broadcast_to(np.arange(w,dtype=np.int32),(h,w))
    left=np.maximum.accumulate(np.where(exterior,columns,-1),axis=1)
    right=np.minimum.accumulate(np.where(exterior,columns,w)[:,::-1],axis=1)[:,::-1]
    pair=(left>=0)&(right<w)&(right-left<5.7*ts)
    strip=cv2.GaussianBlur(np.float32(context),(0,0),max(1.,ts*.046))
    rows=np.arange(h)[:,None]
    a=strip[rows,left.clip(0,w-1)];b=strip[rows,right.clip(0,w-1)]
    close=np.clip((106-np.max(abs(a-b),axis=2))/59,0,1)*pair
    f=np.float32((columns-left)/np.maximum(1,right-left))[:,:,None]
    pred=a+(b-a)*f
    mix=cv2.GaussianBlur(np.float32(close),(0,0),max(1.,ts*.04))[:,:,None]
    recon=cv2.GaussianBlur(pred*close[:,:,None],(0,0),max(1.,ts*.04))
    return previous*(1-mix)+recon,mix[:,:,0]

def accent56(spec,who,u,v,ts,inside,axes):
    """A second, separately verified local reference supplies tiny accessory shapes.
    Never transfer the face. Discard clipped components as a whole."""
    import hashlib
    from pathlib import Path
    if not isinstance(spec,dict) or spec.get('role')!=who or not isinstance(spec.get('marks'),list) or not 0<len(spec['marks'])<=6:
        raise ValueError('配饰档案与当前角色不符')
    f=Path(spec['file'])
    if not f.is_absolute() or str(f).startswith(('\\\\','//')) or not f.is_file() or f.stat().st_size>64<<20 or hashlib.sha256(f.read_bytes()).hexdigest()!=spec.get('sha256'):
        raise ValueError('本机配饰参考已移动或变化，请取消配饰复原后重试')
    with Image.open(f) as im:
        if im.width*im.height>32000000:raise ValueError('配饰参考过大')
        img=np.array(im.convert('RGB'))
    h,w=img.shape[:2]
    c,span,rot=axes(spec.get('points'),(0,0,w,h))
    dx,dy=rot[0]
    x=np.float32(c[0]+span*(u*dx-v*dy))
    y=np.float32(c[1]+span*(u*dy+v*dx))
    ink=cv2.remap(img,x,y,cv2.INTER_LINEAR)
    strength=np.zeros(inside.shape,np.float32)
    flags={}
    for obj in spec['marks']:
        name=obj['label']
        if name not in ('pin','bow'):raise ValueError('配饰类型无效')
        zone=np.zeros((h,w),np.uint8)
        for polygon in obj['polygons']:
            if not 3<=len(polygon)<=160:raise ValueError('配饰轮廓无效')
            cv2.fillPoly(zone,[np.int32(polygon)],255,cv2.LINE_AA)
        if zone.sum()>255*span*span*.5:raise ValueError('配饰选区超过范围')
        raw=cv2.remap(zone,x,y,cv2.INTER_LINEAR).astype('float32')/255
        ok=inside&(np.abs(u)<1.85)&(v>-.91)&(v<1.16)&((np.abs(u)>.94)|((np.abs(u)>.54)&(v<-.23)))
        if raw.sum()<8 or raw[ok].sum()<.88*raw.sum():
            flags[name]='skip';continue
        strength=np.maximum(strength,raw*ok)
        flags[name]='ok'
    return ink,strength,flags

def cuff56(src,interior,zone,edge,rect,size,hands,scale):
    """Bridge a marked ornament only across a narrow join next to a protected hand.
    The two material samples must be disconnected and inside the editable region.
    Work along the ridge between these samples, leaving protected pixels alone.
    """
    x,y,w,h,count=rect
    if not hands or max(w,h)>=.24*min(size) or min(w,h)<=.42*max(w,h):return False
    if not any(min(x+w,r)>max(x,l) and min(y+h,b)>max(y,t) for l,t,r,b in hands):return False
    if not np.all(interior[zone]):return False
    gap=cv2.distanceTransform(u8(~zone),cv2.DIST_L2,3)
    bank=(gap>1)&(gap<=min(w,h)*.17)&interior
    _,labels,stats,centres=cv2.connectedComponentsWithStats(u8(bank))
    ends=[j for j in range(1,len(stats)) if stats[j,-1]>max(32,count*.045)]
    if len(ends)==2:
        first,last=ends
        vec=centres[last]-centres[first]
        span=np.linalg.norm(vec)
        if span>.72*max(w,h) and span<1.6*max(w,h):
            dy,dx=np.indices(zone.shape,dtype=np.float32)-centres[first,::-1,None,None]
            along=(dx*vec[0]+dy*vec[1])/span
            cross=(dy*vec[0]-dx*vec[1])/span
            travel=np.clip(along[zone]/span,0,1)[:,None]
            # Bend towards the interior ridge of the narrow join.
            thick=cv2.distanceTransform(u8(interior),cv2.DIST_L2,3)
            mid=zone&(np.abs(along-.5*span)<.13*span)
            offset=0.
            if mid.any():
                offset=np.clip(np.average(cross[mid],weights=thick[mid]**3),-.125*span,.125*span)
            path=cross[zone]-offset*np.sin(travel[:,0]*np.pi)
            strips=[]
            for j in ends:
                samples=(labels==j)&(gap>=2)
                if samples.sum()<16:break
                bins=np.rint(cross[samples]).astype(int)
                lo,hi=bins.min(),bins.max()
                if hi-lo<.28*span:break
                axis=np.arange(lo,hi+1)
                colors=src[samples]
                values=np.array([np.median(colors[bins==u],axis=0) for u in axis if (bins==u).any()])
                positions=np.unique(bins)
                values=cv2.GaussianBlur(values,(1,0),sigmaX=0,sigmaY=max(1.,.017*span))
                strip=np.stack([np.interp(path,positions,v) for v in values.T],axis=1)
                strips.append(strip)
            if len(strips)==2:
                f=travel
                joined=strips[0]*(1-f)+strips[1]*f
                fade=np.minimum(1,edge[zone]/max(2.,scale))[:,None]
                src[zone]+=(joined-src[zone])*fade
                return True
    return False

def finish56(gen,mask,folder,crop,clear=False,areas=""):
    """Conservative changes inside the user matte. Original sample kept on disk."""
    with Image.open(folder/'edits56.png') as f:
        def at_size(image):
            return np.array(image.crop(tuple(crop)).resize(gen.size,Image.Resampling.LANCZOS),np.float32)
        rgba=at_size(f.convert('RGBA'))
    edited=np.array(gen,np.float32)
    weight=rgba[:,:,3:4]/255
    weight*=np.float32(np.asarray(mask)>127)[:,:,None]
    if clear:
        with Image.open(folder/'clear55.png') as f:
            mark=(at_size(f)>127)&(np.asarray(mask)>127)
        if mark.any():
            # Repair only the explicitly painted source jewellery. A robust
            # edge-colour extension avoids bleeding skin and plate colours.
            hands,_=read_hints(areas,gen.size)
            mark8=u8(mark)
            edge=cv2.distanceTransform(mark8,cv2.DIST_L2,3)
            scale=max(2.,min(gen.size)/170.)
            kernel=cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(9,9))
            exclude=cv2.dilate(mark8,kernel)
            n,idx,rects,_=cv2.connectedComponentsWithStats(mark8)
            for k,(x,y,w,h,count) in enumerate(rects[1:],1):
                if count<36:continue
                margin=int(scale*5)
                sl=np.s_[max(0,y-margin):y+h+margin,max(0,x-margin):x+w+margin]
                zone=idx[sl]==k
                src=edited[sl]
                if cuff56(src,np.asarray(mask)[sl]>127,zone,edge[sl],rects[k],gen.size,hands,scale):continue
                ring=(exclude[sl]==0)&(np.asarray(mask)[sl]>127)
                if ring.sum()<48:continue
                # Detect compact colour outliers relative to the local clothing.
                # Leave ordinary cloth folds and unmarked pixels alone.
                sat=src.max(axis=2)-src.min(axis=2)
                neutral=np.median(src[ring],axis=0)
                delta=src-neutral
                chroma=delta.max(axis=2)-delta.min(axis=2)
                outsiders=zone&(chroma>max(34.,float(np.percentile(chroma[ring],80))+8))
                extent=cv2.connectedComponentsWithStats(u8(outsiders))
                for j,stat in enumerate(extent[2][1:],1):
                    if stat[-1]<max(15,count*.009):continue
                    piece=extent[1]==j
                    sample=src[piece]
                    if np.median(sat[piece])<38:continue
                    # Avoid skin-toned edge fragments and stray strands.
                    if np.mean((sample[:,0]>sample[:,1]+12)&(sample[:,0]>sample[:,2]+16)&(sample[:,0]>140))>.6:continue
                    kernel=cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(9,9))
                    work=cv2.dilate(u8(piece),kernel)>0
                    work&=zone
                    if not work.any():continue
                    support=cv2.dilate(u8(work),kernel)>0
                    support&=(~work)&(np.asarray(mask)[sl]>127)&(chroma<36)
                    if support.sum()<16:continue
                    patch=src.copy()
                    # Keep the material on the sleeve side of a hand boundary.
                    lower=np.percentile(src[support],20,axis=0)
                    upper=np.percentile(src[support],84,axis=0)
                    patch=np.clip(patch,lower-10,upper+10)
                    repair=cv2.inpaint(np.uint8(patch.clip(0,255)),u8(work),max(2.,scale),cv2.INPAINT_NS)
                    src[work]=repair[work]
    edited+=(rgba[:,:,:3]-edited)*weight
    return Image.fromarray(np.uint8(np.rint(edited).clip(0,255)))
