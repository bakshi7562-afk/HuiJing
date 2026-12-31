"""Optional real local corpus. Read-only, no copied files, no image generation."""
import sys,runpy,tempfile,json,os
from pathlib import Path
from PIL import Image
here=Path(__file__).resolve().parent
infer='--vision' in sys.argv
runtime20=runpy.run_path(str(Path(__file__).resolve().with_name('runtime20.py')))
root,code20=runtime20['paths20']()
discover=runpy.run_path(str(here/'history81.py'))['output_files24']
images=sorted(discover(root/'output'),key=lambda p:p.as_posix())
limit=min(100,len(images))
if not limit:raise SystemExit('No ordinary PNG output available for this optional probe.')
sample=[images[i*len(images)//limit] for i in range(limit)]
assert len(set(sample))==limit
j=runpy.run_path(str(here/'judge10.py'))
with tempfile.TemporaryDirectory() as t:
    sys.argv=['vision82.py',str(sample[0]),str(Path(t)/'info.txt'),'meta']
    v=runpy.run_path(str(here/'vision82.py'))['metadata'].__globals__
    policy=runpy.run_path(str(here/'score13.py'))
    count=0
    metadata=0
    for path in sample:
        v['src']=str(path)
        desc=v['metadata']()
        if 'KSampler' in desc:metadata+=1
        im=j['read'](path)
        assert im.width>0 and im.height>0
        j['corners'](im)
        assert isinstance(desc,str) and len(desc)>0
        count+=1
    print('PASS decoded, metadata read and pixel check',count,'KSampler',metadata,flush=True)
    total=eligible=0
    for p in (Path.home()/'Pictures/Huijing').glob('*/scores.json'):
        if not (p.parent/'job.json').exists():continue
        config=json.loads((p.parent/'job.json').read_text(encoding='utf-8-sig'))
        items=json.loads(p.read_text(encoding='utf-8-sig'))
        for item in policy['ranked'](items,config):
            total+=1
            if item['eligible']:eligible+=1
    print('Historical local candidate ratings',total,'eligible under new defaults',eligible,flush=True)
    if infer:
        import numpy as np,torch,comfy.sd
        assert torch.cuda.is_available() and torch.cuda.mem_get_info()[0]>6400*1024**2
        with torch.inference_mode():
            model=comfy.sd.load_clip(ckpt_paths=[str(root/'models/text_encoders/qwen3vl_4b_fp8_scaled.safetensors')],clip_type=comfy.sd.CLIPType.KREA2)
            seen=bad=remaining=rectangles=0
            for i,path in enumerate(sample):
                img=j['read'](path)
                if img.width==img.height:continue
                rectangles+=1
                data=torch.from_numpy(np.array(img).astype(np.float32)/255)[None]
                def ask(prompt):
                    return model.decode(model.generate(model.tokenize(prompt,image=data),do_sample=False,max_length=34))
                claims=['frame|横构图|image is wider than it is tall','frame|竖构图|image is taller than it is wide']
                checks,_=v['confirm8']('\n'.join(claims),ask)
                if len(checks)==2:
                    seen+=1
                    for row in checks:
                        if '|Y|' in row and (('wider' in row)!=(img.width>img.height)):bad+=1
                for row in v['frame13'](checks,img.size):
                    if '|Y|' in row and (('wider' in row)!=(img.width>img.height)):remaining+=1
                if (i+1)%10==0:print('Visual review',i+1,'answered both',seen,'wrong Y',bad,flush=True)
            print('Visual geometry benchmark',rectangles,'answered',seen,'raw wrong Y',bad,'retained wrong Y',remaining,flush=True)
            assert remaining==0
            del model
