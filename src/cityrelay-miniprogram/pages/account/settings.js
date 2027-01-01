// 账户与资质设置：基本资料（头像/昵称）、绑定登录身份展示、资质证件核验状态、注销账户与退出登录。
// 后端无修改密码与换绑手机端点，页面不提供对应入口。
const api = require('../../utils/api')
const token = require('../../utils/token')
const role = require('../../utils/role')
const upload = require('../../utils/upload')
const enums = require('../../utils/enums')
const { BASE_URL } = require('../../config')

function safe(promise) {
  return promise.catch(() => null)
}

Page({
  data: {
    isLoggedIn: false,
    loading: true,
    userNo: '',
    nickname: '',
    avatarPath: '',
    identityRows: [],
    qualificationRows: [],
    saving: false,
    uploading: false
  },

  onLoad(options) {
    this.autoDeactivate = options && options.action === 'deactivate'
  },

  onShow() {
    if (!token.isLoggedIn()) {
      this.setData({ isLoggedIn: false, loading: false })
      return
    }
    this.setData({ isLoggedIn: true })
    this.loadData().then(() => {
      if (this.autoDeactivate) {
        this.autoDeactivate = false
        this.confirmDeactivate()
      }
    })
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  loadData() {
    this.setData({ loading: true })
    return Promise.all([
      safe(api.getProfileApi()),
      safe(api.getUserIdentitiesApi()),
      safe(api.getCurrentDriverApi())
    ]).then((results) => {
      if (!token.isLoggedIn()) {
        this.setData({ isLoggedIn: false, loading: false })
        return
      }
      const profile = results[0]
      const identities = results[1] || []
      const driver = results[2]
      getApp().setCurrentDriver(driver || null)

      const identityRows = identities.map((i) => ({
        providerLabel: i.providerCode === 'PHONE' ? '手机号登录' : i.providerCode === 'WECHAT' ? '微信一键登录' : i.providerCode,
        scope: i.providerAppScope,
        verifiedLabel: i.isVerified ? '已验证' : '未验证'
      }))

      const qualificationRows = []
      if (driver) {
        return safe(api.getDriverCertificatesApi(driver.id)).then((certResult) => {
          const certs = ((certResult && certResult.items) || []).filter((c) => c.isCurrent === true)
          const certStatusOf = (type) => {
            const c = certs.filter((x) => x.certificateType === type)[0]
            return c ? enums.labelOf(enums.DriverCertificateStatusLabels, c.certificateStatus) : '未提交'
          }
          qualificationRows.push(
            { label: '身份证核验', value: certStatusOf(1) },
            { label: '驾驶证核验', value: certStatusOf(2) }
          )
          return api.getMyVehiclesApi(1)
            .then((vehiclePage) => {
              const vehicles = (vehiclePage && vehiclePage.items) || []
              const primary = vehicles.filter((v) => v.vehicleStatus === 1)[0] || vehicles[0] || null
              if (!primary) {
                qualificationRows.push({ label: '行驶证与车辆核验', value: '未绑定车辆' })
              } else {
                return safe(api.getVehicleCertificatesApi(primary.id)).then((vcResult) => {
                  const vcs = ((vcResult && vcResult.items) || []).filter((c) => c.isCurrent === true)
                  const license = vcs.filter((c) => c.certificateType === 2)[0]
                  qualificationRows.push({
                    label: '行驶证与车辆核验',
                    value: license
                      ? enums.labelOf(enums.VehicleCertificateStatusLabels, license.certificateStatus)
                      : '未提交'
                  })
                }).then(() => qualificationRows)
              }
              return qualificationRows
            })
            .catch(() => {
              qualificationRows.push({ label: '行驶证与车辆核验', value: '暂不可用' })
              return qualificationRows
            })
            .then((rows) => {
              rows.push({
                label: '司机档案状态',
                value: enums.labelOf(enums.DriverAuditStatusLabels, driver.auditStatus)
                  + ' · ' + (driver.driverStatus === 1 ? '正常' : driver.driverStatus === 2 ? '已禁用' : '已注销')
              })
              return rows
            })
        }).then((rows) => {
          this.setData({
            userNo: profile ? profile.userNo : (token.getUser() || {}).userNo || '',
            nickname: profile ? profile.nickname : (token.getUser() || {}).nickname || '',
            identityRows: identityRows,
            qualificationRows: rows,
            loading: false
          })
          this.loadAvatar(profile ? profile.avatarFileId : null)
        })
      }

      this.setData({
        userNo: profile ? profile.userNo : (token.getUser() || {}).userNo || '',
        nickname: profile ? profile.nickname : (token.getUser() || {}).nickname || '',
        identityRows: identityRows,
        qualificationRows: [
          { label: '实名身份认证', value: '未核验（司机身份证审核通过后展示）' },
          { label: '行驶证与车辆核验', value: '未绑定车辆' }
        ],
        loading: false
      })
      this.loadAvatar(profile ? profile.avatarFileId : null)
    })
  },

  loadAvatar(avatarFileId) {
    if (!avatarFileId) return
    const accessToken = token.getAccessToken()
    wx.downloadFile({
      url: BASE_URL + '/api/files/' + avatarFileId + '/content',
      header: accessToken ? { Authorization: 'Bearer ' + accessToken } : {},
      success: (res) => {
        if (res.statusCode === 200 && res.tempFilePath) {
          this.setData({ avatarPath: res.tempFilePath })
        }
      },
      fail() {}
    })
  },

  onNicknameInput(e) {
    this.setData({ nickname: e.detail.value })
  },

  changeAvatar() {
    if (this.data.uploading) return
    this.setData({ uploading: true })
    upload.chooseAndUpload(1)
      .then((file) => api.updateProfileApi({ avatarFileId: file.id }))
      .then(() => {
        wx.showToast({ title: '头像已更新', icon: 'success' })
        this.loadData()
      })
      .catch(() => {})
      .then(() => this.setData({ uploading: false }))
  },

  saveProfile() {
    if (this.data.saving) return
    const nickname = this.data.nickname.trim()
    if (!nickname) {
      wx.showToast({ title: '请输入昵称', icon: 'none' })
      return
    }
    this.setData({ saving: true })
    api.updateProfileApi({ nickname: nickname })
      .then((profile) => {
        const user = token.getUser() || {}
        token.setUser(Object.assign({}, user, { nickname: profile.nickname }))
        wx.showToast({ title: '已保存', icon: 'success' })
      })
      .catch(() => {})
      .then(() => this.setData({ saving: false }))
  },

  confirmDeactivate() {
    wx.showModal({
      title: '注销个人账户',
      content: '注销后不可恢复，历史订单与资料将无法访问。确定要注销吗？',
      confirmColor: '#e34d59',
      success: (res) => {
        if (!res.confirm) return
        api.deactivateAccountApi()
          .then(() => {
            getApp().clearLoginState()
            role.resetRole()
            wx.showToast({ title: '账户已注销', icon: 'success' })
            setTimeout(() => wx.redirectTo({ url: '/pages/home/home' }), 1200)
          })
          .catch(() => {})
      }
    })
  },

  handleLogout() {
    wx.showModal({
      title: '退出登录',
      content: '确定要退出当前账号吗？',
      success: (res) => {
        if (!res.confirm) return
        const refreshToken = token.getRefreshToken()
        api.logoutApi(refreshToken)
          .catch(() => {})
          .then(() => {
            getApp().clearLoginState()
            role.resetRole()
            wx.showToast({ title: '已退出登录', icon: 'success' })
            wx.redirectTo({ url: '/pages/home/home' })
          })
      }
    })
  }
})
