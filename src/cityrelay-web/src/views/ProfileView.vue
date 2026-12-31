<template>
  <div class="page-container">
    <div class="page-card">
      <h3>基本资料</h3>
      <el-descriptions :column="2" border>
        <el-descriptions-item label="用户编号">
          {{ auth.profile?.userNo ?? '-' }}
        </el-descriptions-item>
        <el-descriptions-item label="账户状态">
          {{ labelOf(UserStatusLabels, auth.profile?.userStatus) }}
        </el-descriptions-item>
        <el-descriptions-item label="昵称">
          {{ auth.profile?.nickname ?? '-' }}
        </el-descriptions-item>
        <el-descriptions-item label="注册时间">
          {{ formatDateTime(auth.profile?.createdAt) }}
        </el-descriptions-item>
        <el-descriptions-item label="最近登录">
          {{ formatDateTime(auth.profile?.lastLoginAt) }}
        </el-descriptions-item>
        <el-descriptions-item label="头像">
          {{ auth.profile?.avatarFileId ? `文件 #${auth.profile.avatarFileId}` : '未设置' }}
        </el-descriptions-item>
      </el-descriptions>
    </div>

    <div class="page-card">
      <h3>修改昵称</h3>
      <el-form :inline="true" @submit.prevent>
        <el-form-item label="新昵称">
          <el-input v-model="nickname" placeholder="请输入新昵称" maxlength="50" clearable />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" :loading="savingNickname" @click="saveNickname">保存</el-button>
        </el-form-item>
      </el-form>
    </div>

    <div class="page-card">
      <h3>头像</h3>
      <div class="toolbar">
        <input
          ref="avatarInputRef"
          type="file"
          accept="image/*"
          style="display: none"
          @change="onAvatarSelected"
        />
        <el-button :loading="uploadingAvatar" @click="avatarInputRef?.click()">上传头像</el-button>
        <el-button v-if="auth.profile?.avatarFileId" @click="removeAvatar">清除头像</el-button>
        <span class="muted">头像文件分类为「用户头像」，仅支持图片。</span>
      </div>
      <div v-if="avatarUrl" class="avatar-preview-wrap">
        <img :src="avatarUrl" alt="头像预览" class="avatar-preview" />
      </div>
    </div>

    <div class="page-card">
      <h3>登录身份</h3>
      <el-table v-loading="loadingIdentities" :data="identities" border>
        <el-table-column prop="providerCode" label="登录方式" width="120" />
        <el-table-column prop="providerAppScope" label="应用范围" width="160" />
        <el-table-column label="是否已验证" width="110">
          <template #default="{ row }">
            <el-tag :type="row.isVerified ? 'success' : 'info'" size="small">
              {{ row.isVerified ? '已验证' : '未验证' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="绑定时间" width="180">
          <template #default="{ row }">{{ formatDateTime(row.createdAt) }}</template>
        </el-table-column>
        <el-table-column label="操作" width="120">
          <template #default="{ row }">
            <el-button
              link
              type="danger"
              :disabled="identities.length <= 1"
              @click="unbind(row)"
            >
              解绑
            </el-button>
          </template>
        </el-table-column>
      </el-table>

      <h4 class="bind-title">绑定新身份</h4>
      <el-form :inline="true" @submit.prevent>
        <el-form-item label="登录方式">
          <el-select v-model="bindForm.providerCode" style="width: 120px">
            <el-option label="手机号" value="PHONE" />
            <el-option label="邮箱" value="EMAIL" />
          </el-select>
        </el-form-item>
        <el-form-item label="应用范围">
          <el-input v-model="bindForm.providerAppScope" style="width: 160px" />
        </el-form-item>
        <el-form-item label="账号">
          <el-input v-model="bindForm.identityValue" placeholder="手机号或邮箱" clearable />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" :loading="binding" @click="bindIdentity">绑定</el-button>
        </el-form-item>
      </el-form>
    </div>

    <div class="page-card">
      <h3>注销账户</h3>
      <el-alert
        type="warning"
        :closable="false"
        title="注销后账户将无法继续使用，请谨慎操作。"
      />
      <div style="margin-top: 12px">
        <el-button type="danger" @click="deactivate">注销账户</el-button>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onBeforeUnmount, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage, ElMessageBox } from 'element-plus'
import { useAuthStore } from '@/stores/auth'
import {
  bindIdentityApi,
  deactivateAccountApi,
  getIdentitiesApi,
  unbindIdentityApi,
  updateProfileApi,
  uploadFileApi
} from '@/api'
import { downloadBlob } from '@/api/http'
import type { UserIdentityDto } from '@/types/models'
import { FileCategory, UserStatusLabels, labelOf } from '@/types/enums'
import { formatDateTime } from '@/utils/format'

const router = useRouter()
const auth = useAuthStore()

const nickname = ref('')
const savingNickname = ref(false)
const identities = ref<UserIdentityDto[]>([])
const loadingIdentities = ref(false)
const binding = ref(false)
const uploadingAvatar = ref(false)
const avatarInputRef = ref<HTMLInputElement | null>(null)
const avatarUrl = ref<string | null>(null)

const bindForm = reactive({
  providerCode: 'PHONE',
  providerAppScope: 'CITYRELAY_WEB',
  identityValue: ''
})

onMounted(async () => {
  await loadProfile()
  await loadIdentities()
  await loadAvatarPreview()
})

onBeforeUnmount(() => {
  if (avatarUrl.value) {
    URL.revokeObjectURL(avatarUrl.value)
  }
})

async function loadProfile(): Promise<void> {
  try {
    const profile = await auth.loadProfile()
    nickname.value = profile.nickname
  } catch {
    // 错误提示已由拦截器统一处理。
  }
}

async function loadIdentities(): Promise<void> {
  loadingIdentities.value = true
  try {
    identities.value = await getIdentitiesApi()
  } catch {
    identities.value = []
  } finally {
    loadingIdentities.value = false
  }
}

async function loadAvatarPreview(): Promise<void> {
  const avatarFileId = auth.profile?.avatarFileId
  if (avatarUrl.value) {
    URL.revokeObjectURL(avatarUrl.value)
    avatarUrl.value = null
  }
  if (!avatarFileId) {
    return
  }
  try {
    const { blob } = await downloadBlob(`/api/files/${avatarFileId}/content`)
    avatarUrl.value = URL.createObjectURL(blob)
  } catch {
    avatarUrl.value = null
  }
}

async function saveNickname(): Promise<void> {
  const value = nickname.value.trim()
  if (!value) {
    ElMessage.warning('请输入昵称')
    return
  }
  savingNickname.value = true
  try {
    const profile = await updateProfileApi({ nickname: value })
    auth.profile = profile
    auth.updateNickname(profile.nickname)
    ElMessage.success('昵称已更新')
  } catch {
    // 已统一提示。
  } finally {
    savingNickname.value = false
  }
}

async function onAvatarSelected(event: Event): Promise<void> {
  const input = event.target as HTMLInputElement
  const file = input.files?.[0]
  input.value = ''
  if (!file) {
    return
  }
  uploadingAvatar.value = true
  try {
    const metadata = await uploadFileApi(file, FileCategory.UserAvatar)
    const profile = await updateProfileApi({ avatarFileId: metadata.id })
    auth.profile = profile
    await loadAvatarPreview()
    ElMessage.success('头像已更新')
  } catch {
    // 已统一提示。
  } finally {
    uploadingAvatar.value = false
  }
}

async function removeAvatar(): Promise<void> {
  try {
    await ElMessageBox.confirm('确认清除当前头像吗？', '清除头像', { type: 'warning' })
  } catch {
    return
  }
  try {
    const profile = await updateProfileApi({ removeAvatar: true })
    auth.profile = profile
    await loadAvatarPreview()
    ElMessage.success('头像已清除')
  } catch {
    // 已统一提示。
  }
}

async function bindIdentity(): Promise<void> {
  if (!bindForm.providerAppScope.trim() || !bindForm.identityValue.trim()) {
    ElMessage.warning('请填写应用范围与账号')
    return
  }
  binding.value = true
  try {
    await bindIdentityApi({
      providerCode: bindForm.providerCode,
      providerAppScope: bindForm.providerAppScope.trim(),
      identityValue: bindForm.identityValue.trim()
    })
    bindForm.identityValue = ''
    await loadIdentities()
    ElMessage.success('身份绑定成功')
  } catch {
    // 已统一提示。
  } finally {
    binding.value = false
  }
}

async function unbind(identity: UserIdentityDto): Promise<void> {
  try {
    await ElMessageBox.confirm('解绑后将无法使用该身份登录，确认解绑吗？', '解绑登录身份', {
      type: 'warning'
    })
  } catch {
    return
  }
  try {
    await unbindIdentityApi(identity.id)
    await loadIdentities()
    ElMessage.success('已解绑')
  } catch {
    // 已统一提示。
  }
}

async function deactivate(): Promise<void> {
  try {
    await ElMessageBox.confirm('确认注销当前账户吗？该操作不可恢复。', '注销账户', {
      type: 'error',
      confirmButtonText: '确认注销'
    })
  } catch {
    return
  }
  try {
    await deactivateAccountApi()
    auth.resetState()
    ElMessage.success('账户已注销')
    await router.push('/login')
  } catch {
    // 已统一提示。
  }
}
</script>

<style scoped>
.avatar-preview-wrap {
  margin-top: 12px;
}

.avatar-preview {
  width: 96px;
  height: 96px;
  object-fit: cover;
  border-radius: 50%;
  border: 1px solid var(--cr-border);
}

.bind-title {
  margin: 20px 0 12px;
  font-size: 14px;
  font-weight: 600;
}
</style>
