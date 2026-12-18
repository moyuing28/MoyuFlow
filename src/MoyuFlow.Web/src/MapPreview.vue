<script setup lang="ts">
import { computed, onMounted, onUnmounted, reactive, ref, watch } from 'vue'
import { Camera, type Point } from './map/Camera'
import { render } from './map/render'
import { ruler, overview } from './map/metrics'
const props = defineProps<{ layers: boolean[] }>()
const canvas = ref<HTMLCanvasElement>()
const view = reactive(new Camera())
const dragging = ref(false)
let drag: {id:number, last:Point} | undefined
let observer: ResizeObserver
let frame = 0
const emit = defineEmits<{ 'toggle-grid': [] }>()
const pointer = ref<Point>()
const world = computed(() => pointer.value && view.toWorld(pointer.value))
const meters = computed(() => ruler(view.scale))
const degrees = computed(() => view.angle*180/Math.PI)
function fit() {
  const el = canvas.value!
  view.center = {x:0,y:0}
  // 全览保留旋转角度，狭小视口也允许低于普通滚轮的缩放下限。
  view.zoom = Math.max(.01,Math.min(3,overview(el.clientWidth,el.clientHeight,view.angle)/view.baseScale))
}
const tools = [
  {name:'全览地图', path:'M3 9V3H9 M15 3H21V9 M21 15V21H15 M9 21H3V15 M8 9H16V15H8Z', run:fit},
  {name:'回到世界原点',path:'M12 2V7 M12 17V22 M2 12H7 M17 12H22 M20 12A8 8 0 1 1 4 12A8 8 0 1 1 20 12 M11 12H13',run:()=>view.center={x:0,y:0}},
  {name:'重置旋转',path:'M3 4V10H9 M3 10A9 9 0 1 1 5 18',run:()=>view.change(view.zoom,0)},
  {name:'切换网格',path:'M3 3H21V21H3Z M9 3V21 M15 3V21 M3 9H21 M3 15H21',run:()=>emit('toggle-grid')}
]

