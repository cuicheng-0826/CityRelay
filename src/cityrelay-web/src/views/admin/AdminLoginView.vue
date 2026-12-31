<template>
  <div class="auth-page">
    <div class="auth-card">
      <h1>城际物流平台 · 后台管理</h1>
      <p class="auth-subtitle">仅限平台后台管理员登录</p>

      <el-alert
        v-if="forbidden"
        class="admin-login-alert"
        type="warning"
        :closable="false"
        title="当前账号没有后台管理权限，请使用管理员账号登录。"
      />

      <el-form ref="formRef" :model="form" :rules="rules" label-position="top" @submit.prevent>
        <el-form-item label="登录方式" prop="providerCode">
          <el-select v-model="form.providerCode" style="width: 100%">
            <el-option label="手机号" value="PHONE" />
            <el-option label="邮箱" value="EMAIL" />
          </el-select>
        </el-form-item>
        <el-form-item :label="identityLabel" prop="identityValue">
          <el-input
            v-model="form.identityValue"
            :placeholder="identityPlaceholder"
            clearable
            @keyup.enter="handleSubmit"
          />
        </el-form-item>
        <el-form-item label="密码" prop="password">
          <el-input
            v-model="form.password"
            type="password"
            placeholder="请输入登录密码"
            show-password
            @keyup.enter="handleSubmit"
          />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" :loading="submitting" style="width: 100%" @click="handleSubmit">
            登录后台
          </el-button>
        </el-form-item>
      </el-form>

      <div class="auth-footer admin-login-tip">后台管理独立入口，普通用户请访问前台登录页。</div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ElMessage, type FormInstance, type FormRules } from 'element-plus'
import { useAuthStore } from '@/stores/auth'
import { describeError } from '@/utils/format'

const APP_SCOPE = 'CITYRELAY_WEB'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()

const formRef = ref<FormInstance>()
const submitting = ref(false)

const forbidden = computed(() => route.query.forbidden === '1')

const form = reactive({
  providerCode: 'PHONE',
  identityValue: '',
  password: ''
})

const rules: FormRules = {
  providerCode: [{ required: true, message: '请选择登录方式', trigger: 'change' }],
  identityValue: [{ required: true, message: '请输入登录账号', trigger: 'blur' }],
  password: [{ required: true, message: '请输入登录密码', trigger: 'blur' }]
}

const identityLabel = computed(() => (form.providerCode === 'EMAIL' ? '邮箱' : '手机号'))
const identityPlaceholder = computed(() =>
  form.providerCode === 'EMAIL' ? '请输入邮箱地址' : '请输入手机号'
)

async function handleSubmit(): Promise<void> {
  const formInstance = formRef.value
  if (!formInstance) {
    return
  }
  const valid = await formInstance.validate().catch(() => false)
  if (!valid) {
    return
  }

  submitting.value = true
  try {
    // 后台登录专用接口：后端校验账号具备至少一个有效后台权限。
    await auth.adminLogin({
      providerCode: form.providerCode,
      providerAppScope: APP_SCOPE,
      identityValue: form.identityValue.trim(),
      password: form.password
    })
    await auth.loadPermissions()
    if (!auth.hasAdminAccess) {
      auth.resetState()
      ElMessage.error('该账号不具备后台管理权限，无法登录后台。')
      return
    }
    ElMessage.success('登录成功')
    const raw = typeof route.query.redirect === 'string' ? route.query.redirect : ''
    const target = raw.startsWith('/admin') && !raw.startsWith('/admin/login') ? raw : '/admin'
    await router.push(target)
  } catch (error) {
    ElMessage.error(describeError(error, '登录失败，请检查账号与密码。'))
  } finally {
    submitting.value = false
  }
}
</script>

<style scoped>
.admin-login-alert {
  margin-bottom: 16px;
}

.admin-login-tip {
  color: var(--cr-text-muted);
}
</style>
