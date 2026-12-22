<script setup lang="ts">
import { onMounted, ref } from 'vue'

const checking = ref(false)
const reachable = ref(false)
const message = ref('')
const checkedAt = ref('—')

async function check() {
  checking.value = true
  reachable.value = false
  try {
    const res = await fetch('/api/health', { cache: 'no-store', signal: AbortSignal.timeout(4000) })
    if (!res.ok) throw new Error()
    const data = await res.json()
    if (data.service !== 'MoyuFlow' || typeof data.mode !== 'string') throw new Error()
    reachable.value = true
    message.value = data.mode === 'offline' ? '离线模式 · 未连接车辆' : '当前模式未识别，请检查后端配置。'
  } catch {
    message.value = '请先运行项目根目录的 run.cmd，再重新检测。'
  } finally {
    checkedAt.value = new Date().toLocaleTimeString('zh-CN', { hour12: false })
    checking.value = false
  }
}
onMounted(check)

import { itemFields, type Item } from './map/selection'
import { cadUnits } from './map/coordinates'
const units = cadUnits
const selection = ref<Item[]>([])
import MapPreview from './MapPreview.vue'
import { useLayout } from './layout'
import './style.css'
const { size, closed, toggle, drag, reset, concentrate } = useLayout()
const layers = ref([true,true,true,true])
const tabs = ['运行日志','系统告警','通讯日志','调试控制台']
const tab = ref(0)
const menu = ref<HTMLDetailsElement>()
function showTab(i: number) {
  tab.value = i
  if (closed('bottom')) toggle('bottom')
}
</script>

<template>
<main @click="menu && !menu.contains($event.target as Node) && (menu.open=false)">
  <header>
    <svg width="34" height="22" viewBox="0 0 34 22" aria-hidden="true">
      <path fill="#1666ee" d="M0 21 8 1H15L23 21H16L11.5 10 7 21Z"/>
      <path fill="#4b9aff" d="M12 21 20 1H27L34 21H27L23 10 19 21Z"/>
    </svg>
    <strong>MoyuFlow</strong>
    <details ref="menu" @keydown.esc="menu!.open=false">
      <summary>视图 ▾</summary>
      <nav @click="menu!.open=false">
        <button @click="toggle('left')">左侧监控</button>
        <button @click="toggle('right')">右侧属性</button>
        <button @click="toggle('bottom')">底部日志</button>
        <button @click="concentrate">切换专注模式　Tab</button>
        <button @click="reset">恢复默认布局</button>
      </nav>
    </details>
    <span class="spacer"></span><small>本机工作区</small>
  </header>
  <section class="tools">
    <b class="active">▷　运行监控</b>
    <button disabled>地图编辑</button><button disabled>仿真调试</button>
    <button @click="concentrate" title="地图聚焦时按 Tab 切换">⛶　专注模式</button>
    <span class="spacer"></span><b class="badge">{{ reachable && message.startsWith('离线') ? '离线模式' : '模式未确认' }}</b>
  </section>
  <section class="workspace" :style="{gridTemplateColumns:
    (closed('left')?'32px':'min('+size.left+'px,32%) 5px')+' 1fr '+(closed('right')?'32px':'5px min('+size.right+'px,32%)')}">
    <button v-if="closed('left')" class="rail" @click="toggle('left')">▶　车辆监控　任务　图层</button>
    <template v-else>
      <aside>
        <button class="title" @click="toggle('left')">车辆监控 <span>◀</span></button>
        <article>
          <b class="selected">AGV-01 <small>示意</small></b>
          <p>状态　 静态预览</p>
          <p>数据　 本地示例</p>
        </article>
        <h3>任务监控</h3><article>暂无运行任务</article>
        <h3>图层管理</h3>
        <article><label v-for="(name,i) in ['网格','站点','道路','车辆']" :key="name">
          <input type="checkbox" v-model="layers[i]">{{ name }}
        </label></article>
      </aside>
      <div class="bar" @pointerdown="drag($event,'left')"></div>
    </template>
    <section class="center" :style="{gridTemplateRows:closed('bottom')?'1fr 34px':'1fr 5px min('+size.bottom+'px,55%)'}">
      <div class="map">
        <MapPreview @select="selection=$event" :layers="layers" :units="units" @toggle-grid="layers[0]=!layers[0]"/>
      </div>
      <div v-if="!closed('bottom')" class="bar horizontal" @pointerdown="drag($event,'bottom')"></div>
      <div class="logs">
        <section class="tabs">
          <button v-for="(name,i) in tabs" :key="name" :class="{active:tab===i}" @click="showTab(i)">{{ name }}</button>
          <button class="end" aria-label="切换日志面板" @click="toggle('bottom')">{{ closed('bottom')?'▲':'▼' }}</button>
        </section>
        <article v-if="!closed('bottom')">{{ tab===0 ? checkedAt+'　 '+(checking?'正在检测后端…':message) : '暂无记录' }}</article>
      </div>
    </section>
    <button v-if="closed('right')" class="rail" @click="toggle('right')">◀　属性面板</button>
    <template v-else>
      <div class="bar" @pointerdown="drag($event,'right')"></div>
      <aside>
        <button class="title" @click="toggle('right')">属性面板 <span>▶</span></button>
        <article v-if="!selection.length">单击地图对象查看属性<br>Shift + 左键拖动框选</article>
        <h3 v-if="selection.length>1">已选 {{ selection.length }} 个对象</h3>
        <template v-for="item in selection" :key="item.id">
          <article><b class="selected">{{ item.id }} <small>{{ item.kind }} · 示意</small></b></article>
          <dl>
            <template v-for="(value,key) in itemFields(item, units)" :key="key">
              <dt>{{ key }}</dt><dd>{{ value }}</dd>
            </template>
          </dl>
        </template>
      </aside>
    </template>
  </section>
  <footer aria-live="polite"><i :class="{ok:reachable}"></i>{{ checking?'正在检测':reachable?'后端已连接':'后端未连接' }}
    <span>{{ checking?'':message }}</span><span class="spacer"></span>上次检测 {{ checkedAt }}
    <button :disabled="checking" @click="check">重新检测</button>
  </footer>
</main>
</template>
