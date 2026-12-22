import test from 'node:test'
import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import { MapUnits, cadUnits, agvUnits } from '../src/map/coordinates.ts'
import { Camera } from '../src/map/Camera.ts'
import { hit, itemFields, items } from '../src/map/selection.ts'

const samples = JSON.parse(readFileSync(new URL('../../../tests/geometry-cases.json', import.meta.url), 'utf8'))
const mm = new MapUnits({ length: 'mm' })
const signed = new MapUnits({ range: 'signed' })
const near = (actual, expected) => assert.ok(Math.abs(actual - expected) < 1e-10, actual+' ≠ '+expected)

test('与后端共用 CAD、AGV 的四个正方向和斜向样例', () => {
  for (const { cad, agv, radians, dx, dy } of samples.headings) {
    near(cadUnits.toHeadingRadians(cad), radians)
    near(agvUnits.toHeadingRadians(agv), radians)
    near(cadUnits.fromHeadingRadians(radians), cad)
    near(agvUnits.fromHeadingRadians(radians), agv)
    near(Math.cos(radians), dx)
    near(Math.sin(radians), dy)
  }
})

test('四种零度方向、顺逆时针及两种范围跨圈往返', () => {
  for (const [zero, origin] of [['+X',0], ['+Y',90], ['-X',180], ['-Y',-90]]) {
    for (const clockwise of [true, false]) {
      for (const range of ['unsigned', 'signed']) {
        const units = new MapUnits({ zero, clockwise, range })
        for (const degrees of [-720.5,-360,-180,-0.01,0,0.01,179.99,180,270,360,721.2]) {
          const radians = units.toHeadingRadians(degrees)
          const expected = (origin + (clockwise ? -degrees : degrees)) * Math.PI / 180
          near(Math.cos(radians), Math.cos(expected))
          near(Math.sin(radians), Math.sin(expected))
          assert.ok(radians > -Math.PI && radians <= Math.PI)
          const display = units.fromHeadingRadians(radians)
          assert.ok(range==='signed' ? display > -180 && display <= 180 : display >= 0 && display < 360)
          near(units.toHeadingRadians(display), radians)
        }
      }
    }
  }
  assert.equal(signed.fromHeadingRadians(-Math.PI), 180)
  assert.equal(signed.formatHeading(-Math.PI + 1e-8), '180°')
  assert.equal(cadUnits.formatHeading(-1e-8), '0°')
  assert.equal(signed.formatHeading(-Math.PI / 2), '-90°')
})

test('米与毫米可逆，舍入仅用于显示，拒绝非有限数和溢出', () => {
  for (const { meters, millimeters } of samples.lengths) {
    near(mm.toMeters(millimeters), meters)
    near(mm.fromMeters(meters), millimeters)
    near(cadUnits.toMeters(meters), meters)
    near(cadUnits.fromMeters(meters), meters)
  }
  assert.equal(mm.formatLength(0.65), '650 mm')
  assert.equal(cadUnits.formatLength(-1e-8, true), '0.000 m')
  for (const bad of [NaN, Infinity, -Infinity]) {
    assert.throws(() => cadUnits.toHeadingRadians(bad), RangeError)
    assert.throws(() => agvUnits.fromHeadingRadians(bad), RangeError)
    assert.throws(() => mm.toMeters(bad), RangeError)
  }
  assert.throws(() => mm.fromMeters(Number.MAX_VALUE), RangeError)
  for (const invalid of [{ length:'cm' }, { zero:'X' }, { clockwise:'false' }, { range:'other' }]) {
    assert.throws(() => new MapUnits(invalid), RangeError)
  }
})

test('同一对象切换工程预设只改变读数，圆心角独立于零度方向', () => {
  const original = structuredClone(items)
  const fields = (id, units) => itemFields(items.find(o => o.id===id), units)
  assert.equal(fields('L04',cadUnits)['角度 1→2'], '90°')
  assert.equal(fields('L04',agvUnits)['角度 1→2'], '0°')
  assert.equal(fields('L04',mm).长度, '12800 mm')
  assert.equal(fields('L04',mm)['端点 1'], '-19000, -6400 mm')
  assert.equal(fields('R01',agvUnits).圆心角, '90°')
  assert.equal(fields('R01',mm).半径, '3100 mm')
  assert.equal(fields('AGV-01',agvUnits).航向, '270°')
  assert.equal(fields('AGV-01',cadUnits).航向, '0°')
  assert.equal(fields('AGV-01',cadUnits).X, '5.3 m')
  assert.equal(fields('A02',mm).Y, '9500 mm')
  assert.deepEqual(items, original)
})

test('视图平移、缩放和旋转不改变世界终点、车辆航向或点选结果', () => {
  const camera = new Camera()
  camera.center = {x:2, y:-1}
  const layers = [true,true,true,true]
  for (const angle of [0,0.63,-Math.PI/2,Math.PI]) {
    camera.change(1.5,angle,{x:23,y:45})
    for (const [units,x,y] of [[cadUnits,15,20], [agvUnits,10,25]]) {
      const start = camera.toWorld(camera.toScreen({x:10,y:20}))
      const heading = units.toHeadingRadians(0)
      near(start.x + 5*Math.cos(heading), x)
      near(start.y + 5*Math.sin(heading), y)
    }
    const car = hit(camera,layers,camera.toScreen({x:5.3,y:2}))
    assert.equal(car.id, 'AGV-01')
    assert.equal(itemFields(car,cadUnits).航向, '0°')
    const road = hit(camera,layers,camera.toScreen({x:-19,y:3}))
    assert.equal(road.id, 'L04')
    assert.equal(itemFields(road,cadUnits)['角度 1→2'], '90°')
  }
})
