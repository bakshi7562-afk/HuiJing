"""Synthetic pixels and model responses. No real images or network."""
import sys,types,contextlib,runpy,tempfile
from pathlib import Path
from PIL import Image
class Model:
    def tokenize(self,prompt,image=None,llama_template=None):
        if image is None:assert llama_template and "text task" in llama_template
        if prompt.startswith("Examine"):
            self.shapes.append(tuple(image.shape[1:3]))
        return prompt
    def decode(self,x):return x
    def generate(self,prompt,**kw):
        if self.checkmode=="motion23":
            if prompt.startswith("请根据图片客观识别"):
                return '{"people":2,"motion":[["两人牵手","both people holding hands"],["两人站立","both people standing"]]}'
            if prompt.startswith("Analyze"):return "pose|站立|standing\nscene|舞厅|ballroom"
            if prompt.startswith("Inspect"):return "pose|伸出手臂|extending arms"
            if prompt.startswith("Check each"):
                return "\n".join(line.split("|")[0]+"|Y" for line in prompt.splitlines()[1:])
        if prompt.startswith("Verify bilingual"):
            return "\n".join(line.split("|")[0]+"|Y" for line in prompt.splitlines()[1:])
        if self.checkmode=="learn":
            if prompt.startswith("Analyze"):
                fields={"scene":"city night scene","gaze":"眼神柔和","pose":"左手平放于身侧","props":"handmade bronze bell"}
                return "\n".join(k+"|中文|"+fields.get(k,"-") for k in "shot position direction visible pose gaze scene architecture layers props light frame style paint clothes".split())
            if prompt.startswith("Inspect"):
                return "gaze|中文|Eyes slightly upward, expression serene, lips parted.\npose|中文|right hand index finger touching lips"
            if prompt.startswith("Translate numbered"):
                translations={"city night scene":"城市夜景","Eyes slightly upward":"眼睛略微上望","expression serene":"神情宁静","lips parted.":"嘴唇微张","眼神柔和":"gentle gaze","左手平放于身侧":"left hand resting at side","right hand index finger touching lips":"右手食指轻触嘴唇","handmade bronze bell":"手工铜铃"}
                lines=[row.split("|",1) for row in prompt.splitlines()[1:]]
                return "\n".join(n+"|"+translations.get(t,"-") for n,t in reversed(lines))
            if prompt.startswith("Check each"):
                values=[row.split("|",2) for row in prompt.splitlines()[1:]]
                return "\n".join(n+"|"+("N" if t=="handmade bronze bell" else "U" if t=="left hand resting at side" else "Y") for n,k,t in values)
        if self.checkmode in ("dense","partialbatch","overflow") and prompt.startswith("Analyze"):
            tags=", ".join("object "+str(i) for i in range(96 if self.checkmode=="overflow" else 44))
            return "\n".join(k+"|中文|"+dict(visible=tags,paint="fine lines",shot="close-up",props="tray, tray, tray, tongs").get(k,"example") for k in "shot position direction visible pose gaze scene architecture layers props light frame style paint clothes".split())
        if prompt.startswith("Check each"):
            self.batches.append(prompt)
            if self.checkmode=="partialbatch" and len(self.batches)==2:raise RuntimeError("second batch failed")
            if self.checkmode=="error":raise RuntimeError("simulated")
            if self.checkmode=="invalid":return "yes!"
            values=[]
            for row in prompt.splitlines()[1:]:
                n,k,t=row.split("|",2)
                values.append(n+"|"+{"smile":"Y","egg tart":"N","croissant":"U"}.get(t,"U"))
                if self.checkmode=="duplicate" and t=="smile":values.append(n+"|Y")
            return "\n".join(values+["900|Y","0|N","hello"])
        if self.checkmode=="partial" and prompt.startswith("Analyze"):return "scene|海边|beach"
        if self.checkmode=="partial" and prompt.startswith("Translate"):return "scene|夜空|night sky"
        if self.checkmode=="partial" and prompt.startswith("Describe"):raise RuntimeError("missing")
        if self.checkmode=="audit" and prompt.startswith("Inspect"):raise RuntimeError("no audit")
        if self.checkmode=="detect" and prompt.startswith("Locate"):raise RuntimeError("no box")
        if prompt.startswith("Locate"):return self.boxes
        if prompt.startswith("Inspect"):return "gaze|微笑|smile\nprops|面包|bread\nlight|侧光|side lighting"
        if prompt.startswith("Examine"):
            if self.fail:raise RuntimeError("synthetic crop failure")
            if "pupils" in prompt:return "gaze|微笑|smile\npose|错误分类|wrong"
            return "pose|指向|pointing left\nprops|托盘|tray"
        return "\n".join(k+"|中文|"+dict(shot="medium shot",pose="pointing",props="egg tart, croissant",gaze="slight smile").get(k,"example") for k in "shot position direction visible pose gaze scene architecture layers props light frame style paint clothes".split())
bridge11="--bridge" in sys.argv
exe=Path(__file__).resolve().with_name("Huijing-1.0.6.exe")
m=Model()
sd=types.SimpleNamespace(load_clip=lambda **kw:m,CLIPType=types.SimpleNamespace(KREA2=2))
sys.modules["comfy"]=types.SimpleNamespace(sd=sd)
sys.modules["comfy.sd"]=sd
sys.modules["torch"]=types.SimpleNamespace(inference_mode=contextlib.nullcontext,from_numpy=lambda x:x,cuda=types.SimpleNamespace(is_available=lambda:False))
def check(test,name):
    assert test,name
    print("PASS",name)
