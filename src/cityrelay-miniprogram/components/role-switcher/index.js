// 身份切换抽屉：纯前端展示态切换（不产生后端角色或授权变更）。
// 父页面通过 selectComponent('#roleSwitcher').open() 打开，监听 change 事件刷新页面与顶部横幅。
const role = require('../../utils/role')
const token = require('../../utils/token')

Component({
  properties: {},

  data: {
    showDrawer: false,
    currentRole: 'shipper',
    targetRole: 'driver',
    hasDriver: false,
    driverSummary: '',
    shipperSummary: '发布选车 · 自行上架 · 报价明细可查',
    targetSummary: '浏览货源 · 摘要报价 · 成交记录'
  },

  methods: {
    open() {
      const hasDriver = Boolean(getApp().globalData.currentDriver)
      const currentRole = role.getRole()
      const targetRole = currentRole === 'driver' ? 'shipper' : 'driver'
      const d = getApp().globalData.currentDriver

      this.setData({
        showDrawer: true,
        currentRole: currentRole,
        targetRole: targetRole,
        hasDriver: hasDriver,
        driverSummary: d
          ? (d.driverNo || '') + ' · ' + (d.driverName || '')
          : '尚未建立司机档案，完成档案/证件/车辆后可报价'
      })
    },

    close() {
      this.setData({ showDrawer: false })
    },

    // 确认切换到目标身份；未建档时引导申请成为司机。
    confirmSwitch() {
      const target = this.data.targetRole
      if (!token.isLoggedIn()) {
        this.close()
        wx.navigateTo({ url: '/pages/auth/login' })
        return
      }
      if (target === 'driver' && !this.data.hasDriver) {
        this.close()
        wx.navigateTo({ url: '/pages/driver/apply' })
        return
      }

      role.setRole(target)
      this.close()
      this.triggerEvent('change', {
        role: target,
        label: target === 'driver' ? '个人司机' : '个人货主'
      })
    },

    onTargetTap() {
      if (this.data.targetRole === 'driver' && !this.data.hasDriver) {
        this.goApply()
      } else {
        this.confirmSwitch()
      }
    },

    goApply() {
      this.close()
      wx.navigateTo({ url: '/pages/driver/apply' })
    }
  }
})
