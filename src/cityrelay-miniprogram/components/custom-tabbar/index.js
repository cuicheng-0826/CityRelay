// 自绘底部导航：双端 Tab 集合按登录态与身份动态渲染。
// 货主端 / 司机端 / 未登录态三套集合；Tab 切换用 redirectTo 保持层级。
// 说明：司机端 Tab 1 指向司机工作台（含资质自检、车辆管理与推荐货源），
// 货源大厅完整页从工作台进入；「我的报价」Tab 由变更 miniprogram-driver-pages 提供独立页面，当前临时指向货源大厅。

const role = require('../../utils/role')
const token = require('../../utils/token')

const TAB_SETS = {
  shipper: [
    { key: 'shipper-home', text: '发货', path: '/pages/shipper/home' },
    { key: 'mine-freights', text: '我的货源', path: '/pages/freight/mine' },
    { key: 'deals', text: '撮合成交', path: '/pages/deal/mine' },
    { key: 'profile', text: '我的', path: '/pages/profile/profile' }
  ],
  driver: [
    { key: 'hall', text: '货源大厅', path: '/pages/driver/home' },
    { key: 'quotes', text: '我的报价', path: '/pages/index/index' },
    { key: 'deals', text: '成交记录', path: '/pages/deal/mine' },
    { key: 'profile', text: '个人中心', path: '/pages/profile/profile' }
  ],
  guest: [
    { key: 'home', text: '首页', path: '/pages/home/home' },
    { key: 'hall', text: '货源大厅', path: '/pages/index/index' },
    { key: 'login', text: '登录', path: '/pages/auth/login' },
    { key: 'profile', text: '我的', path: '/pages/profile/profile' }
  ]
}

// 共用页面按身份切换标题。
const SHARED_TITLES = {
  deals: { shipper: '撮合成交', driver: '成交记录', guest: '成交记录' },
  profile: { shipper: '我的', driver: '个人中心', guest: '我的' }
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

      const active = this.data.active
      this.setData({ tabs: TAB_SETS[setKey], current: active, setKey: setKey })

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
