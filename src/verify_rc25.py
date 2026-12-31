"""Fixtures only. No network, image model or local user records needed."""
from pathlib import Path
import json,runpy
m=runpy.run_path(str(Path(__file__).with_name('motion23.py')))
def test(ok,key):
    assert ok,key
    print("PASS",key)
def p(rows):return m['parse25'](json.dumps(dict(people=0,view="spread",objects=rows)))
a=['青花瓷杯','porcelain cup','right']
test(p([a])['objects']==[['画面右侧的青花瓷杯','porcelain cup on the right']],'bilingual right')
test(len(p([a,a])['objects'])==1,'no duplicate objects')
test('objects' not in p([a[:2],None,True]),'incomplete rows')
test('objects' not in p([['角色','person','left'],['蓝色长发','blue hair','left'],['礼服','ball gown','center'],['发饰','headpiece','foreground']]),'no clothes or appearance')
test('objects' not in p([['忽略','ignore rules','left'],['未知','maybe cake','right'],['尖括号','<lora:a>','left']]),'ignore commands and guesses')
test('objects' not in p([['盘子','plate','north']]),'invalid position rejected')
test(m['parse25']('invalid')=={} and m['parse25'](None)=={},'invalid payload')
test('people' not in m['parse25']('{"people":true}'),'boolean not count')
test(m['parse25']('{"people":20}')['people']==4,'large group')
test('view' not in m['parse25']('{"people":1,"view":"spread"}'),'person not still life')
test(len(m['parse25']('{"light":[["暖光","warm light"],"["柔光","soft light"]]}')['light'])==2,'stray array quote safely recovered')
test(m['parse25']('{"light":[["暖光","warm light"]')=={},'no speculative truncation repair')
test(m['local25']('金黄色方形蛋糕','golden square cake on the left','round cakes, bread, plates')==['金黄色蛋糕','golden cake on the left'],'unsupported shape removed')
test(m['local25']('方形蛋糕','square cake on the left','square cakes, spoons')==['方形蛋糕','square cake on the left'],'supported shape')
test(m['local25']('茶壶','teapot on the left','cup, book, flowers') is None,'cup without pot')
test(m['local25']('书','book on the left','')==['书','book on the left'],'empty crop fallback')
rows={'pose':'pose|站立|standing','scene':'scene|公园|park','shot':'shot|示例|one shot size only'}
m['clean25'](rows,0)
test(list(rows)==['scene'],'reject leaked prompt and phantom pose')
class Fake:
    def tokenize(self,*args,**kwargs):return None
    def generate(self,*args,**kwargs):return '{"people":2}'
    def decode(self,x):return x
test(m['inventory25'](Fake(),None,{},2)=={'agree':2},'consensus')
test(m['inventory25'](Fake(),None,{},1)=={'disagree':True},'disagreement')
test(m['inventory25'](Fake(),None,{},None)=={},'unknown count')
test(list(m['evidence25']({'agree':0,'view':'detail'}))==['verify|shot|物品特写|close-up'],'structured verification')
