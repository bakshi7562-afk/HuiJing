"""Windows build and regression runner shared by Verify-Huijing.cmd and VerifyRC22.ps1."""
import json
import os
from pathlib import Path
import subprocess
import sys
import time

here=Path(__file__).resolve().parent
app=here/'Huijing-1.0.6.exe'
flags=('testRC35 testRC34 testRC29 testRC28 testRC27 testRC26 testRC25 testRC24 testRC22 testRC20 testRC19 testRC18 testRC17 testRC16 testRC15 testRC14 '
       'testRC13 testRC12 testRC11 testRC10 test9 testMatch testVision test6 testRC test10 '
       'test84 test83 test81 testK testBank preview8').split()
logs=[{'testMatch':'match8','test6':'test61','preview8':'ui-check'}.get(flag,flag) for flag in flags]+['pass72']
minimum={'testRC35':34,'testRC34':25,'testRC29':12,'testRC28':17,'testRC27':22,'testRC26':14,'testRC25':30,'testRC24':46,'testRC22':18,'testRC20':18}
def run(command,timeout=120):
    startup=subprocess.STARTUPINFO()
    startup.dwFlags|=subprocess.STARTF_USESHOWWINDOW
    startup.wShowWindow=subprocess.SW_HIDE
    result=subprocess.run(command,cwd=here,timeout=timeout,capture_output=True,
        encoding='utf8',errors='replace',startupinfo=startup,creationflags=subprocess.CREATE_NO_WINDOW)
    lines=result.stdout.splitlines()
    if result.returncode or any(line.startswith('FAIL') for line in lines):
        print('\n'.join(lines[-15:]), result.stderr[-1500:])
        raise SystemExit('检查未完成：'+str(command))
    return lines

def passed(name,lines,n=1):
    count=sum(line.startswith('PASS') for line in lines)
    errors=[line for line in lines if line.startswith('FAIL')]
    if count<n or errors:
        print('\n'.join(errors))
        raise SystemExit('结果异常或检查数减少：'+name)
    print(name,count,flush=True)
    return count

def main():
    config=Path(os.environ['LOCALAPPDATA'])/'HuijingStudio'/'device20.json'
    settings=json.loads(config.read_text(encoding='utf-8-sig')) if config.is_file() else {}
    root=os.environ.get('HUIJING_BASE20') or settings.get('base') or r'D:\AI\ComfyUI'
    code=os.environ.get('HUIJING_CODE20') or settings.get('code') or root
    os.environ.update(HUIJING_BASE20=root,HUIJING_CODE20=code,HUIJING_PYTHON20=sys.executable,
        HUIJING_PROFILE20='standard',HUIJING_ADULT24='0',PYTHONUTF8='1')
    manifest=json.loads((here/'regression22.json').read_text(encoding='utf-8-sig'))
    known=list(manifest['portable'])+manifest['additional']
    suites=sorted(here.glob('verify*.py'),key=lambda f:f.name.casefold())
    if sorted(known)!=sorted(f.stem for f in suites) or len(known)<21:
        raise SystemExit('检查清单和文件不匹配，请使用完整解压包。')
    system=Path(os.environ['SystemRoot'])/'System32'
    run([system/'cmd.exe','/d','/c','build10.cmd'])
    version=run([system/'WindowsPowerShell/v1.0/powershell.exe','-NoLogo','-NoProfile',
                 '-NonInteractive','-Command',"(Get-Item -LiteralPath '.\\Huijing-1.0.6.exe').VersionInfo.FileVersion"])
    if version!=['1.0.57.0']:raise SystemExit('程序版本与源码不一致')
    run([app,'--testPlus'])
    extra50=run([sys.executable,'-I','-B','-X','utf8',here/'test_plus.py'])
    passed('plus',extra50,13)
    passed('cuff56',run([sys.executable,'-I','-B','-X','utf8',here/'test_cuff56.py']),9)
    passed('portrait55',run([sys.executable,'-I','-B','-X','utf8',here/'test_portrait55.py']),31)
    passed('features54',run([sys.executable,'-I','-B','-X','utf8',here/'test_features54.py']),22)
    passed('precision53',run([sys.executable,'-I','-B','-X','utf8',here/'test_precision53.py']),16)
    print('增强功能回归通过，以下为原有用例统计')
    start=time.time()-1
    for flag in flags:run([app,'--'+flag],105 if flag=='test81' else 45)
    count=0
    for name in logs:
        f=here/(name+'.log')
        if f.stat().st_mtime<start:raise SystemExit('未生成新的检查记录：'+name)
        count+=passed(name,f.read_text(encoding='utf-8-sig').splitlines(),minimum.get(name,1))
    for line in (here/'match8.log').read_text(encoding='utf-8-sig').splitlines():
        if line.startswith(('extra=','sky total','fixtures')):print(line)
    cross=0
    for f in suites:
        extra=[]
        if f.stem=='verify_vision7':extra=['--bridge']
        if f.stem=='verify_rc17' and '--installed-nodes' in sys.argv:extra=['--schema',root]
        result=run([sys.executable,'-I','-B','-X','utf8',f,*extra],180)
        cross+=passed(f.name,result,manifest['portable'].get(f.stem,1))
    print('C# %d / Python 与跨模块 %d / 合计 %d'%(count,cross,count+cross))
if __name__=='__main__':main()
