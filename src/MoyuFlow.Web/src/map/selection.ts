import type { Camera, Point } from './Camera'

// 仅供静态预览。沿用绘图坐标，20 单位/m，Y 向下。道路采样点同时用于绘制与选择。
export type Item = {
  id:string
  kind:'站点'|'AGV'|'直线'|'圆弧'|'曲线'
  layer:number
  points:Point[]
  fields:Record<string,string>
  active?:boolean
}
export const items:Item[] = []
const world = (p:Point) => ({x:p.x/20,y:-p.y/20})
const xy = (p:Point) => ({X:world(p).x+' m',Y:world(p).y+' m'})
const coords = (p:Point) => world(p).x+', '+world(p).y+' m'
function road(id:string,kind:Item['kind'],points:Point[],fields={},active=false) {
  items.push({id,kind,points,layer:2,active,fields:{
    '端点 1':coords(points[0]),'端点 2':coords(points.at(-1)!),...fields
  }})
}
for (const [i,[x,y,u,v]] of [
  [-318,-190,318,-190],[380,-128,380,128],[318,190,-318,190],
  [-380,128,-380,-128],[-280,90,280,90],[-280,-40,280,-40]
].entries()) {
  road('L0'+(i+1),'直线',[{x,y},{x:u,y:v}],{长度:Math.hypot(u-x,v-y)/20+' m'},i===5)
}
for (const [i,[x,y]] of [[318,-128],[318,128],[-318,128],[-318,-128]].entries()) {
  const points = Array.from({length:33},(_,j)=>{
    const a = (i-1+j/32)*Math.PI/2
    return {x:x+62*Math.cos(a),y:y+62*Math.sin(a)}
  })
  road('R0'+(i+1),'圆弧',points,{圆心:coords({x,y}),半径:'3.1 m',圆心角:'90°'})
}
// 内侧过渡段沿用原三次贝塞尔控制点，不作为定半径圆弧。
for (const [i,[side,h]] of [[-1,90],[1,90],[-1,-40],[1,-40]].entries()) {
  const points = Array.from({length:49},(_,j)=>{
    const t=j/48, s=1-t
    return {x:side*(380*s**3+990*s*s*t+1020*s*t*t+280*t**3),y:h*(3*s*t*t+t**3)}
  })
  road('C0'+(i+1),'曲线',points,{类型:'三次贝塞尔'},i===2)
}
for (const [i,x] of [-280,0,280].entries()) {
  for (const [prefix,y] of [['A',-190],['B',i===1?90:-40]] as const) {
    items.push({id:prefix+'0'+(i+1),kind:'站点',layer:1,points:[{x,y}],fields:xy({x,y})})
  }
}
items.push({id:'AGV-01',kind:'AGV',layer:3,points:[{x:38,y:-55},{x:122,y:-25}],
  fields:{...xy({x:106,y:-40}),航向:'0°',参考点:'前轴中心',转向轴:'后轴',状态:'未接入车辆'}})

function distance(p:Point,a:Point,b:Point) {
  const x=b.x-a.x,y=b.y-a.y
  const t=Math.max(0,Math.min(1,((p.x-a.x)*x+(p.y-a.y)*y)/(x*x+y*y)))
  return Math.hypot(p.x-a.x-t*x,p.y-a.y-t*y)
}
export function hit(view:Camera,layers:boolean[],screen:Point) {
  const w=view.toWorld(screen), p={x:w.x*20,y:-w.y*20}
  // 逆绘制顺序保证车和站点优先。道路额外容差固定为 5 CSS px。
  return [...items].reverse().find(o=>{
    if (!layers[o.layer]) return false
    const [a,b]=o.points
    if (o.kind==='AGV') return p.x>=a.x && p.x<=b.x && p.y>=a.y && p.y<=b.y
    if (o.kind==='站点') return Math.hypot(p.x-a.x,p.y-a.y)<=Math.max(10.5,120/view.scale)
    return o.points.some((q,i)=>i>0 && distance(p,o.points[i-1],q)<=(o.active?2.5:1.5)+100/view.scale)
  })
}

export function enclosed(view:Camera,layers:boolean[],from:Point,to:Point) {
  // 旋转后世界坐标轴与框边不平行，投影到屏幕判断完整包含，车辆需检查四角。
  return items.filter(o=>{
    if (!layers[o.layer]) return false
    const [a,b]=o.points
    const points=o.kind==='AGV'?[a,b,{x:a.x,y:b.y},{x:b.x,y:a.y}]:o.points
    const r=o.kind==='站点'?9*view.scale/20:0
    return points.every(q=>{
      const p=view.toScreen(world(q))
      return p.x-r>=Math.min(from.x,to.x) && p.x+r<=Math.max(from.x,to.x)
        && p.y-r>=Math.min(from.y,to.y) && p.y+r<=Math.max(from.y,to.y)
    })
  })
}
