import { ruler } from './metrics'
import type { Camera } from './Camera'

// 旧示意图以 20 个绘图单位表示 1 m，向下为正，仅用于离线预览。
export function render(el: HTMLCanvasElement, view: Camera, layers: boolean[]) {
  const w = el.clientWidth, h = el.clientHeight, d = devicePixelRatio
  const width = Math.round(w*d), height = Math.round(h*d)
  if (el.width !== width) el.width = width
  if (el.height !== height) el.height = height
  const c = el.getContext('2d')!
  c.resetTransform()
  c.clearRect(0,0,width,height)
  const origin = view.toScreen({x:0,y:0})
  const k = view.scale/20
  c.setTransform(d,0,0,d,d*(w/2+origin.x),d*(h/2+origin.y))
  c.rotate(-view.angle)
  c.scale(k,k)
  const [grid,nodes,roads,car] = layers
  if (grid) {
    // 用视口外接圆覆盖任意旋转角，网格始终对齐世界原点。
    const r = Math.hypot(w,h)/(2*k)
    const x = view.center.x*20, y = -view.center.y*20
    const minor = ruler(view.scale)*20/5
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
    c.lineWidth = 3
    c.strokeStyle = '#829bb9'
    c.beginPath()
    c.roundRect(-380,-190,760,380,62)
    c.stroke()
    c.stroke(new Path2D('M-380 0 C-330 0 -340 90 -280 90 H280 C340 90 330 0 380 0'))
    c.lineWidth = 5
    c.strokeStyle = blue
    c.stroke(new Path2D('M-380 0 C-330 0 -340 -40 -280 -40 H280'))
    c.strokeStyle = '#829bb9'
    c.lineWidth = 3
    c.stroke(new Path2D('M280 -40 C340 -40 330 0 380 0'))
    for (const [x,y,a] of [[-150,-190,0],[150,-190,0],[380,-100,1],[-380,-100,-1],[150,190,2],[-150,190,2],[-140,90,0],[-70,-40,0],[210,-40,0]]) {
      c.save(); c.translate(x,y); c.rotate(a*Math.PI/2)
      if (y === -40) c.strokeStyle = blue
      c.stroke(new Path2D('M-5 -7 L4 0 L-5 7')); c.restore()
    }
  }
  c.font = '600 17px Segoe UI'
  c.textAlign = 'center'
  if (nodes) {
    for (const [i,x] of [-280,0,280].entries()) {
      for (const [id,y] of [['A',-190],['B',i===1 ? 90 : -40]] as const) {
        c.lineWidth = 3; c.strokeStyle = blue; c.fillStyle = 'white'
        c.beginPath(); c.arc(x,y,9,0,Math.PI*2); c.fill(); c.stroke()
        c.fillStyle = '#20324a'; label(id+'0'+(i+1),x,y,19)
      }
    }
  }
  if (car) {
    c.fillStyle = '#182d48'; label('AGV-01',80,-40,27+36*Math.abs(Math.sin(view.angle)))
    c.fillStyle = '#ffcf26'; c.strokeStyle = '#926509'; c.lineWidth = 2
    c.fillRect(38,-55,84,30); c.strokeRect(38,-55,84,30)
    c.beginPath(); c.arc(106,-40,8,0,Math.PI*2)
    c.fillStyle = '#112e60'; c.strokeStyle = 'white'; c.fill(); c.stroke()
  }
}
