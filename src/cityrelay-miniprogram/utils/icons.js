// 全项目小图标合并精灵图：8 列 × 7 行，每格 96×96 逻辑像素。
// 页面通过 components/sprite-icon 按名称裁剪显示，避免为单个图标维护独立图片文件。
const SPRITE = '/assets/icons/sprite.png'
const COLS = 8
const ROWS = 7

const NAMES = [
  'home', 'home-active', 'shop', 'shop-active', 'list', 'list-active', 'clock', 'clock-active',
  'truck', 'truck-active', 'user', 'user-active', 'key', 'key-active', 'handshake', 'handshake-active',
  'wechat', 'ic-workbench', 'ic-driver-file', 'ic-driver-cert', 'ic-vehicle', 'ic-quote', 'ic-deal', 'ic-shield',
  'ic-tag', 'ic-chat', 'ic-handshake-stat', 'ic-switch', 'ic-freight', 'ic-folder', 'ic-lock', 'ic-check-circle',
  'ic-person-line', 'ic-check-circle-line', 'ic-id-card', 'ic-id-card-white', 'ic-copy', 'ic-info-circle',
  'ic-driver-license', 'ic-qualification-cert',
  'ic-id-card-color', 'ic-driver-license-color', 'ic-qualification-cert-color',
  // 第 6 行第 4-8 格为空位占位，使第 7 行图标从整行开头排列
  '', '', '', '', '',
  // 第 7 行：车辆详情页线框图标与蓝色信息图标
  'ic-edit-line', 'ic-upload-line', 'ic-truck-line', 'ic-weight-line',
  'ic-layers-line', 'ic-shield-check-line', 'ic-cert-line', 'ic-info-blue'
]

const POSITIONS = {}
NAMES.forEach((name, idx) => {
  if (!name) return
  POSITIONS[name] = { col: idx % COLS, row: Math.floor(idx / COLS) }
})

// 生成整张精灵图在裁剪容器内的定位样式（单位 rpx，按 size 等比缩放）。
function imageStyle(name, size) {
  const s = size || 44
  const pos = POSITIONS[name] || POSITIONS.home
  return 'width:' + (COLS * s) + 'rpx;height:' + (ROWS * s) + 'rpx;'
    + 'left:-' + (pos.col * s) + 'rpx;top:-' + (pos.row * s) + 'rpx;'
}

module.exports = {
  SPRITE: SPRITE,
  COLS: COLS,
  ROWS: ROWS,
  NAMES: NAMES,
  POSITIONS: POSITIONS,
  imageStyle: imageStyle
}
