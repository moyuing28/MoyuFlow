# MoyuFlow.Web

Vue 3 + TypeScript + Vite 本地开发工程。App.vue 组织监控页面，layout.ts 将面板尺寸和折叠状态保存到浏览器本地，专注模式仅本次有效。MapPreview.vue 根据图层开关、缩放值和容器尺寸重绘静态示意图。

验证时拖动左、右、下分隔线并刷新，确认布局恢复。单击画布后按 Tab 收起和恢复面板，检查车辆参考点相对画布中心的位置不变。切换图层并点击缩放百分比可重置比例。已用 Node.js 26.15.0 和 npm 11.21.3 验证。

## 启动与构建

在根目录先运行 run.cmd，再运行 web.cmd。后者在缺少 Vite 时自动执行 npm ci，随后启动开发服务并请求打开浏览器。也可以在本目录手动执行以下命令。

- npm.cmd ci 根据 package-lock.json 安装依赖，首次需要联网。
- npm.cmd run dev 启动 http://127.0.0.1:5173/ 。
- npm.cmd run build 先检查类型，再把静态文件输出到 dist/。生产部署尚未配置。

## 代码入口

index.html 提供挂载位置，src/main.ts 创建 Vue 应用，src/App.vue 在页面打开或点击重新检测时请求 /api/health。vite.config.ts 将开发环境的 /api 请求代理到 127.0.0.1:5180。package.json 记录命令和依赖，tsconfig.json 控制类型检查。

关掉后端再点重新检测，应提示后端未连接。重新启动后端再检测，应显示后端已连接、离线模式。状态仅代表上次检测结果。