with tempfile.TemporaryDirectory() as td:
    pic=Path(td)/"mock.png";out=Path(td)/"out.txt"
    Image.new("RGB",(1200,680),"grey").save(pic)
    def run(boxes,fail=False,mode="ok"):
        m.checkmode=mode;m.batches=[]
        m.shapes=[];m.boxes=boxes;m.fail=fail
        sys.argv=["vision82.py",str(pic),str(out)]
        runpy.run_path(str(Path(__file__).with_name("vision82.py")))
        s=out.read_text(encoding="utf8")
        assert not s.startswith("ERROR"),s
        return s
    boxes='{"face":[400,110,610,410],"person":[200,0,810,980],"hands":[290,560,800,740]}'
    s=run(boxes)
    s_original=s
    check("check8|gaze|Y|smile" in s and "check8|props|N|egg tart" in s and "check8|props|U|croissant" in s,"review binds original IDs")
    check("review11|visual|1" in s,"visual review policy for live sessions")
    check("check8|pose|U|pointing left" in s and "check8|props|U|tray" in s,"review crop findings on source")
    check("check8|gaze|U|slight smile" in s and "check8|props|U|bread" in s,"review alternate descriptions")
    check("check8|gaze|Y|smile" in s.splitlines() and "detail|pose|指向|pointing left" in s.splitlines(),"records are on separate lines")
    check(all(line.count("|")== (4 if line.startswith("pair13|") else 3 if line.startswith(("check8|","detail|","evidence|")) else 2) for line in s.splitlines()),"structured record boundaries")
    check(len(set(m.shapes))==2 and all(max(hw)<=672 for hw in m.shapes),"two crops")
    check("detail|gaze" in s and "detail|pose" in s and "wrong" not in s,"crop field isolation")
    check("props|中文|egg tart, croissant" in s and "evidence|props|面包|bread" in s,"retain inventory")
    check("evidence|gaze|中文|slight smile" in s,"retain first read")
    s=run('{"person":[200,0,810,980]}')
    check(len(m.shapes)==2 and "人物框" in s,"fallback")
    for b in ["{}",'{"hands":[-1,5,0,1]}',"broken JSON","[]"]:
        s=run(b)
        check(not m.shapes and "pose|中文|pointing" in s,"invalid boxes "+b)
    check("复核失败" in run(boxes,True),"inference fallback")


    check("check8|gaze|U|smile" in run(boxes,mode="duplicate"),"duplicate decision uncertain")
    for mode in ("invalid","error"):
        fallback=run(boxes,mode=mode)
        check("review11|visual|1" in fallback,"failed review requires manual picks "+mode)
        check("check8|" not in fallback and "egg tart, croissant" in fallback,"keep analysis "+mode)

    learned=run("{}",mode="learn")
    check("gaze|眼睛略微上望，神情宁静，嘴唇微张|Eyes slightly upward, expression serene, lips parted." in learned,"translation precedes review in full pipeline")
    check("evidence|gaze|眼神柔和|gentle gaze" in learned and "check8|gaze|Y|gentle gaze" in learned,"check the reverse translation against image")
    check("check8|pose|U|left hand resting at side" in learned and "check8|props|N|handmade bronze bell" in learned,"untrusted verdicts survive translation")
    if bridge11:
        (Path(td)/"learn12.txt").write_text(learned,encoding="utf8")
        import subprocess
        (Path(td)/"mock11.txt").write_text(s_original,encoding="utf8")
        (Path(td)/"failed11.txt").write_text(fallback,encoding="utf8")
        subprocess.run([str(exe),"--testBridge11"],cwd=td,timeout=20,check=True,creationflags=subprocess.CREATE_NO_WINDOW)
        log=(Path(td)/"bridge11.log").read_text(encoding="utf-8-sig")
        print(log)
        assert "FAIL" not in log and log.count("PASS")==11
    check("gaze|中文|slight smile" in run(boxes,mode="audit"),"review error keeps original")
    check("props|中文|egg tart, croissant" in run(boxes,mode="detect"),"detection error keeps inventory")
    partial=run(boxes,mode="partial")
    check("scene|海边|beach" in partial and "scene|夜空|night sky" not in partial,"retry cannot erase scene")
    batch=run(boxes,mode="dense")
    check(len(m.batches)==3 and all(len(b.splitlines())<=25 for b in m.batches),"bounded review batches")
    check("check8|paint|U|fine lines" in batch and "check8|visible|U|object 42" in batch,"late fields past original limit")
    check(batch.count("check8|props|U|tray")==1,"single decision for repeated claims")
    batch=run(boxes,mode="partialbatch")
    check("check8|shot|U|close-up" in batch and "check8|paint|U|fine lines" in batch and "1 批复核失败" in batch,"isolate failure and continue")
    batch=run(boxes,mode="overflow")
    check(len(m.batches)==3 and "check8|paint|U|fine lines" in batch,"all fields get a chance on overflow")
    large=run('{"face":[200,100,650,800],"person":[100,0,850,1000]}')
    check("shot|中文|medium shot" in large and "check8|shot|U|medium shot" in large,"geometry conflict flagged instead of silently changing crop")
    group=run(boxes,mode="motion23")
    check("verify|pose|两人牵手|both people holding hands" in group and "people23|2|ok" in group,"group motion in deep result")
    check("pose|站立|standing" in group.splitlines() and "evidence|pose|伸出手臂|extending arms" in group,"retain stance alongside arm detail")
    check("check8|pose|Y|both people holding hands" in group and "check8|pose|Y|both people standing" in group,"review each interaction on the full image")
    check("portrait14|" not in group and not m.shapes,"no single portrait crop on a group")

