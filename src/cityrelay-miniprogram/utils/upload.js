// 图片选择与上传（multipart 对接 POST /api/files）。
// 证件类上传：fileCategory 2 司机证件 / 3 车辆证件。
const { BASE_URL } = require('../config')
const token = require('./token')

// 选图并上传，返回 Promise<FileMetadataDto>。
function chooseAndUpload(fileCategory) {
  return new Promise((resolve, reject) => {
    wx.chooseMedia({
      count: 1,
      mediaType: ['image'],
      sourceType: ['album', 'camera'],
      success(res) {
        const filePath = res.tempFiles[0].tempFilePath
        uploadFile(filePath, fileCategory)
          .then(resolve)
          .catch(reject)
      },
      fail() {
        // 用户取消选择，不视为错误。
      }
    })
  })
}

function uploadFile(filePath, fileCategory) {
  return new Promise((resolve, reject) => {
    const accessToken = token.getAccessToken()
    wx.uploadFile({
      url: BASE_URL + '/api/files',
      filePath: filePath,
      name: 'file',
      formData: { fileCategory: String(fileCategory) },
      header: accessToken ? { Authorization: 'Bearer ' + accessToken } : {},
      timeout: 30000,
      success(res) {
        let data = null
        try {
          data = JSON.parse(res.data)
        } catch (e) {
          data = null
        }

        if (res.statusCode >= 200 && res.statusCode < 300 && data) {
          resolve(data)
          return
        }

        const message = (data && data.message) || '上传失败，请重试。'
        wx.showToast({ title: message, icon: 'none', duration: 2500 })
        reject({ status: res.statusCode, message })
      },
      fail() {
        wx.showToast({ title: '上传失败，请检查网络', icon: 'none' })
        reject({ status: 0, message: '网络请求失败' })
      }
    })
  })
}

module.exports = {
  chooseAndUpload,
  uploadFile
}
