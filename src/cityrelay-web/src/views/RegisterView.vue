<template>
  <div class="auth-page">
    <div class="auth-card">
      <h1>注册账号</h1>
      <p class="auth-subtitle">注册后即可发布货源或建立司机档案</p>

      <el-form ref="formRef" :model="form" :rules="rules" label-position="top" @submit.prevent>
        <el-form-item label="昵称" prop="nickname">
          <el-input v-model="form.nickname" placeholder="请输入昵称" clearable maxlength="50" />
        </el-form-item>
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
            placeholder="6 至 64 位登录密码"
            show-password
            maxlength="64"
            @keyup.enter="handleSubmit"
          />
        </el-form-item>
        <el-form-item label="确认密码" prop="confirmPassword">
          <el-input
            v-model="form.confirmPassword"
            type="password"
            placeholder="请再次输入密码"
            show-password
            maxlength="64"
            @keyup.enter="handleSubmit"
          />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" :loading="submitting" style="width: 100%" @click="handleSubmit">
            注册并登录
          </el-button>
        </el-form-item>
      </el-form>

      <div class="auth-footer">
        已有账号？
        <router-link to="/login">去登录</router-link>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage, type FormInstance, type FormItemRule, type FormRules } from 'element-plus'
import { useAuthStore } from '@/stores/auth'
import { describeError } from '@/utils/format'

const APP_SCOPE = 'CITYRELAY_WEB'

const router = useRouter()
const auth = useAuthStore()

const formRef = ref<FormInstance>()
const submitting = ref(false)

const form = reactive({
  nickname: '',
  providerCode: 'PHONE',
  identityValue: '',
  password: '',
  confirmPassword: ''
})

// 两次输入密码一致性校验。
const validateConfirmPassword: FormItemRule['validator'] = (_rule, value, callback) => {
  if (!value) {
    callback(new Error('请再次输入密码'))
    return
  }
  if (value !== form.password) {
    callback(new Error('两次输入的密码不一致'))
    return
  }
  callback()
}

const rules: FormRules = {
  nickname: [{ required: true, message: '请输入昵称', trigger: 'blur' }],
  providerCode: [{ required: true, message: '请选择登录方式', trigger: 'change' }],
  identityValue: [{ required: true, message: '请输入登录账号', trigger: 'blur' }],
  password: [
    { required: true, message: '请输入密码', trigger: 'blur' },
    { min: 6, max: 64, message: '密码长度需为 6 至 64 个字符', trigger: 'blur' }
  ],
  confirmPassword: [{ required: true, validator: validateConfirmPassword, trigger: 'blur' }]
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
    await auth.register({
      providerCode: form.providerCode,
      providerAppScope: APP_SCOPE,
      identityValue: form.identityValue.trim(),
      nickname: form.nickname.trim(),
      password: form.password
    })
    ElMessage.success('注册成功')
    await router.push('/')
  } catch (error) {
    ElMessage.error(describeError(error, '注册失败，请检查填写内容。'))
  } finally {
    submitting.value = false
  }
}
</script>
