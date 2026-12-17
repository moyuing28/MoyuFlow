<script setup lang="ts">
import { onMounted, onUnmounted, ref, watch } from 'vue'
const props = defineProps<{ layers: boolean[], zoom: number }>()
const canvas = ref<HTMLCanvasElement>()
let observer: ResizeObserver

// 静态示意图，坐标仅用于排版。折叠面板时保持中心和比例，增加可见范围。
function draw() {
  const el = canvas.value!
  const w = el.clientWidth, h = el.clientHeight, d = devicePixelRatio
  el.width = Math.round(w*d)
  el.height = Math.round(h*d)
  const c = el.getContext('2d')!
  const k = props.zoom * Math.min(innerWidth / 1520, innerHeight / 940)
  c.setTransform(d*k,0,0,d*k,w*d/2,h*d/2)
  const [grid, nodes, roads, car] = props.layers
  if (grid) {
    for (const step of [20,100]) {
      c.strokeStyle = step === 20 ? '#e7edf4' : '#d6e1ee'
      c.lineWidth = 1/k
      const x = w/k/2, y = h/k/2
      c.beginPath()
      for (let i = Math.ceil(-x/step)*step; i<x; i+=step) { c.moveTo(i,-y); c.lineTo(i,y) }
      for (let j = Math.ceil(-y/step)*step; j<y; j+=step) { c.moveTo(-x,j); c.lineTo(x,j) }
      c.stroke()
    }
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
        c.fillStyle = '#20324a'; c.fillText(id+'0'+(i+1),x,y-19)
      }
    }
  }
  if (car) {
    c.fillStyle = '#182d48'; c.fillText('AGV-01',80,-67)
    c.fillStyle = '#ffcf26'; c.strokeStyle = '#926509'; c.lineWidth = 2
    c.fillRect(38,-55,84,30); c.strokeRect(38,-55,84,30)
    c.beginPath(); c.arc(106,-40,8,0,Math.PI*2)
    c.fillStyle = '#112e60'; c.strokeStyle = 'white'; c.fill(); c.stroke()
  }
}
onMounted(() => {
  observer = new ResizeObserver(draw)
  observer.observe(canvas.value!)
  window.addEventListener('resize', draw)
})
onUnmounted(() => { observer.disconnect(); window.removeEventListener('resize', draw) })
watch(props,draw,{deep:true})
</script>
<template><canvas ref="canvas" tabindex="0" aria-label="离线地图示意图" /></template>
