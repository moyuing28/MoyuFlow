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
</script>

<template>
  <main>
    <header><strong>MoyuFlow</strong><span>本机开发环境</span></header>
    <section aria-live="polite">
      <small>服务状态</small>
      <h1><i :class="{ ok: reachable, pending: checking }"></i>{{ checking ? '正在检测' : reachable ? '后端已连接' : '后端未连接' }}</h1>
      <p>{{ checking ? '正在请求健康检查接口…' : message }}</p>
    </section>
    <footer>上次检测 {{ checkedAt }} <button :disabled="checking" @click="check">重新检测</button></footer>
  </main>
</template>

<style>
body { margin:0; min-height:100vh; display:grid; place-items:center; background:#f1f5f9; color:#192f45; font:15px system-ui,"Microsoft YaHei",sans-serif }
main { width:min(460px,80vw); padding:clamp(18px,4vw,34px); background:white; border:1px solid #dce5ed; border-radius:16px; box-shadow:0 12px 45px #2439590a }
header,footer { display:flex; align-items:center; justify-content:space-between; gap:10px; font-size:13px; color:#52687b }
strong { font-size:21px; color:#1257ac; letter-spacing:-.6px }
section { padding:36px 0; margin:20px 0; border-block:1px solid #e5ebf2 }
small,p { color:#52687b }
h1 { font-size:26px; display:flex; align-items:center; gap:14px; margin:12px 0 }
i { width:12px; height:12px; border-radius:50%; background:#d16223 }
.ok { background:#07966c; box-shadow:0 0 0 5px #def6ee }
.pending { background:#869bb1 }
p { margin:0 }
button { background:#165fc0; color:white; padding:10px 16px; border:0; border-radius:7px; cursor:pointer }
button:hover { background:#09468d }
button:disabled { opacity:.65 }
</style>
