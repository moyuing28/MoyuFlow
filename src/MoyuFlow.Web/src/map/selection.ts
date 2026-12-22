import type { Camera, Point } from './Camera'
import type { MapUnits } from './coordinates'

// 仅供静态预览。沿用绘图坐标，20 单位/m，Y 向下。道路采样点同时用于绘制与选择。
export const drawingUnitsPerMeter = 20
export type Item = {
  id:string
  layer:number
  points:Point[]
  active?:boolean
} & (
  | { kind:'站点'|'直线'|'曲线' }
  | { kind:'圆弧'; center:Point }
  | { kind:'AGV'; reference:Point; headingRadians:number }
)
export const items:Item[] = []
const world = (p:Point) => ({x:p.x/drawingUnitsPerMeter,y:-p.y/drawingUnitsPerMeter})

// 保留原始几何，读取属性时再按工程约定格式化，切换预设不会改写对象。
export function itemFields(item:Item, units:MapUnits):Record<string,string> {
  if (item.kind==='站点' || item.kind==='AGV') {
    const p = world(item.kind==='AGV' ? item.reference : item.points[0])
    const xy = { X:units.formatLength(p.x), Y:units.formatLength(p.y) }
    return item.kind==='AGV' ? {
      ...xy, 航向:units.formatHeading(item.headingRadians), 参考点:'前轴中心', 转向轴:'后轴', 状态:'未接入车辆'
    } : xy
  }
  const coords = (p:Point) => units.lengthText(p.x)+', '+units.formatLength(p.y)
  const a = world(item.points[0]), b = world(item.points.at(-1)!)
  const ends = { '端点 1':coords(a), '端点 2':coords(b) }
  if (item.kind==='直线') {
    const dx = b.x-a.x, dy = b.y-a.y
    return { ...ends, 长度:units.formatLength(Math.hypot(dx,dy)), '角度 1→2':units.formatHeading(Math.atan2(dy,dx)) }
  }
  if (item.kind==='圆弧') {
    const c = world(item.center)
    // 圆心角是两条半径的夹角，改变航向零点不会改变它。
    return { ...ends, 圆心:coords(c), 半径:units.formatLength(Math.hypot(a.x-c.x,a.y-c.y)), 圆心角:'90°' }
  }
  return { ...ends, 类型:'三次贝塞尔' }
}
for (const [i,[x,y,u,v]] of [
  [-318,-190,318,-190],[380,-128,380,128],[318,190,-318,190],
  [-380,128,-380,-128],[-280,90,280,90],[-280,-40,280,-40]
].entries()) {
  items.push({id:'L0'+(i+1),kind:'直线',layer:2,points:[{x,y},{x:u,y:v}],active:i===5})
}
for (const [i,[x,y]] of [[318,-128],[318,128],[-318,128],[-318,-128]].entries()) {
  const points = Array.from({length:33},(_,j)=>{
    const a = (i-1+j/32)*Math.PI/2
    return {x:x+62*Math.cos(a),y:y+62*Math.sin(a)}
  })
  items.push({id:'R0'+(i+1),kind:'圆弧',layer:2,points,center:{x,y}})
}
// 内侧过渡段沿用原三次贝塞尔控制点，不作为定半径圆弧。
for (const [i,[side,h]] of [[-1,90],[1,90],[-1,-40],[1,-40]].entries()) {
  const points = Array.from({length:49},(_,j)=>{
    const t=j/48, s=1-t
    return {x:side*(380*s**3+990*s*s*t+1020*s*t*t+280*t**3),y:h*(3*s*t*t+t**3)}
  })
  items.push({id:'C0'+(i+1),kind:'曲线',layer:2,points,active:i===2})
}
for (const [i,x] of [-280,0,280].entries()) {
  for (const [prefix,y] of [['A',-190],['B',i===1?90:-40]] as const) {
    items.push({id:prefix+'0'+(i+1),kind:'站点',layer:1,points:[{x,y}]})
  }
}
export const previewCar = {id:'AGV-01',kind:'AGV',layer:3,points:[{x:38,y:-55},{x:122,y:-25}],
  reference:{x:106,y:-40},headingRadians:0} satisfies Item
items.push(previewCar)

function distance(p:Point,a:Point,b:Point) {
  const x=b.x-a.x,y=b.y-a.y
  const t=Math.max(0,Math.min(1,((p.x-a.x)*x+(p.y-a.y)*y)/(x*x+y*y)))
  return Math.hypot(p.x-a.x-t*x,p.y-a.y-t*y)
}
export function hit(view:Camera,layers:boolean[],screen:Point) {
  const w=view.toWorld(screen), p={x:w.x*drawingUnitsPerMeter,y:-w.y*drawingUnitsPerMeter}
  // 逆绘制顺序保证车和站点优先。道路额外容差固定为 5 CSS px。
  return [...items].reverse().find(o=>{
    if (!layers[o.layer]) return false
    const [a,b]=o.points
    if (o.kind==='AGV') return p.x>=a.x && p.x<=b.x && p.y>=a.y && p.y<=b.y
    if (o.kind==='站点') return Math.hypot(p.x-a.x,p.y-a.y)<=Math.max(10.5,6*drawingUnitsPerMeter/view.scale)
    return o.points.some((q,i)=>i>0 && distance(p,o.points[i-1],q)<=(o.active?2.5:1.5)+5*drawingUnitsPerMeter/view.scale)
  })
}

export function enclosed(view:Camera,layers:boolean[],from:Point,to:Point) {
  // 旋转后世界坐标轴与框边不平行，投影到屏幕判断完整包含，车辆需检查四角。
  return items.filter(o=>{
    if (!layers[o.layer]) return false
    const [a,b]=o.points
    const points=o.kind==='AGV'?[a,b,{x:a.x,y:b.y},{x:b.x,y:a.y}]:o.points
    const r=o.kind==='站点'?9*view.scale/drawingUnitsPerMeter:0
    return points.every(q=>{
      const p=view.toScreen(world(q))
      return p.x-r>=Math.min(from.x,to.x) && p.x+r<=Math.max(from.x,to.x)
        && p.y-r>=Math.min(from.y,to.y) && p.y+r<=Math.max(from.y,to.y)
    })
  })
}
