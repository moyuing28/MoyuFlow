import { drawingUnitsPerMeter, items, previewCar } from './selection'
import { ruler } from './metrics'
import type { Camera } from './Camera'

// 旧示意图以 20 个绘图单位表示 1 m，向下为正，仅用于离线预览。
export function render(el: HTMLCanvasElement, view: Camera, layers: boolean[], selected:string[]) {
  const w = el.clientWidth, h = el.clientHeight, d = devicePixelRatio
  const width = Math.round(w*d), height = Math.round(h*d)
  if (el.width !== width) el.width = width
  if (el.height !== height) el.height = height
  const c = el.getContext('2d')!
  c.resetTransform()
  c.clearRect(0,0,width,height)
  const origin = view.toScreen({x:0,y:0})
  const k = view.scale/drawingUnitsPerMeter
  c.setTransform(d,0,0,d,d*(w/2+origin.x),d*(h/2+origin.y))
  c.rotate(-view.angle)
  c.scale(k,k)
  const [grid,nodes,roads,car] = layers
  if (grid) {
    // 用视口外接圆覆盖任意旋转角，网格始终对齐世界原点。
    const r = Math.hypot(w,h)/(2*k)
    const x = view.center.x*drawingUnitsPerMeter, y = -view.center.y*drawingUnitsPerMeter
    const minor = ruler(view.scale)*drawingUnitsPerMeter/5
    for (const step of [minor,minor*5]) {
      c.strokeStyle = step === minor ? '#e7edf4' : '#d6e1ee'
      c.lineWidth = 1/k
      c.beginPath()
      for (let i=Math.ceil((x-r)/step)*step;i<=x+r;i+=step) {
        c.moveTo(i,y-r); c.lineTo(i,y+r)
      }
      for (let j=Math.ceil((y-r)/step)*step;j<=y+r;j+=step) {
        c.moveTo(x-r,j); c.lineTo(x+r,j)
      }
      c.stroke()
    }
  }
  function label(text:string,x:number,y:number,offset:number) {
    c.save()
    c.translate(x,y)
    c.rotate(view.angle)
    c.fillText(text,0,-offset)
    c.restore()
  }
  const blue = '#1768ec'
  if (roads) {
    for (const road of items.filter(o=>o.layer===2)) {
      c.beginPath()
      for (const p of road.points) c.lineTo(p.x,p.y)
      c.lineWidth = road.active ? 5 : 3
      c.strokeStyle = road.active ? blue : '#829bb9'
      if (selected.includes(road.id)) {
        c.lineWidth += 5/k
        c.strokeStyle = '#e76516'
      }
      c.stroke()
    }
    c.lineWidth = 3
    c.strokeStyle = '#829bb9'
    for (const [x,y,a] of [[-150,-190,0],[150,-190,0],[380,-100,1],[-380,-100,-1],[150,190,2],[-150,190,2],[-140,90,0],[-70,-40,0],[210,-40,0]]) {
      c.save(); c.translate(x,y); c.rotate(a*Math.PI/2)
      if (y === -40) c.strokeStyle = blue
      c.stroke(new Path2D('M-5 -7 L4 0 L-5 7')); c.restore()
    }
  }
  c.font = '600 17px Segoe UI'
  c.textAlign = 'center'
  if (nodes) {
    for (const node of items.filter(o=>o.layer===1)) {
      const [{x,y}] = node.points
      const on = selected.includes(node.id)
      c.lineWidth = 3+(on?3/k:0)
      c.strokeStyle = on?'#e76516':blue
      c.fillStyle = on?'#ffedd5':'white'
      c.beginPath(); c.arc(x,y,9,0,Math.PI*2); c.fill(); c.stroke()
      c.fillStyle = '#20324a'; label(node.id,x,y,19)
    }
  }
  if (car) {
    const [a,b] = previewCar.points
    const w = b.x-a.x, h = b.y-a.y
    c.fillStyle = '#182d48'; label(previewCar.id,a.x+w/2,a.y+h/2,27+36*Math.abs(Math.sin(view.angle)))
    c.fillStyle = '#ffcf26'; c.strokeStyle = '#926509'; c.lineWidth = 2
    c.fillRect(a.x,a.y,w,h); c.strokeRect(a.x,a.y,w,h)
    if (selected.includes(previewCar.id)) {
      c.strokeStyle='#e76516'; c.lineWidth=3/k
      c.strokeRect(a.x,a.y,w,h)
      c.lineWidth=2
    }
    c.beginPath(); c.arc(previewCar.reference.x,previewCar.reference.y,8,0,Math.PI*2)
    c.fillStyle = '#112e60'; c.strokeStyle = 'white'; c.fill(); c.stroke()
  }
}
