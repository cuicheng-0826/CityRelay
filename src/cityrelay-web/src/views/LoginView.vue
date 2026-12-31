<template>
  <div class="auth-page">
    <div class="auth-card">
      <h1>城际物流平台</h1>
      <p class="auth-subtitle">个人货主与个人司机信息撮合</p>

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
            登录
          </el-button>
        </el-form-item>
      </el-form>

      <div class="auth-footer">
        还没有账号？
        <router-link to="/register">立即注册</router-link>
      </div>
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
    await auth.login({
      providerCode: form.providerCode,
      providerAppScope: APP_SCOPE,
      identityValue: form.identityValue.trim(),
      password: form.password
    })
    ElMessage.success('登录成功')
    const redirect = typeof route.query.redirect === 'string' ? route.query.redirect : '/'
    await router.push(redirect)
  } catch (error) {
    ElMessage.error(describeError(error, '登录失败，请检查账号与密码。'))
  } finally {
    submitting.value = false
  }
}
</script>
