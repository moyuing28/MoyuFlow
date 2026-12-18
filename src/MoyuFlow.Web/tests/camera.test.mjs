import { test } from 'node:test'
import assert from 'node:assert/strict'
import { Camera } from '../src/map/Camera.ts'

function close(a,b) {
  assert.ok(Math.hypot(a.x-b.x,a.y-b.y)<1e-8)
}

test('positive X rotates towards screen top',()=>{
  const v = new Camera()
  close(v.toScreen({x:1,y:2}),{x:20,y:-40})
  v.change(1,Math.PI/2)
  close(v.toScreen({x:1,y:0}),{x:0,y:-20})
})
test('anchor, inverse and pan at arbitrary rotations and zoom limits',()=>{
  const v = new Camera()
  const p = {x:-119,y:72}, q = {x:19,y:-82}
  for(const angle of [0,.62,-1.9,Math.PI,7]) {
    const world = v.toWorld(p)
    v.change(angle+1,angle,p)
    assert.equal(v.zoom,Math.max(.4,Math.min(3,angle+1)))
    close(v.toScreen(world),p)
    close(v.toScreen(v.toWorld(q)),q)
    v.pan(p,q)
    close(v.toScreen(world),q)
  }
})