function schedule() {
  if (frame) return
  frame = requestAnimationFrame(() => {
    frame = 0
    render(canvas.value!, view, props.layers)
  })
}
function position(e: MouseEvent) {
  const r = canvas.value!.getBoundingClientRect()
  return {x:e.clientX-r.left-r.width/2,y:e.clientY-r.top-r.height/2}
}
function wheel(e:WheelEvent) {
  // 滚轮事件可能将半像素取整，沿用同一位置的精确指针坐标。
  const at = position(e)
  const last = pointer.value
  const anchor = last && Math.abs(last.x-at.x)<1 && Math.abs(last.y-at.y)<1 ? last : at
  pointer.value = anchor
  const delta = e.deltaY || e.deltaX
  if (!delta || drag) return
  // 部分浏览器在 Shift 按下时将滚轮量转到水平轴。
  const steps = -Math.sign(delta)*Math.min(1,Math.abs(delta)/(e.deltaMode ? 1 : 100))
  if (e.shiftKey) view.change(view.zoom,view.angle+steps*Math.PI/36,anchor)
  else view.change(view.zoom*1.12**steps,view.angle,anchor)
}
function start(e:PointerEvent) {
  if (e.button !== 1 || drag) return
  // 阻止中键启动浏览器自动滚动，只在画布内接管平移。
  e.preventDefault()
  canvas.value!.setPointerCapture(e.pointerId)
  drag = {id:e.pointerId,last:position(e)}
}
function move(e:PointerEvent) {
  pointer.value = position(e)
  if (drag?.id !== e.pointerId) return
  const p = position(e)
  if (!dragging.value && Math.hypot(p.x-drag.last.x,p.y-drag.last.y)<=4) return
  dragging.value = true
  view.pan(drag.last,p)
  drag.last = p
}
function stop() {
  drag = undefined
  dragging.value = false
}
function resize() {
  view.baseScale = 20*Math.min(innerWidth/1520,innerHeight/940)
  schedule()
}
onMounted(() => {
  observer = new ResizeObserver(() => { pointer.value = undefined; schedule() })
  observer.observe(canvas.value!)
  window.addEventListener('resize',resize)
  resize()
})
onUnmounted(() => {
  observer.disconnect()
  window.removeEventListener('resize',resize)
  cancelAnimationFrame(frame)
})
watch([view,props],schedule,{deep:true})
</script>
<template>
  <div class="viewport">
    <canvas ref="canvas" tabindex="0" aria-label="离线地图示意图"
      :style="{cursor:dragging?'grabbing':'crosshair'}"
      @contextmenu.prevent @auxclick.middle.prevent @pointerdown="start" @pointermove="move"
      @pointerleave="pointer=undefined" @lostpointercapture="stop" @pointercancel="stop" @wheel.prevent="wheel"/>
    <small class="caption">静态预览 · 中键拖动平移 · 滚轮缩放 · Shift + 滚轮旋转</small>
    <div class="legend">
      <svg width="80" height="80" viewBox="-40 -40 80 80" aria-label="世界坐标轴">
        <g v-for="(axis,i) in ['X','Y']" :key="axis" :transform="'rotate('+(-degrees-i*90)+')'" :color="i?'#087967':'#be462c'">
          <path d="M0 0H25L20 -3M25 0L20 3" fill="none" stroke="currentColor" stroke-width="2"/>
          <text x="32" y="4" text-anchor="middle" fill="currentColor" :transform="'rotate('+(degrees+i*90)+' 32 0)'">{{axis}}</text>
        </g>
      </svg>
      <span :style="{width:meters*view.scale+'px'}">{{ Number(meters.toPrecision(5)) }} m</span>
    </div>
    <div class="zoom">
      <button title="恢复初始视图" @click="view.center={x:0,y:0};view.change(1,0)">复位</button>
      <button title="重置旋转" @click="view.change(view.zoom,0)">{{ Math.round(degrees) }}°</button>
      <button title="缩小" @click="view.change(view.zoom-.1,view.angle)">−</button>
      <button title="重置缩放" @click="view.change(1,view.angle)">{{ Math.round(view.zoom*100) }}%</button>
      <button title="放大" @click="view.change(view.zoom+.1,view.angle)">＋</button>
    </div>
  </div>
  <div class="map-tools" role="group" aria-label="地图操作">
    <button v-for="tool in tools" :key="tool.name" :aria-label="tool.name"
      :aria-pressed="tool.name==='切换网格'?layers[0]:undefined" @click="tool.run()">
      <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linejoin="round" stroke-linecap="round"><path :d="tool.path"/></svg>
      <span>{{tool.name}}</span>
    </button>
    <output>{{ world ? 'X '+world.x.toFixed(3)+' m　Y '+world.y.toFixed(3)+' m' : 'X —　Y —' }}</output>
    <small>{{ view.scale.toFixed(1) }} px/m</small>
  </div>
</template>
<style scoped>
.viewport { position:absolute; inset:0 0 36px; overflow:hidden; container-type:inline-size }
.caption,.legend { pointer-events:none; user-select:none }
.legend { display:flex; align-items:center; position:absolute; bottom:4px; left:8px; font:600 12px "Segoe UI"; text-shadow:0 0 3px white }
.legend span { background:#ffffffcf; text-align:center; border:2px solid #334765; border-top:0; padding-bottom:2px }
.map-tools { position:absolute; inset:auto 0 0; height:36px; background:white; border-top:1px solid var(--line); display:flex; align-items:center; padding:0 6px; container-type:inline-size }
.map-tools button { display:flex; padding:6px 8px; position:relative }
.map-tools [aria-pressed=true] { background:#e5efff; color:var(--blue) }
.map-tools span { display:none; position:absolute; left:0; bottom:35px; padding:5px 9px; background:#23344e; color:white; white-space:nowrap; border-radius:4px }
.map-tools button:is(:hover,:focus-visible) span { display:block }
output { margin-left:auto; font:13px Consolas,monospace }
small { margin:0 8px }
@container (width < 500px) {
  .map-tools small,.caption { display:none }
  output { font-size:11px }
  .legend { bottom:36px }
}
</style>
