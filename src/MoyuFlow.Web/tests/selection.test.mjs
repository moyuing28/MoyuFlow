import test from 'node:test'
import assert from 'node:assert/strict'
import { Camera } from '../src/map/Camera.ts'
import { hit, enclosed } from '../src/map/selection.ts'

const layers = [true,true,true,true]
test('平移缩放旋转后按绘制顺序点选，跳过隐藏图层',()=>{
  const view = new Camera()
  view.center={x:2,y:-3}
  view.change(2,0.73)
  const pick=(x,y,visible=layers)=>hit(view,visible,view.toScreen({x,y}))?.id
  assert.equal(pick(0,9.5),'A02')
  assert.equal(pick(0,9.5,[true,false,true,true]),'L01')
  assert.equal(pick(5.3,2),'AGV-01')
  assert.equal(pick(5.3,2,[true,true,true,false]),'L06')
  const offset=3.1/Math.sqrt(2)
  assert.equal(pick(15.9+offset,6.4+offset),'R01')
  assert.equal(pick(15.9,6.4),undefined)
  assert.equal(pick(0,0),undefined)
})
test('反向框选完整站点，排除穿过选框的长道路',()=>{
  const view=new Camera()
  assert.deepEqual(enclosed(view,layers,{x:300,y:-170},{x:-300,y:-210}).map(o=>o.id),['A01','A02','A03'])
})
test('旋转后仅包含车辆对角两点不够，四角都在框内才选中',()=>{
  const view=new Camera()
  view.angle=Math.PI/4
  const p=view.toScreen({x:4,y:2})
  const box=r=>enclosed(view,layers,{x:p.x-r,y:p.y-45},{x:p.x+r,y:p.y+45})
  assert.equal(box(25).length,0)
  assert.deepEqual(box(45).map(o=>o.id),['AGV-01'])
})
