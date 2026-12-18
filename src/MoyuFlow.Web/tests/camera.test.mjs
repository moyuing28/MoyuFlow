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

import { ruler, overview } from '../src/map/metrics.ts'
test('ruler stays readable at different scales',()=>{
  for (const scale of [2,8,20,24,48,90,180,400]) {
    const pixels = ruler(scale)*scale
    assert.ok(pixels>=48 && pixels<=120)
  }
  assert.equal(ruler(20),5)
})
test('overview fits rotated bounds',()=>{
  for (const a of [0,.5,-1,Math.PI/2]) {
    const scale = overview(640,300,a)
    for (const x of [-21,21]) for (const y of [-12,12]) {
      assert.ok(Math.abs(x*Math.cos(a)-y*Math.sin(a))*scale<=320.001)
      assert.ok(Math.abs(y*Math.cos(a)+x*Math.sin(a))*scale<=150.001)
    }
  }
})
