export interface Point { x: number; y: number }
// 世界坐标为米，角度为逆时针弧度。屏幕坐标以画布中心为原点，单位 CSS px。
export class Camera {
  center = {x: 0, y: 0}
  zoom = 1
  angle = 0
  baseScale = 20
  get scale() { return this.baseScale * this.zoom }

  toScreen(p: Point): Point {
    const x = p.x - this.center.x, y = p.y - this.center.y
    const c = Math.cos(this.angle), s = Math.sin(this.angle)
    return { x: (c*x-s*y)*this.scale, y: -(s*x+c*y)*this.scale }
  }

  toWorld(p: Point): Point {
    // 先翻转屏幕 Y，再应用逆旋转，避免画布旋转后平移方向偏转。
    const c = Math.cos(this.angle), s = Math.sin(this.angle)
    return {
      x: this.center.x + (c*p.x-s*p.y)/this.scale,
      y: this.center.y - (s*p.x+c*p.y)/this.scale
    }
  }

  pan(from: Point, to: Point) {
    this.center = this.toWorld({x: from.x-to.x, y: from.y-to.y})
  }

  change(zoom: number, angle: number, anchor = {x:0,y:0}) {
    // 补偿变换前后鼠标下的世界坐标差，使任意缩放和旋转共用同一锚点。
    const before = this.toWorld(anchor)
    this.zoom = Math.max(Math.min(.4, this.zoom), Math.min(3, zoom))
    this.angle = Math.atan2(Math.sin(angle), Math.cos(angle))
    const after = this.toWorld(anchor)
    this.center.x += before.x - after.x
    this.center.y += before.y - after.y
  }
}
