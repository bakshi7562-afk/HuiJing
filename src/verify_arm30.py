"""Synthetic sleeve and instance-boundary checks, no model required."""
from pathlib import Path
import runpy
import numpy as np
from PIL import Image
lib=runpy.run_path(str(Path(__file__).with_name('selective29.py')))
link=lib['link_arms']
def check(value,name):
    assert value,name
    print('PASS',name)
body=np.zeros((200,300),bool)
body[80:121,40:150]=True
hand=np.zeros_like(body)
hand[80:120,160:200]=True
guard=np.zeros_like(body)
rect=[(160,80,200,120)]
xy=np.zeros((17,2))
xy[7]=[60,100]
xy[9]=[150,100]
prob=np.ones(17)
def trial():
    return link(body,rect,hand,guard,(xy,prob))
result,n=trial()
check(n==1 and result[100,150:160].all() and not result[hand].any(),'short wrist reaches cuff')
check(not (result^body)[:,:120].any(),'no proximal arm expansion')
guard[:,155]=True
result,n=trial()
check(n==0 and np.array_equal(result,body),'stop between wrist and locked hand')
guard[:]=False
prob[7]=np.nan
check(trial()[1]==0,'reject invalid pose confidence')
prob[7]=1
xy[9]=[160,100]
hand[80:108,:]=False
hand[:,160:180]=False
check(trial()[1]==0,'reject empty corner of detector box')
hand[80:120,160:200]=True
hand[80:98,176:180]=False
body[80:121,150:156]=True
result,n=link(body,rect,hand,guard)
check(result[100,156:160].all() and not result[80:98,176:180].any(),'close seam without filling finger gap')
guard[:,158]=True
result,n=link(body,rect,hand,guard)
check(np.array_equal(result,body),'narrow prop stops local closing')
subject=np.zeros_like(body)
subject[20:180,60:180]=True
peer=np.zeros_like(body)
peer[20:180,181:220]=True
im=Image.new('RGB',(300,200),'gray')
selection,veto,count=lib['fuse'](im,subject,[[subject,peer]],[])
check(count==2 and veto[peer].all() and not selection[peer].any(),'peer detected on alternate scale')
rows=[[173,38,213,78,.99,0],[80,45,120,85,.79,0],[90,110,130,150,.76,0]]
hands=lib['distinct_hands'](rows,subject)
check(len(hands)==2 and all(r<180 for _,_,r,_ in hands),'prefer hands supported by subject')
