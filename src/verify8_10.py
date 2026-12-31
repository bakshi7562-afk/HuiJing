import runpy
j=runpy.run_path('judge10.py')
parse=j['parse']
rank=j['ranking']
def check(title,val):
 assert val,title
 print('PASS',title)
raw='\n'.join('%d|8|理由'%i for i in range(1,7))
check('full',rank([dict(rows=parse(raw,True,True))],True,True)[0]['score']==80)
check('no ref', [v[0] for v in parse(raw,False,True)]==[8,None,None,8,None,8])
check('no role',parse(raw,True,False)[0][0]==None)
check('bad score',parse('1|88|bad',True,True)[0][0]==None)
check('missing',rank([dict(rows=parse('',True,True))],True,True)[0]['score']==None)
check('order',rank([dict(rows=parse('',True,True)),dict(rows=parse(raw,True,True))],True,True)[0]['score']==80)
check('allow zero',parse('1|0|bad',True,True)[0][0]==0)
check('invalid file',rank([dict(error='failed')],True,True)[0]['error']=='failed')
