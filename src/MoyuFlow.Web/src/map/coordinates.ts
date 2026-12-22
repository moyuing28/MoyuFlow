const zeroDegrees = { '+X': 0, '+Y': 90, '-X': 180, '-Y': -90 }
type Settings = {
  zero: keyof typeof zeroDegrees
  clockwise: boolean
  range: 'unsigned' | 'signed'
  length: 'm' | 'mm'
}

function finite(value: number) {
  if (!Number.isFinite(value)) throw new RangeError('长度和角度必须是有限数值')
  return value
}

// 与 C# AngleConvention 一致。半圈取正值，内部航向取 (-π, π]。
function signedTurn(value: number, turn: number) {
  const angle = value % turn
  if (angle <= -turn / 2) return angle + turn
  if (angle > turn / 2) return angle - turn
  return angle === 0 ? 0 : angle
}

// 只负责工程输入与显示，世界坐标始终为 m，视图旋转不参与航向换算。
export class MapUnits {
  readonly settings: Readonly<Settings>

  constructor(settings: Partial<Settings> = {}) {
    const { zero = '+X', clockwise = false, range = 'unsigned', length = 'm' } = settings
    // 未知单位不能作为米继续计算，避免读数与数值相差三个数量级。
    if (!Object.hasOwn(zeroDegrees, zero) || typeof clockwise !== 'boolean'
      || (range !== 'unsigned' && range !== 'signed') || (length !== 'm' && length !== 'mm')) {
      throw new RangeError('无效的工程角度或长度设置')
    }
    this.settings = Object.freeze({ zero, clockwise, range, length })
  }

  toHeadingRadians(degrees: number) {
    const { zero, clockwise } = this.settings
    const relative = finite(degrees) % 360
    return signedTurn(zeroDegrees[zero] + (clockwise ? -relative : relative), 360) * (Math.PI / 180)
  }

  fromHeadingRadians(radians: number) {
    const { zero, clockwise, range } = this.settings
    const relative = signedTurn(finite(radians), 2 * Math.PI) * (180 / Math.PI) - zeroDegrees[zero]
    const degrees = signedTurn(clockwise ? -relative : relative, 360)
    return range === 'unsigned' && degrees < 0 ? (degrees + 360) % 360 : degrees
  }

  toMeters(value: number) {
    return this.settings.length === 'mm' ? finite(value) / 1000 : finite(value)
  }

  fromMeters(meters: number) {
    return finite(this.settings.length === 'mm' ? meters * 1000 : meters)
  }

  formatHeading(radians: number) {
    // 舍入只作用于文字。接近边界时仍显示 0° 或 180°。
    const degrees = Number(this.fromHeadingRadians(radians).toFixed(3))
    return (degrees === -180 ? 180 : degrees % 360) + '°'
  }

  lengthText(meters: number, fixed = false) {
    const digits = this.settings.length === 'mm' ? 0 : 3
    const value = Number(this.fromMeters(meters).toFixed(digits))
    return fixed ? value.toFixed(digits) : String(value)
  }

  formatLength(meters: number, fixed = false) {
    return this.lengthText(meters, fixed) + ' ' + this.settings.length
  }
}

export const cadUnits = new MapUnits()
export const agvUnits = new MapUnits({ zero: '+Y' })
