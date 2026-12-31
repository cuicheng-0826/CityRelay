<template>
  <div class="page-container">
    <div class="page-card">
      <h3>{{ title }}</h3>
      <el-alert type="info" :closable="false" :title="description" />
      <div style="margin-top: 16px">
        <el-button @click="router.push('/')">返回工作台</el-button>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'

const route = useRoute()
const router = useRouter()

const MODULE_TITLES: Record<string, string> = {
  audits: '审核管理',
  rbac: '角色权限',
  configs: '系统配置',
  'audit-logs': '审计日志'
}

const moduleKey = computed(() => (typeof route.params.module === 'string' ? route.params.module : ''))
const title = computed(() => MODULE_TITLES[moduleKey.value] ?? '后台管理')
const description = computed(
  () =>
    `「${title.value}」后台管理页面尚未实现（当前首期聚焦前台核心业务主流程）。` +
    '对应后端接口与权限判定已就绪，后续阶段补齐后台页面。'
)
</script>
