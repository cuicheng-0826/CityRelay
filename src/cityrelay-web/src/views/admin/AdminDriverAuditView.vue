<template>
  <div class="page-container">
    <div class="page-card">
      <el-alert
        v-if="auth.permissionsLoaded && !allowed"
        type="warning"
        :closable="false"
        title="当前账号没有司机审核权限（需要 DRIVER_AUDIT）。"
      />
      <div v-else-if="!auth.permissionsLoaded" class="empty-tip">正在加载权限…</div>
      <DriverAuditPanel v-else />
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { PermissionCodes } from '@/types/enums'
import DriverAuditPanel from './DriverAuditPanel.vue'

const auth = useAuthStore()
const allowed = computed(() => auth.hasPermission(PermissionCodes.DriverAudit))

onMounted(async () => {
  await auth.loadPermissions()
})
</script>
