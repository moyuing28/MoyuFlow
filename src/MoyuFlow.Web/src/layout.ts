import { reactive, ref, watch, onMounted, onUnmounted } from 'vue'

const defaults = { left: 260, right: 280, bottom: 174 }
type Side = keyof typeof defaults
const sides = Object.keys(defaults) as Side[]
const key = 'moyuflow.layout.v1'

export function useLayout() {
  const size = reactive({ ...defaults })
  const hidden = reactive({ left: false, right: false, bottom: false })
  const focus = ref(false)
  try {
    const saved = JSON.parse(localStorage.getItem(key) || '{}')
    for (const s of sides) {
      if (Number.isFinite(saved.size?.[s])) size[s] = saved.size[s]
      hidden[s] = saved.hidden?.[s] === true
    }
  } catch { /* 存储不可用时保留默认布局 */ }
  watch([size, hidden], () => {
    try { localStorage.setItem(key, JSON.stringify({ size, hidden })) } catch { /* 仅本次有效 */ }
  })
  const closed = (s: Side) => focus.value || hidden[s]
  function toggle(s: Side) {
    if (focus.value) {
      focus.value = false
      for (const other of sides) hidden[other] = other !== s
    } else hidden[s] = !hidden[s]
  }
  function reset() {
    focus.value = false
    Object.assign(size, defaults)
    for (const s of sides) hidden[s] = false
  }
  function concentrate() {
    if (sides.every(s => hidden[s])) {
      for (const s of sides) hidden[s] = false
    } else focus.value = !focus.value
  }
  function shortcut(e: KeyboardEvent) {
    // 控件获得焦点后保留 Tab 键的原生导航行为。
    if (e.key !== 'Tab' || e.repeat || e.shiftKey || e.altKey || e.metaKey || e.ctrlKey ||
        (e.target !== document.body && !(e.target instanceof HTMLCanvasElement))) return
    e.preventDefault()
    concentrate()
  }
  onMounted(() => window.addEventListener('keydown', shortcut))
  onUnmounted(() => window.removeEventListener('keydown', shortcut))

  function drag(e: PointerEvent, s: Side) {
    if (e.button !== 0) return
    const bar = e.currentTarget as HTMLElement
    const area = bar.parentElement!.getBoundingClientRect()
    bar.setPointerCapture(e.pointerId)
    bar.onpointermove = p => {
      const value = s === 'bottom' ? area.bottom - p.clientY :
        s === 'left' ? p.clientX - area.left : area.right - p.clientX
      const vertical = s === 'bottom'
      size[s] = Math.round(Math.max(vertical ? 100 : 200,
        Math.min(value, vertical ? area.height * .55 : area.width * .32)))
    }
    bar.onlostpointercapture = () => { bar.onpointermove = null }
  }
  return { size, closed, toggle, drag, reset, concentrate }
}
