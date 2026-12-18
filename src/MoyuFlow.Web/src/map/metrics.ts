// 从 1、2、5 的十进制倍数中取不超过目标像素宽度的最长刻度，单位 m。
export function ruler(scale: number) {
  const target = 120 / scale
  const unit = 10 ** Math.floor(Math.log10(target))
  return (target >= 5*unit ? 5 : target >= 2*unit ? 2 : 1) * unit
}

// 离线示意图半宽 19 m、半高 9.5 m，向外留出标签和边线空间。
export function overview(width:number, height:number, angle:number) {
  const c = Math.abs(Math.cos(angle)), s = Math.abs(Math.sin(angle))
  return Math.min(width/(42*c+24*s),height/(42*s+24*c))
}
