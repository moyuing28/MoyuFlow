<script setup lang="ts">
import { onMounted, onUnmounted, reactive, ref, watch } from 'vue'
import { Camera, type Point } from './map/Camera'
import { render } from './map/render'
const props = defineProps<{ layers: boolean[] }>()
const canvas = ref<HTMLCanvasElement>()
const view = reactive(new Camera())
const dragging = ref(false)
let drag: {id:number, last:Point} | undefined
let observer: ResizeObserver
let frame = 0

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
  const delta = e.deltaY || e.deltaX
  if (!delta || drag) return
  // 部分浏览器在 Shift 按下时将滚轮量转到水平轴。
  const steps = -Math.sign(delta)*Math.min(1,Math.abs(delta)/(e.deltaMode ? 1 : 100))
  if (e.shiftKey) view.change(view.zoom,view.angle+steps*Math.PI/36,position(e))
  else view.change(view.zoom*1.12**steps,view.angle,position(e))
}
function start(e:PointerEvent) {
  if (e.button !== 1 || drag) return
  // 阻止中键启动浏览器自动滚动，只在画布内接管平移。
  e.preventDefault()
  canvas.value!.setPointerCapture(e.pointerId)
  drag = {id:e.pointerId,last:position(e)}
}
function move(e:PointerEvent) {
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
  observer = new ResizeObserver(schedule)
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
  <canvas ref="canvas" tabindex="0" aria-label="离线地图示意图"
    :style="{cursor:dragging?'grabbing':'crosshair'}"
    @contextmenu.prevent @auxclick.middle.prevent @pointerdown="start" @pointermove="move"
    @lostpointercapture="stop" @pointercancel="stop" @wheel.prevent="wheel"/>
  <small class="caption">静态预览 · 中键拖动平移 · 滚轮缩放 · Shift + 滚轮旋转</small>
  <div class="zoom">
    <button title="恢复初始视图" @click="view.center={x:0,y:0};view.change(1,0)">复位</button>
    <button title="重置旋转" @click="view.change(view.zoom,0)">{{ Math.round(view.angle*180/Math.PI) }}°</button>
    <button title="缩小" @click="view.change(view.zoom-.1,view.angle)">−</button>
    <button title="重置缩放" @click="view.change(1,view.angle)">{{ Math.round(view.zoom*100) }}%</button>
    <button title="放大" @click="view.change(view.zoom+.1,view.angle)">＋</button>
  </div>
</template>
<style scoped>
.caption { pointer-events:none; user-select:none }
</style>
