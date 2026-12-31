"""One policy for reports, automatic selection, and restored queue checkpoints."""
import runpy
from pathlib import Path
portrait=runpy.run_path(str(Path(__file__).resolve().with_name('portrait14.py')))
zones=runpy.run_path(str(Path(__file__).resolve().with_name('zones15.py')))
LABELS=('角色特征','构图景别','动作神态','肢体自然度','环境光影','画面整洁')
WEIGHTS=(30,20,15,15,15,5)
DEFAULTS={'roleMin':7,'frameMin':6,'actionMin':6}

def policy(cfg):
    gates=[]
    for key,default in DEFAULTS.items():
        value=cfg.get(key,default)
        if type(value) is not int or not 5<=value<=10:
            raise ValueError('角色、构图、动作门槛须为 5 至 10 的整数')
        gates.append(value)
    total=cfg.get('threshold',72)
    if type(total) is not int or not 0<=total<=100:raise ValueError('最低总分范围为 0 至 100')
    return total,(*gates,5,0,5)

def assess(item,cfg):
    total,gates=policy(cfg)
    ref=bool(cfg.get('reference'))
    role=bool(cfg.get('role','').strip() or cfg.get('standards'))
    reasons=[]
    item.update(score=None,eligible=False,reasons=reasons,decision19='待核对')
    if cfg.get('name10') and not role:reasons.append('缺少目标角色特征或标准图')
    if item.get('error'):
        reasons.append('评估失败')
        return
    rows=item.get('rows')
    if not isinstance(rows,(list,tuple)) or len(rows)!=6:
        reasons.append('评分不完整')
        return
    if cfg.get('portrait14') and ref:
        issues=portrait['compare'](cfg['portrait14'],item.get('observed14'))
        item['checks14']=issues
        reasons.extend(issues.values())
        if cfg.get('review15'):
            item['checks15']=zones['issues'](item,cfg)
            reasons.extend(item['checks15'])
    qty_bad=False
    if ref:
        counts=zones['counts19'](cfg.get('counts19'))
        for key,target in counts.items():
            got=item['seen19'].get(key) if isinstance(item.get('seen19'),dict) else None
            label=zones['OBJECTS19'][key]
            if type(got) is not int or not 0<=got<=20:reasons.append(label+'数量待核对')
            elif got!=target:
                reasons.append(f'{label}数量不符，目标 {target}，识别 {got}')
                qty_bad=True
            elif key=='moon' and target==1 and item.get('sky19'):reasons.append('疑似月牙旁还有圆形亮斑，请核对天空')
    item['quantityMismatch19']=qty_bad
    weighted=weight=0
    missing=False
    for i,row in enumerate(rows):
        if (i==0 and not role) or (i in (1,2,4) and not ref):continue
        score=row[0] if isinstance(row,(list,tuple)) and len(row)==2 else None
        if type(score) not in (float,int) or not 0<=score<=10:
            missing=True
            reasons.append(LABELS[i]+'缺少有效分数')
            continue
        if cfg.get('portrait14') and ref and i in (1,2):
            if portrait['mismatches'](issues,i):score=min(score,4)
        if qty_bad and i==5:score=min(score,4)
        if score<gates[i]:reasons.append(f'{LABELS[i]} {score:g} < {gates[i]}')
        weighted+=WEIGHTS[i]*score
        weight+=WEIGHTS[i]
    if not missing:
        item['score']=round(10*weighted/weight,1)
        if item['score']<total:reasons.append(f"总分 {item['score']:g} < {total}")
    item['eligible']=not reasons
    uncertain=('待核对','缺失','缺少','不清','不完整','疑似','可能','其他')
    item['decision19']='达标' if not reasons else '待核对' if all(any(k in r for k in uncertain) for r in reasons) else '未达标'

def ranked(items,cfg):
    for item in items:assess(item,cfg)
    return sorted(items,key=lambda x:(not x['eligible'],-(x['score'] if x['score'] is not None else -1)))
