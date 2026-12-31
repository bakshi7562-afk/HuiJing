"""1.0 single-image local GPU check, no downloads, no 8188 queue."""
import json,sys,os,time,base64,subprocess,tempfile,runpy,zipfile,traceback
from pathlib import Path
here=Path(__file__).resolve().parent
ref=here.parent/'验收'/'生日原图.webp'
def worker():
    runpy.run_path(str(here/'runtime20.py'))['offline22']()
    import torch
    if not torch.cuda.is_available():raise RuntimeError("PyTorch 没有检测到 CUDA")
    gpu=torch.cuda.get_device_name(0)
    print("GPU",gpu)
    if 'RTX 4080' not in gpu:raise RuntimeError("当前 GPU 不是 RTX 4080，停止测试")
    free,total=torch.cuda.mem_get_info()
    print("显存 可用 / 总量 MiB",free//1048576,total//1048576)
    if free<3300*1048576:raise RuntimeError("可用显存不足，请关闭其他占用显存的程序再试")
    if '--probe' in sys.argv:return
    torch.cuda.reset_peak_memory_stats()
    sys.argv=[str(here/'local10.py'),sys.argv[-1]]
    try:runpy.run_path(sys.argv[0],run_name='__main__')
    finally:print("PyTorch 峰值占用 / 预留 MiB",torch.cuda.max_memory_allocated()//1048576,torch.cuda.max_memory_reserved()//1048576)
def task(mask,areas,graph,w,h):
    graph['6']['inputs'].update(width=w,height=h)
    return dict(mode='draft',report31=True,width=w,height=h,graph=graph,source=str(ref),mask84=base64.b64encode(mask).decode(),
                areas29=areas,precision29=True,bridge29=True,shadow29=True,lock26=True,redraw26=.82,identity28=True,
                count=1,seed=179276034779703,canny=True,direct18=True)
def compare32(out,plain,result):
    page="""<!doctype html><html lang="zh"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>绘境 · 投影对比</title>
<style>body{background:#151720;color:#fff;font:16px system-ui;margin:4vw auto;width:min(94%,1200px)}section{position:relative}img{width:100%;display:block}#topimg{position:absolute;inset:0;clip-path:inset(0 50% 0 0)}input{width:100%;accent-color:#ffc882}p{display:flex;justify-content:space-between}</style>
<h2>投影对比</h2><p><span>保留原背景</span><span>投影贴合</span></p>
<section><img alt="调影后" src="data:image/png;base64,AFTER"><img id="topimg" alt="调影前" src="data:image/png;base64,BEFORE"></section>
<input aria-label="对比位置" type="range" value="50" oninput="document.getElementById('topimg').style.clipPath='inset(0 '+(100-this.value)+'% 0 0)'"></html>"""
    images=[base64.b64encode(pic.read_bytes()).decode() for pic in (result,plain)]
    (out/'投影对比.html').write_text(page.replace('BEFORE',images[1]).replace('AFTER',images[0],1),encoding='utf8')

def main():
    parent=here.parent/'Results';parent.mkdir(exist_ok=True)
    out=Path(tempfile.mkdtemp(dir=parent,prefix=time.strftime('%Y%m%d_%H%M%S_')))
    print(out)
    log=out/'test.txt'
    def say(msg):
        print(msg,flush=True)
        with log.open('a',encoding='utf8') as f:f.write(str(msg)+'\n')
    def run(file,*args):
        ts=time.monotonic()
        with subprocess.Popen([sys.executable,'-I','-B','-u','-X','utf8',str(here/file),*args],
            cwd=out,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,encoding='utf8',errors='replace') as child:
            for line in child.stdout:say(line.rstrip())
        say('本阶段耗时 %.1f 秒'%(time.monotonic()-ts))
        return child.returncode==0
    report=[log]
    try:
        import numpy as np
        from PIL import Image
        settings=Path(os.environ['LOCALAPPDATA'])/'HuijingStudio'/'device20.json'
        cfg=json.loads(settings.read_text('utf-8-sig')) if settings.exists() else {}
        root=Path(cfg.get('base') or r'D:\AI\ComfyUI')
        os.environ.update(HUIJING_BASE20=str(root),HUIJING_CODE20=cfg.get('code') or str(root),HUIJING_PROFILE20='compact',PYTHONUTF8='1')
        if not run('test4080.py','--probe'):raise RuntimeError("GPU 检查未通过")
        missing=[]
        say("纯 WAI V17 测试 · 不加载角色 LoRA，不评估特定角色还原度")
        for name in ('segm/person_yolov8m-seg.pt','bbox/hand_yolov8s.pt'):
            if not (root/'models/ultralytics'/name).is_file():missing.append(name)
        if missing:raise RuntimeError('请检查本机模型，未下载或替换任何文件。'+'、'.join(missing))
        seg=dict(mode='segment84',report33=True,source=str(ref),auto=True,clean26=True,foreground26=[373,577,643,917],identity28=True,
                 guard28=True,table28=True,hands26=True,precision29=True,bridge29=True,candle29=True)
        job=out/'segment.json';job.write_text(json.dumps(seg),encoding='utf8')
        if not run('local10.py',str(job)):raise RuntimeError('自动选人失败')
        mask=out/'auto.png';report.append(mask)
        areas=(out/'areas29.txt').read_text('ascii')
        report.extend([out/'areas29.txt',out/'note29.txt'])
        for part in ['hands28.png','prop29.png','subject33.png','veto33.png','rawprop33.png']:
            if (out/part).is_file():report.append(out/part)
        m=np.asarray(Image.open(mask).convert('L'))>127
        say('重绘比例 %.2f%%，手部抽查区进入重绘 %d 像素，烛身抽查区进入重绘 %d 像素'%(100*m.mean(),m[472:533,301:369].sum()+m[460:538,844:919].sum(),sum(m[355:391,x-3:x+4].sum() for x in (592,644,667,697))))
        manual=np.asarray(Image.open(ref.parent/'生日图-手腕与烛光保护蒙版-RC28.png').convert('L'))>127
        for name,roi in [('右上臂',np.s_[350:424,880:974]),('右腕外侧',np.s_[420:553,980:1100]),('烛火周围',np.s_[318:387,575:716]),('蛋糕右上沿',np.s_[375:490,735:789]),('蛋糕顶部装饰',np.s_[375:432,503:560])]:
            pred,goal=m[roi],manual[roi]
            say('%s 对照人工蒙版，漏选 %d，多选 %d 像素'%(name,(goal&~pred).sum(),(pred&~goal).sum()))
        say('自动与人工选区 IoU %.4f，选区重合不代表角色还原度'%((m&manual).sum()/(m|manual).sum()))
        graph=json.loads((here/'case4070.json').read_text())
        missing=[]
        for i,cat,key in [('1','checkpoints','ckpt_name'),('8','controlnet','control_net_name')]:
            folder=root/'models'/cat
            d=graph[i]['inputs']
            files=list(folder.rglob(d[key]))
            if len(files)!=1:missing.append(d[key]+' 匹配数 '+str(len(files)))
            else:d[key]=str(files[0].relative_to(folder))
        if missing:raise RuntimeError('已保留分割结果。请检查本机模型。'+'、'.join(missing))
        for w,h in [(1024,576),(768,432)]:
            folder=out/str(w);folder.mkdir()
            spec=folder/'job.json'
            spec.write_text(json.dumps(task(mask.read_bytes(),areas,graph,w,h)),encoding='utf8')
            say('WAI V17 %d × %d  30 步  CFG 4  重绘 82%%'%(w,h))
            if run('test4080.py','--draw',str(spec)):break
            if w==768 or not any(k in log.read_text('utf8').lower() for k in ['显存不足','out of memory','outofmemoryerror']):
                raise RuntimeError('一采未完成，请查看日志')
            say('显存不足，降低分辨率重试一次')
        result=folder/'draft_01.png';report.append(result)
        report.extend(folder/name for name in ['before31.png','after31.png','allowed31.png','fit31.json'])
        swap=folder/'swap84'
        plain=swap/'draft_01_plain.png'
        if plain.exists():
            report.append(plain)
            compare32(out,plain,result)
        a=np.asarray(Image.open(swap/'base.png').convert('RGB'))
        keep=np.asarray(Image.open(swap/'mask.png').convert('L'))==0
        for pic in report:
            if pic.name not in ('draft_01.png','draft_01_plain.png'):continue
            delta=np.any(np.asarray(Image.open(pic).convert('RGB'))!=a,axis=2)
            say('%s 蒙版外变化 %d / %d 像素'%(pic.name,(delta&keep).sum(),keep.sum()))
            if (pic==plain or not plain.exists()) and (delta&keep).any():raise RuntimeError('未调影背景一致性未通过')
        if plain.exists():
            change=np.asarray(Image.open(result).convert('RGB'),dtype=np.int16)-np.asarray(Image.open(plain).convert('RGB'),dtype=np.int16)
            touched=np.any(change,axis=2)
            guard=~keep
            for name in ('hands28.png','prop29.png'):
                if (out/name).is_file():
                    guard=guard|(np.asarray(Image.open(out/name).getchannel('A'))>0)
            say('调影对照 · 人物及保护区 %d，桌面抽查 %d，右侧墙字抽查 %d，亮度最大改变量 %d'%(touched[guard].sum(),touched[555:].sum(),touched[60:370,720:].sum(),np.abs(change).max()))
            if touched[guard].any() or np.ptp(change,axis=2).any() or np.abs(change).max()>30:
                raise RuntimeError('调影范围或色差检查未通过，请保留调影前版本')
        say('完成，需目视核对手腕、烛火及阴影。')
    except Exception:
        say(traceback.format_exc());return 1
    finally:
        with zipfile.ZipFile(out/'Report.zip','x',zipfile.ZIP_DEFLATED) as z:
            for p in report:
                if p.exists():z.write(p,p.name)
        print(out/'Report.zip')
    return 0
if __name__=='__main__':
    if '--probe' in sys.argv or '--draw' in sys.argv:worker()
    else:sys.exit(main())
