<template>
  <div class="auth-page">
    <div class="auth-card" style="text-align: center">
      <h1>404</h1>
      <p class="auth-subtitle">页面不存在</p>
      <el-button type="primary" @click="router.push('/')">返回工作台</el-button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { useRouter } from 'vue-router'

const router = useRouter()
</script>
