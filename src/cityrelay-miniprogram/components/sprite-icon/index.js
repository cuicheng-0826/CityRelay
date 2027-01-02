// 精灵图图标：按名称从合并图标集中裁剪出单个图标，减少图片文件数量。
const icons = require('../../utils/icons')

Component({
  properties: {
    name: { type: String, value: 'home' },
    size: { type: Number, value: 44 }
  },

  data: {
    sprite: icons.SPRITE,
    imgStyle: ''
  },

  observers: {
    'name, size': function (name, size) {
      this.setData({ imgStyle: icons.imageStyle(name, size) })
    }
  },

  lifetimes: {
    attached() {
      this.setData({ imgStyle: icons.imageStyle(this.data.name, this.data.size) })
    }
  }
})
