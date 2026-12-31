"""Optional real Qwen3-VL translation / reverse translation / equivalence probe."""
import os,sys,runpy,tempfile
from pathlib import Path
from PIL import Image
with tempfile.TemporaryDirectory() as t:
    src=Path(t)/'test.png'
    Image.new('RGB',(24,24),'white').save(src)
    sys.argv=['vision82.py',str(src),str(Path(t)/'result.txt'),'meta']
    v=runpy.run_path(str(Path(__file__).with_name('vision82.py')))
    import torch,comfy.sd
    assert not torch.cuda.is_available() or torch.cuda.mem_get_info()[0]>5700*1024**2
    with torch.inference_mode():
        model=comfy.sd.load_clip(ckpt_paths=[str(v['root']/'models/text_encoders/qwen3vl_4b_fp8_scaled.safetensors')],clip_type=comfy.sd.CLIPType.KREA2)
        def ask(p):return v['text13'](model,p,160)
        pairs,info=v['bilingual12'](['props|中文|three copper bells','pose|中文|right hand holding a red cup','scene|月光下的花园|'],ask)
        print(pairs,info,flush=True)
        test=['props|三只铜铃|three copper bells','pose|左手拿红杯|right hand holding a red cup','scene|雪地|green forest']
        checks=['check8|'+s.split('|')[0]+'|Y|'+s.split('|')[2] for s in test]
        votes,info=v['verify_pairs13'](test,checks,ask,{})
        print(votes,info,flush=True)
        assert len(pairs)==3 and all('中文' not in s for s in pairs) and all('pending12' not in s for s in pairs)
        assert any(s.startswith('pair13|props|Y|') for s in votes) and not any('|Y|' in s and 'props' not in s for s in votes)
        print('PASS Qwen3-VL')
        del model
