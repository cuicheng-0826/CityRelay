// 自绘底部导航：双端 Tab 集合按登录态与身份动态渲染。
// 货主端 / 司机端 / 未登录态三套集合；Tab 切换用 redirectTo 保持层级。
// 说明：司机端 Tab 1 为司机工作台（资质自检、接单状态与当前接单车辆），
// Tab 2 为货源大厅独立页（含司机头部、统计与快捷筛选）。

const role = require('../../utils/role')
const token = require('../../utils/token')

// 图标统一取自 assets/icons/sprite.png（合并精灵图），见 utils/icons.js 与 sprite-icon 组件。
const TAB_SETS = {
  shipper: [
    { key: 'shipper-home', text: '发货', path: '/pages/shipper/home', icon: 'truck', iconActive: 'truck-active' },
    { key: 'mine-freights', text: '我的货源', path: '/pages/freight/mine', icon: 'list', iconActive: 'list-active' },
    { key: 'deals', text: '成交记录', path: '/pages/deal/mine', icon: 'handshake', iconActive: 'handshake-active' },
    { key: 'profile', text: '个人中心', path: '/pages/profile/profile', icon: 'user', iconActive: 'user-active' }
  ],
  driver: [
    { key: 'workbench', text: '工作台', path: '/pages/driver/home', icon: 'home', iconActive: 'home-active' },
    { key: 'hall', text: '货源大厅', path: '/pages/index/index', icon: 'shop', iconActive: 'shop-active' },
    { key: 'quotes', text: '我的报价', path: '/pages/quote/mine', icon: 'list', iconActive: 'list-active' },
    { key: 'deals', text: '成交记录', path: '/pages/deal/mine', icon: 'clock', iconActive: 'clock-active' },
    { key: 'profile', text: '个人中心', path: '/pages/profile/profile', icon: 'user', iconActive: 'user-active' }
  ],
  guest: [
    { key: 'home', text: '首页', path: '/pages/home/home', icon: 'home', iconActive: 'home-active' },
    { key: 'hall', text: '货源大厅', path: '/pages/index/index', icon: 'shop', iconActive: 'shop-active' },
    { key: 'login', text: '登录', path: '/pages/auth/login', icon: 'key', iconActive: 'key-active' },
    { key: 'profile', text: '个人中心', path: '/pages/profile/profile', icon: 'user', iconActive: 'user-active' }
  ]
}

// 共用页面按身份切换标题。
const SHARED_TITLES = {
  deals: { shipper: '成交记录', driver: '成交记录', guest: '成交记录' },
  profile: { shipper: '个人中心', driver: '个人中心', guest: '个人中心' }
}

Component({
  properties: {
    // 当前页面在 Tab 集合中的 key。
    active: {
      type: String,
      value: ''
    }
  },

  data: {
    tabs: [],
    current: '',
    setKey: 'guest'
  },

  observers: {
    // 页面传入的 active 变化时同步高亮项。
    active(val) {
      const tabs = this.data.tabs || []
      if (tabs.length === 0 || tabs.some((tab) => tab.key === val)) {
        this.setData({ current: val })
      }
    }
  },

  lifetimes: {
    attached() {
      this.refresh()
    }
  },

  methods: {
    // 按最新登录态与身份重建 Tab 集合；页面 onShow 时可调用以响应身份切换。
    refresh() {
      const loggedIn = token.isLoggedIn()
      const driverAvailable = role.getDriverAvailable()
      const currentRole = role.getRole()

      let setKey = 'guest'
      if (loggedIn) {
        setKey = currentRole === 'driver' && driverAvailable !== false ? 'driver' : 'shipper'
      }

      const tabs = TAB_SETS[setKey]
      const requested = this.data.active
      // 当前页标识不属于该身份集合时（如身份回落），回落至集合首项，
      // 避免沿用上一个页面的高亮（例如从个人中心进入工作台后仍高亮个人中心）。
      const active = tabs.some((tab) => tab.key === requested) ? requested : tabs[0].key
      this.setData({ tabs: tabs, current: active, setKey: setKey })

      const titleMap = SHARED_TITLES[active]
      if (titleMap && titleMap[setKey]) {
        wx.setNavigationBarTitle({ title: titleMap[setKey] })
      }
    },

    onTabTap(e) {
      const key = e.currentTarget.dataset.key
      const path = e.currentTarget.dataset.path
      const stack = getCurrentPages()
      const currentRoute = stack.length ? '/' + stack[stack.length - 1].route : ''
      if (path === currentRoute) {
        return
      }
      wx.redirectTo({
        url: path,
        fail() {
          wx.showToast({ title: '页面暂未开放', icon: 'none' })
        }
      })
    }
  }
})
