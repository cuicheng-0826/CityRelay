// 展示层格式化工具：时间统一按 UTC 解析后转为本地时间显示。

function pad(value: number): string {
  return value < 10 ? `0${value}` : String(value)
}

function parseUtc(value: string): Date {
  const hasZone = /[zZ]$|[+-]\d{2}:\d{2}$/.test(value)
  return new Date(hasZone ? value : `${value}Z`)
}

export function formatDateTime(value: string | null | undefined): string {
  if (!value) {
    return '-'
  }
  const date = parseUtc(value)
  if (Number.isNaN(date.getTime())) {
    return value
  }
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())} ${pad(
    date.getHours()
  )}:${pad(date.getMinutes())}`
}

export function formatDate(value: string | null | undefined): string {
  if (!value) {
    return '-'
  }
  const date = parseUtc(value)
  if (Number.isNaN(date.getTime())) {
    return value
  }
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`
}

export function formatMoney(value: number | null | undefined, currency = 'CNY'): string {
  if (value === null || value === undefined) {
    return '-'
  }
  const symbol = currency === 'CNY' ? '¥' : `${currency} `
  return `${symbol}${Number(value).toLocaleString('zh-CN', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2
  })}`
}

export function formatFileSize(bytes: number | null | undefined): string {
  if (bytes === null || bytes === undefined) {
    return '-'
  }
  if (bytes < 1024) {
    return `${bytes} B`
  }
  if (bytes < 1024 * 1024) {
    return `${(bytes / 1024).toFixed(1)} KB`
  }
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`
}

/**
 * 将后端 UTC 时间字符串转为本地时间输入框可用格式（YYYY-MM-DDTHH:mm:ss）。
 */
export function toLocalInput(value: string | null | undefined): string {
  if (!value) {
    return ''
  }
  const date = parseUtc(value)
  if (Number.isNaN(date.getTime())) {
    return ''
  }
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(
    date.getHours()
  )}:${pad(date.getMinutes())}:${pad(date.getSeconds())}`
}

/**
 * 将本地时间输入（Date 或 ISO 字符串）转换为 UTC ISO 字符串提交给后端。
 */
export function toUtcIso(value: string | Date | null | undefined): string | null {
  if (!value) {
    return null
  }
  const date = value instanceof Date ? value : new Date(value)
  if (Number.isNaN(date.getTime())) {
    return null
  }
  return date.toISOString()
}

/**
 * 从字节数生成便于展示的文本；用于错误提示兜底。
 */
export function describeError(error: unknown, fallback = '操作失败，请稍后重试。'): string {
  if (error instanceof Error && error.message) {
    return error.message
  }
  return fallback
}
