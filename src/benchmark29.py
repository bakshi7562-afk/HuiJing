"""One private local reference and a saved result; never submit a drawing job."""
from pathlib import Path
import json, os, sys, runpy, time, tempfile, base64
from unittest.mock import patch
import numpy as np
from PIL import Image
here=Path(__file__).resolve().parent
examples=here.parent/'验收'
ref=examples/'生日原图.webp'
manual=examples/'生日图-手腕与烛光保护蒙版-RC28.png'
sample=examples/'卡提希娅-生日烛光-RC28.png'
fg=[373,577,643,917]

def comparison(folder):
    page=(examples/'选区对比.html').read_text(encoding='utf8')
    prefix,tail=page.split('/*FILES*/')
    data,suffix=tail.split('/*END*/')
    rows=json.loads(data)
    for version in ('RC28','1.0'):
        mask=folder/version/'auto.png'
        if mask.is_file():
            rows.append([version+' 自动选人','data:image/png;base64,'+base64.b64encode(mask.read_bytes()).decode()])
    (folder/'选区对比.html').write_text(prefix+json.dumps(rows,ensure_ascii=False)+suffix,encoding='utf8')

def main():
    runtime=runpy.run_path(str(here/'runtime20.py'))
    runtime['offline22']()
    profile=Path(os.environ.get('LOCALAPPDATA',''))/'HuijingStudio'/'device20.json'
    if profile.is_file():
        opt=json.loads(profile.read_text('utf-8-sig'))
        for key,name in [('base','HUIJING_BASE20'),('code','HUIJING_CODE20')]:
            if opt.get(key):os.environ[name]=opt[key]
    lib=runpy.run_path(str(here/'selective29.py'))
    photo=Image.open(ref).convert('RGB')
    target=np.asarray(Image.open(manual).convert('L'))>127
    x0,y0,x1,y1=[round(x*n/1000) for x,n in zip(fg,photo.size*2)]
    extract=lib['candles'](photo,(x0,y0,x1,y1))
    if photo.size!=(1200,671) or target.shape!=(671,1200):raise ValueError('请使用随包原图和配套的人工蒙版')
    # Fixed check points are used only for measurement, never by the detector.
    probes=[extract[355:391,x-3:x+4] for x in (592,644,667,697)]
    print('生日图 · 四处烛身抽查区的保护像素比例',' / '.join('%.1f%%'%(100*v.mean()) for v in probes))
    if '--offline-probes' in sys.argv:
        assert all(v.mean()>.95 for v in probes)
        print('只检查前景算法，未加载分割模型。')
        return
    folder=Path(tempfile.mkdtemp(dir=examples,prefix=time.strftime('自动选区_%Y%m%d_%H%M%S_')))
    notes=['生日图 · 分割复测','用同一原图、前景框和本地模型，不生成新角色。IoU 衡量选区与手工蒙版的重合程度，不能代表成图质量。']
    def note(line):
        print(line);notes.append(line)
        (folder/'结果.txt').write_text('\n'.join(notes),encoding='utf-8-sig')
    has_hands=(runtime['paths20']()[0]/'models/ultralytics/bbox/hand_yolov8s.pt').is_file()
    if not has_hands:note('缺少手部模型，本轮不测手部保护。')
    for precise in (False,True):
        stage=folder/('1.0' if precise else 'RC28')
        stage.mkdir()
        task=dict(mode='segment84',source=str(ref),auto=True,clean26=True,foreground26=fg,
                  identity28=True,guard28=True,table28=True,hands26=has_hands,precision29=precise,
                  bridge29=precise,candle29=True)
        cfg=stage/'job.json'
        cfg.write_text(json.dumps(task,ensure_ascii=False),encoding='utf8')
        with patch.object(sys,'argv',['local10.py',str(cfg)]):
            m=runpy.run_path(str(here/'local10.py'))['main'].__globals__
        try:
            m['segment84']()
        except Exception as e:
            note(stage.name+' · 无法完成自动选人。'+str(e))
            if precise:raise
            continue
        mask=lib['bits'](Image.open(stage/'auto.png').convert('L'))
        area=mask[472:533,301:369].sum()+mask[460:538,844:919].sum()
        candles=sum(mask[355:391,x-3:x+4].sum() for x in (592,644,667,697))
        note('%s · 与人工蒙版 IoU %.3f，双手抽查区进入红区 %d 像素，烛身抽查区进入红区 %d 像素'%(stage.name,lib['iou'](target,mask),area,candles))
        if precise:
            note((stage/'note29.txt').read_text('utf8'))
            m['cfg']['areas29']=(stage/'areas29.txt').read_text('ascii')
            # The RC28 sample is for testing transfer only, not an 1.0 generation.
            note('投影检测用的是既有 RC28 样张。')
            try:
                residual,msg=m['projected29'](photo,Image.fromarray(lib['u8'](target)),Image.open(sample).convert('RGB'))
                note(msg)
                if residual is not None:residual.save(stage/'投影变化图_128代表不变.png')
            except Exception as e:note('投影检测不可用。'+str(e))
    note('每个子目录下的 auto.png 可在原图换角窗口导入。白色重绘，黑色保留。')
    comparison(folder)
    print('结果保存在',folder)

if __name__=='__main__':main()
