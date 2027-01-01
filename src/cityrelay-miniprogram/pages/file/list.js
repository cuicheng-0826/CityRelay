// 本人文件列表：分类/状态筛选、下载预览、二次确认逻辑删除；无上传入口。
const api = require('../../utils/api')
const token = require('../../utils/token')
const enums = require('../../utils/enums')
const fmt = require('../../utils/format')
const { BASE_URL } = require('../../config')

const PAGE_SIZE = 20
const CATEGORY_OPTIONS = [
  { value: '', label: '全部分类' },
  { value: 1, label: '用户头像' },
  { value: 2, label: '司机证件' },
  { value: 3, label: '车辆证件' },
  { value: 4, label: '货源图片' },
  { value: 5, label: '货源其他资料' }
]
const STATUS_OPTIONS = [
  { value: '', label: '全部状态' },
  { value: 1, label: '正常' },
  { value: 2, label: '已删除' },
  { value: 3, label: '存储异常' }
]

function sizeText(bytes) {
  if (!bytes) return '0 KB'
  if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB'
  return (bytes / (1024 * 1024)).toFixed(2) + ' MB'
}

Page({
  data: {
    isLoggedIn: false,
    viewState: 'loading', // loading / ready / empty / error / unauthenticated
    categoryOptions: CATEGORY_OPTIONS,
    statusOptions: STATUS_OPTIONS,
    categoryIndex: 0,
    statusIndex: 0,
    items: [],
    totalCount: 0,
    pageNumber: 1,
    hasMore: false,
    loadingMore: false,
    operatingId: 0
  },

  onShow() {
    if (!token.isLoggedIn()) {
      this.setData({ isLoggedIn: false, viewState: 'unauthenticated' })
      return
    }
    this.setData({ isLoggedIn: true })
    this.refresh()
  },

  onPullDownRefresh() {
    if (!token.isLoggedIn()) {
      wx.stopPullDownRefresh()
      return
    }
    this.refresh().then(() => wx.stopPullDownRefresh())
  },

  goLogin() {
    wx.navigateTo({ url: '/pages/auth/login' })
  },

  onCategoryChange(e) {
    this.setData({ categoryIndex: Number(e.detail.value) })
    this.refresh()
  },

  onStatusChange(e) {
    this.setData({ statusIndex: Number(e.detail.value) })
    this.refresh()
  },

  refresh() {
    this.setData({ viewState: 'loading' })
    return this.loadPage(1, true)
  },

  loadPage(pageNumber, reset) {
    const category = CATEGORY_OPTIONS[this.data.categoryIndex].value
    const status = STATUS_OPTIONS[this.data.statusIndex].value
    const query = { pageNumber: pageNumber, pageSize: PAGE_SIZE }
    if (category !== '') query.category = category
    if (status !== '') query.status = status

    return api.getFilesApi(query)
      .then((page) => {
        const mapped = (page.items || []).map((f) => ({
          id: f.id,
          fileNo: f.fileNo,
          originalFileName: f.originalFileName,
          categoryLabel: enums.labelOf(enums.FileCategoryLabels, f.fileCategory),
          statusLabel: enums.labelOf(enums.FileStatusLabels, f.fileStatus),
          statusValue: f.fileStatus,
          sizeText: sizeText(f.fileSize),
          contentType: f.contentType || '',
          uploadedText: fmt.formatDateTime(f.uploadedAt),
          canDelete: f.fileStatus === 1 || f.fileStatus === 3,
          canDownload: f.fileStatus === 1
        }))
        const items = reset ? mapped : this.data.items.concat(mapped)
        this.setData({
          items: items,
          totalCount: page.totalCount || 0,
          pageNumber: pageNumber,
          hasMore: items.length < (page.totalCount || 0),
          viewState: items.length === 0 ? 'empty' : 'ready'
        })
      })
      .catch((err) => {
        if (err && err.status === 401) {
          this.setData({ isLoggedIn: false, viewState: 'unauthenticated' })
          return
        }
        if (reset) this.setData({ viewState: 'error' })
        else wx.showToast({ title: '加载失败，请重试', icon: 'none' })
      })
  },

  onReachBottom() {
    if (!this.data.hasMore || this.data.loadingMore || this.data.viewState !== 'ready') return
    this.setData({ loadingMore: true })
    this.loadPage(this.data.pageNumber + 1, false)
      .then(() => this.setData({ loadingMore: false }))
  },

  handleDownload(e) {
    const id = e.currentTarget.dataset.id
    const item = this.data.items.filter((f) => f.id === id)[0]
    if (!item || !item.canDownload) {
      wx.showToast({ title: '该文件不可下载', icon: 'none' })
      return
    }
    const accessToken = token.getAccessToken()
    wx.downloadFile({
      url: BASE_URL + '/api/files/' + id + '/content',
      header: accessToken ? { Authorization: 'Bearer ' + accessToken } : {},
      success: (res) => {
        if (res.statusCode !== 200 || !res.tempFilePath) {
          wx.showToast({ title: '下载失败', icon: 'none' })
          return
        }
        if (item.contentType.indexOf('image/') === 0) {
          wx.previewImage({ urls: [res.tempFilePath] })
          return
        }
        wx.openDocument({
          filePath: res.tempFilePath,
          showMenu: true,
          fail() {
            wx.showToast({ title: '该文件类型暂不支持预览', icon: 'none' })
          }
        })
      },
      fail() {
        wx.showToast({ title: '下载失败，请检查网络', icon: 'none' })
      }
    })
  },

  handleDelete(e) {
    const id = e.currentTarget.dataset.id
    wx.showModal({
      title: '删除文件',
      content: '删除后不可恢复；已被证件或货源引用的文件将无法删除。确定继续吗？',
      confirmColor: '#e34d59',
      success: (res) => {
        if (!res.confirm) return
        this.setData({ operatingId: id })
        api.deleteFileApi(id)
          .then(() => {
            wx.showToast({ title: '已删除', icon: 'success' })
            this.refresh()
          })
          .catch(() => {})
          .then(() => this.setData({ operatingId: 0 }))
      }
    })
  },

  handleRetry() {
    this.refresh()
  }
})
